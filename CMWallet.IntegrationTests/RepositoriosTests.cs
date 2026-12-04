using CMWallet.Application.Dtos;
using CMWallet.Application.Exceptions;
using CMWallet.Application.Services;
using CMWallet.Domain.Entities;
using CMWallet.Domain.Enums;
using CMWallet.Infrastructure.Persistence;
using CMWallet.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CMWallet.IntegrationTests;

/// <summary>Consultas e restrições que só podem ser verificadas contra um SQL Server real.</summary>
[Collection(SqlServerCollection.Nome)]
public class RepositoriosTests : IAsyncLifetime
{
    private static readonly DateTime Agora = new(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqlServerFixture _sql;
    private string _connectionString = string.Empty;

    public RepositoriosTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    private const string Usuario = "usuario-a";

    public async Task InitializeAsync() => _connectionString = await _sql.CriarBancoComUsuarioAsync(Usuario);

    public Task DisposeAsync() => Task.CompletedTask;

    private ApplicationDbContext NovoContexto(string usuarioId = Usuario) => SqlServerFixture.CriarContexto(_connectionString, usuarioId);

    [Fact]
    public async Task SaldoAtual_SomaApenasTransacoesPagasDaPropriaConta()
    {
        var (conta, outra, salario, mercado) = await CriarCadastroBasicoAsync(saldoInicial: 100m);
        await AdicionarTransacoesAsync(
            Nova(conta, salario, 50m, new DateOnly(2026, 10, 2), pago: true),
            Nova(conta, mercado, 30m, new DateOnly(2026, 10, 3), pago: true),
            Nova(conta, salario, 999m, new DateOnly(2026, 10, 4), pago: false),
            Nova(outra, salario, 500m, new DateOnly(2026, 10, 4), pago: true));

        await using var contexto = NovoContexto();
        var repositorio = new ContaRepository(contexto);

        var item = await repositorio.BuscarContaComSaldoAsync(conta.ContaId);
        var todas = await repositorio.ListarContasComSaldoAsync();

        Assert.Equal(120m, item!.SaldoAtual);
        Assert.Equal(500m, todas.Single(c => c.Conta.ContaId == outra.ContaId).SaldoAtual);
    }

    [Fact]
    public async Task SaldoAtual_SemTransacoes_IgualAoSaldoInicial()
    {
        var (conta, _, _, _) = await CriarCadastroBasicoAsync(saldoInicial: -15.5m);

        await using var contexto = NovoContexto();
        var item = await new ContaRepository(contexto).BuscarContaComSaldoAsync(conta.ContaId);

        Assert.Equal(-15.5m, item!.SaldoAtual);
    }

    [Fact]
    public async Task AgruparPorCategoria_RespeitaPeriodoInclusivoEConta()
    {
        var (conta, outra, salario, mercado) = await CriarCadastroBasicoAsync();
        await AdicionarTransacoesAsync(
            Nova(conta, salario, 1000m, new DateOnly(2026, 10, 1), pago: true),
            Nova(conta, mercado, 200m, new DateOnly(2026, 10, 31), pago: true),
            Nova(conta, mercado, 50m, new DateOnly(2026, 10, 15), pago: false),
            Nova(conta, mercado, 70m, new DateOnly(2026, 11, 1), pago: true),
            Nova(outra, mercado, 300m, new DateOnly(2026, 10, 10), pago: true));

        await using var contexto = NovoContexto();
        var grupos = await new TransacaoRepository(contexto)
            .AgruparPorCategoriaAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), conta.ContaId);

        Assert.Equal(3, grupos.Count);
        Assert.Contains(grupos, g => g.CategoriaId == salario.CategoriaId && g.Pago && g.Total == 1000m && g.Quantidade == 1);
        Assert.Contains(grupos, g => g.CategoriaId == mercado.CategoriaId && g.Pago && g.Total == 200m && g.Nome == "Mercado");
        Assert.Contains(grupos, g => g.CategoriaId == mercado.CategoriaId && !g.Pago && g.Total == 50m);
    }

    [Fact]
    public async Task ListarTransacoes_FiltraOrdenaEPagina()
    {
        var (conta, _, salario, mercado) = await CriarCadastroBasicoAsync();
        await AdicionarTransacoesAsync(
            Enumerable.Range(1, 5)
                .Select(dia => Nova(conta, mercado, dia, new DateOnly(2026, 10, dia), pago: true))
                .Append(Nova(conta, salario, 1000m, new DateOnly(2026, 10, 3), pago: true))
                .ToArray());

        await using var contexto = NovoContexto();
        var (itens, total) = await new TransacaoRepository(contexto).ListarTransacoesAsync(new TransacaoFiltroDto
        {
            Tipo = Tipo.Saida,
            DataInicio = new DateOnly(2026, 10, 2),
            Pagina = 2,
            TamanhoPagina = 2
        });

        Assert.Equal(4, total);
        Assert.Equal([new DateOnly(2026, 10, 3), new DateOnly(2026, 10, 2)], itens.Select(t => t.Data));
        Assert.All(itens, t => Assert.Equal("Mercado", t.Categoria.Nome));
    }

    [Fact]
    public async Task ExisteCategoriaComNome_IgnoraMaiusculasEAPropriaCategoria()
    {
        var (_, _, _, mercado) = await CriarCadastroBasicoAsync();

        await using var contexto = NovoContexto();
        var repositorio = new CategoriaRepository(contexto);

        Assert.True(await repositorio.ExisteCategoriaComNomeAsync("MERCADO", Tipo.Saida, null));
        Assert.False(await repositorio.ExisteCategoriaComNomeAsync("Mercado", Tipo.Entrada, null));
        Assert.False(await repositorio.ExisteCategoriaComNomeAsync("Mercado", Tipo.Saida, mercado.CategoriaId));
    }

    [Fact]
    public async Task IndiceUnico_ImpedeCategoriaDuplicadaNoBanco()
    {
        await CriarCadastroBasicoAsync();

        await using var contexto = NovoContexto();
        contexto.Categorias.Add(new Categoria { Nome = "mercado", Tipo = Tipo.Saida });

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
        Assert.IsType<SqlException>(ex.InnerException);
    }

    [Fact]
    public async Task ExcluirContaComTransacoes_BloqueadoPelaChaveEstrangeira()
    {
        var (conta, _, salario, _) = await CriarCadastroBasicoAsync();
        await AdicionarTransacoesAsync(Nova(conta, salario, 10m, new DateOnly(2026, 10, 1), pago: true));

        await using var contexto = NovoContexto();
        contexto.Contas.Remove(await contexto.Contas.SingleAsync(c => c.ContaId == conta.ContaId));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
        Assert.Equal(547, Assert.IsType<SqlException>(ex.InnerException).Number);
    }

    [Fact]
    public async Task Atualizar_ComVersaoDesatualizada_LancaConcorrenciaSemSobrescrever()
    {
        var (conta, _, _, _) = await CriarCadastroBasicoAsync();

        byte[] versaoLida;
        await using (var leitura = NovoContexto())
        {
            versaoLida = (await new ContaService(new ContaRepository(leitura), TimeProvider.System).BuscarContaPorIdAsync(conta.ContaId)).Versao;
        }

        // Outra pessoa salva primeiro, usando a mesma versão.
        await using (var primeiro = NovoContexto())
        {
            await new ContaService(new ContaRepository(primeiro), TimeProvider.System).AtualizarContaAsync(
                conta.ContaId,
                new ContaAtualizarDto { Nome = "Alterada por outra pessoa", TipoConta = TipoConta.ContaCorrente, Versao = versaoLida });
        }

        await using (var segundo = NovoContexto())
        {
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
                new ContaService(new ContaRepository(segundo), TimeProvider.System).AtualizarContaAsync(
                    conta.ContaId,
                    new ContaAtualizarDto { Nome = "Edição antiga", TipoConta = TipoConta.ContaCorrente, Versao = versaoLida }));
        }

        await using var verificacao = NovoContexto();
        Assert.Equal("Alterada por outra pessoa", (await verificacao.Contas.SingleAsync(c => c.ContaId == conta.ContaId)).Nome);
    }

    [Fact]
    public async Task Atualizar_ComVersaoAtual_GravaENovaVersaoMuda()
    {
        var (conta, _, _, _) = await CriarCadastroBasicoAsync();

        await using var contexto = NovoContexto();
        var servico = new ContaService(new ContaRepository(contexto), TimeProvider.System);
        var antes = await servico.BuscarContaPorIdAsync(conta.ContaId);

        await servico.AtualizarContaAsync(conta.ContaId,
            new ContaAtualizarDto { Nome = "Nova", TipoConta = TipoConta.ContaCorrente, Versao = antes.Versao });
        var depois = await servico.BuscarContaPorIdAsync(conta.ContaId);

        Assert.Equal("Nova", depois.Nome);
        Assert.NotEqual(antes.Versao, depois.Versao);
    }

    [Fact]
    public async Task Meta_RetornaNomeDaConta()
    {
        var (conta, _, _, _) = await CriarCadastroBasicoAsync();
        await using (var contexto = NovoContexto())
        {
            contexto.MetasFinanceiras.Add(new MetaFinanceira { Nome = "Viagem", ValorMeta = 5000m, DataMeta = new DateOnly(2027, 7, 1), ContaId = conta.ContaId });
            await contexto.SaveChangesAsync();
        }

        await using var leitura = NovoContexto();
        var metas = await new MetaService(new MetaRepository(leitura), new ContaRepository(leitura)).ListarMetasAsync();

        var meta = Assert.Single(metas);
        Assert.Equal("Viagem", meta.Nome);
        Assert.Equal("Corrente", meta.ContaNome);
    }

    [Fact]
    public async Task Meta_ValorAtual_SomaValorInicialEAportesPagosMenosResgates()
    {
        var (conta, _, salario, mercado) = await CriarCadastroBasicoAsync();
        int metaId;
        await using (var contexto = NovoContexto())
        {
            var meta = new MetaFinanceira { Nome = "Viagem", ValorMeta = 5000m, ValorInicial = 100m, DataMeta = new DateOnly(2027, 7, 1), ContaId = conta.ContaId };
            contexto.MetasFinanceiras.Add(meta);
            await contexto.SaveChangesAsync();
            metaId = meta.MetaId;
        }
        await AdicionarTransacoesAsync(
            Nova(conta, salario, 300m, new DateOnly(2026, 10, 5), pago: true, metaId),
            Nova(conta, salario, 200m, new DateOnly(2026, 11, 5), pago: true, metaId),
            Nova(conta, salario, 999m, new DateOnly(2026, 12, 5), pago: false, metaId),
            Nova(conta, mercado, 50m, new DateOnly(2026, 11, 20), pago: true, metaId),
            Nova(conta, salario, 700m, new DateOnly(2026, 10, 6), pago: true));

        await using var leitura = NovoContexto();
        var dto = await new MetaService(new MetaRepository(leitura), new ContaRepository(leitura)).BuscarMetaPorIdAsync(metaId);

        Assert.Equal(450m, dto.ValorAportado);
        Assert.Equal(550m, dto.ValorAtual);
        Assert.Equal(4, dto.QuantidadeAportes);
    }

    [Fact]
    public async Task ExcluirMeta_MantemAsTransacoesSemVinculo()
    {
        var (conta, _, salario, _) = await CriarCadastroBasicoAsync();
        var meta = new MetaFinanceira { Nome = "Viagem", ValorMeta = 100m, DataMeta = new DateOnly(2027, 1, 1), ContaId = conta.ContaId };
        await using (var contexto = NovoContexto())
        {
            contexto.MetasFinanceiras.Add(meta);
            await contexto.SaveChangesAsync();
        }
        await AdicionarTransacoesAsync(Nova(conta, salario, 10m, new DateOnly(2026, 10, 1), pago: true, meta.MetaId));

        await using (var contexto = NovoContexto())
        {
            await new MetaService(new MetaRepository(contexto), new ContaRepository(contexto)).ApagarMetaAsync(meta.MetaId);
        }

        await using var leitura = NovoContexto();
        var transacao = await leitura.Transacoes.SingleAsync();
        Assert.Null(transacao.MetaId);
    }

    [Fact]
    public async Task Usuarios_NaoEnxergamNemUsamDadosUmDoOutro()
    {
        var (conta, _, salario, _) = await CriarCadastroBasicoAsync();
        await AdicionarTransacoesAsync(Nova(conta, salario, 10m, new DateOnly(2026, 10, 1), pago: true));
        await SqlServerFixture.CriarUsuarioAsync(_connectionString, "usuario-b");

        await using var contextoB = NovoContexto("usuario-b");
        Assert.Empty(await new ContaRepository(contextoB).ListarContasComSaldoAsync());
        Assert.Null(await new ContaRepository(contextoB).BuscarContaComSaldoAsync(conta.ContaId));
        Assert.Empty(await contextoB.Transacoes.ToListAsync());
        Assert.False(await new CategoriaRepository(contextoB).ExisteCategoriaComNomeAsync("Mercado", Tipo.Saida, null));

        // Lançar na conta de outro usuário falha como se a conta não existisse.
        var servico = new TransacaoService(new TransacaoRepository(contextoB), new ContaRepository(contextoB),
            new CategoriaRepository(contextoB), new MetaRepository(contextoB), TimeProvider.System);
        await Assert.ThrowsAsync<ContaNaoEncontradaException>(() => servico.CriarTransacaoAsync(new TransacaoCriarDto
        {
            Descricao = "Invasão",
            Valor = 1m,
            Tipo = Tipo.Entrada,
            CategoriaId = salario.CategoriaId,
            ContaId = conta.ContaId
        }));

        // O mesmo nome de categoria pode existir para usuários diferentes.
        contextoB.Categorias.Add(new Categoria { Nome = "Mercado", Tipo = Tipo.Saida });
        await contextoB.SaveChangesAsync();
    }

    [Fact]
    public async Task SemUsuario_NaoEnxergaNadaENaoGrava()
    {
        await CriarCadastroBasicoAsync();

        await using var anonimo = SqlServerFixture.CriarContexto(_connectionString);
        Assert.Empty(await anonimo.Contas.ToListAsync());

        anonimo.Categorias.Add(new Categoria { Nome = "X", Tipo = Tipo.Saida });
        await Assert.ThrowsAsync<InvalidOperationException>(() => anonimo.SaveChangesAsync());
    }

    private async Task<(Conta Conta, Conta Outra, Categoria Salario, Categoria Mercado)> CriarCadastroBasicoAsync(decimal saldoInicial = 0m)
    {
        await using var contexto = NovoContexto();
        var conta = new Conta { Nome = "Corrente", SaldoInicial = saldoInicial, TipoConta = TipoConta.ContaCorrente, DataCriacao = Agora, DataAtualizacao = Agora };
        var outra = new Conta { Nome = "Poupança", TipoConta = TipoConta.ContaPoupanca, DataCriacao = Agora, DataAtualizacao = Agora };
        var salario = new Categoria { Nome = "Salário", Tipo = Tipo.Entrada };
        var mercado = new Categoria { Nome = "Mercado", Tipo = Tipo.Saida };

        contexto.AddRange(conta, outra, salario, mercado);
        await contexto.SaveChangesAsync();
        return (conta, outra, salario, mercado);
    }

    private async Task AdicionarTransacoesAsync(params Transacao[] transacoes)
    {
        await using var contexto = NovoContexto();
        contexto.Transacoes.AddRange(transacoes);
        await contexto.SaveChangesAsync();
    }

    private static Transacao Nova(Conta conta, Categoria categoria, decimal valor, DateOnly data, bool pago, int? metaId = null) => new()
    {
        Descricao = $"{categoria.Nome} {data:dd/MM}",
        Valor = valor,
        Data = data,
        Tipo = categoria.Tipo,
        CategoriaId = categoria.CategoriaId,
        ContaId = conta.ContaId,
        Pago = pago,
        MetaId = metaId,
        DataCriacao = Agora
    };
}
