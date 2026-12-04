using CMWallet.Application.Dtos;
using CMWallet.Application.Exceptions;
using CMWallet.Application.Interfaces;
using CMWallet.Application.Services;
using CMWallet.Domain.Entities;
using NSubstitute;

namespace CMWallet.Tests.Services;

public class MetaServiceTests
{
    private readonly IMetaRepository _metas = Substitute.For<IMetaRepository>();
    private readonly IContaRepository _contas = Substitute.For<IContaRepository>();
    private readonly MetaService _service;

    public MetaServiceTests()
    {
        _contas.ExisteContaAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        _service = new MetaService(_metas, _contas);
    }

    [Fact]
    public async Task Buscar_Inexistente_LancaMetaNaoEncontrada_ParaResponderComo404()
    {
        var ex = await Assert.ThrowsAsync<MetaNaoEncontradaException>(() => _service.BuscarMetaPorIdAsync(3));

        Assert.IsAssignableFrom<RegistroNaoEncontradoException>(ex);
        Assert.Equal("Meta 3 não encontrada.", ex.Message);
    }

    [Fact]
    public async Task Criar_ContaInexistente_LancaContaNaoEncontrada()
    {
        var dto = new MetaCriarDto { ValorMeta = 100, DataMeta = new DateOnly(2027, 1, 1), ContaId = 42 };

        await Assert.ThrowsAsync<ContaNaoEncontradaException>(() => _service.CriarMetaAsync(dto));
        await _metas.DidNotReceive().SalvarAlteracoesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Criar_Valida_PersisteMeta()
    {
        var dto = new MetaCriarDto { Nome = " Viagem ", ValorMeta = 100, ValorInicial = 10, DataMeta = new DateOnly(2027, 1, 1), ContaId = 1 };

        await _service.CriarMetaAsync(dto);

        await _metas.Received(1).AdicionarMetaAsync(
            Arg.Is<MetaFinanceira>(m => m.Nome == "Viagem" && m.ValorMeta == 100 && m.ContaId == 1 && m.DataMeta == new DateOnly(2027, 1, 1)),
            Arg.Any<CancellationToken>());
        await _metas.Received(1).SalvarAlteracoesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Apagar_Inexistente_LancaMetaNaoEncontrada()
    {
        await Assert.ThrowsAsync<MetaNaoEncontradaException>(() => _service.ApagarMetaAsync(9));
    }

    [Fact]
    public async Task Buscar_RetornaNomeDaMetaENomeDaConta()
    {
        _metas.BuscarMetaComValorAsync(5, Arg.Any<CancellationToken>()).Returns(new MetaComValor(
            new MetaFinanceira { MetaId = 5, Nome = "Reserva de emergência", ValorMeta = 1000, ValorInicial = 100, DataMeta = new DateOnly(2027, 6, 30), ContaId = 1 },
            "Poupança",
            ValorAportado: 250,
            QuantidadeAportes: 3));

        var meta = await _service.BuscarMetaPorIdAsync(5);

        Assert.Equal("Reserva de emergência", meta.Nome);
        Assert.Equal("Poupança", meta.ContaNome);
        Assert.Equal(250, meta.ValorAportado);
        Assert.Equal(350, meta.ValorAtual);
        Assert.Equal(3, meta.QuantidadeAportes);
    }

    [Fact]
    public async Task Atualizar_TrocandoAContaDeMetaComAportes_LancaConflito()
    {
        var meta = new MetaFinanceira { MetaId = 5, Nome = "Viagem", ValorMeta = 100, ContaId = 1 };
        _metas.BuscarMetaParaEdicaoAsync(5, Arg.Any<CancellationToken>()).Returns(meta);
        _metas.ContarAportesAsync(5, Arg.Any<CancellationToken>()).Returns(2);
        _contas.ExisteContaAsync(2, Arg.Any<CancellationToken>()).Returns(true);

        var ex = await Assert.ThrowsAsync<ConflitoNegocioException>(() => _service.AtualizarMetaAsync(5, new MetaAtualizarDto
        {
            Nome = "Viagem",
            ValorMeta = 100,
            DataMeta = new DateOnly(2027, 1, 1),
            ContaId = 2
        }));

        Assert.Contains("2 aportes", ex.Message);
        Assert.Equal(1, meta.ContaId);
    }
}
