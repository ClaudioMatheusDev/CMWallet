using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace CMWallet.IntegrationTests;

/// <summary>Fluxos de autenticação e isolamento pela API real (cookie de sessão, filtros, middleware).</summary>
[Collection(SqlServerCollection.Nome)]
public class AutenticacaoApiTests : IAsyncLifetime
{
    private const string Senha = "senha-segura-123";

    private readonly SqlServerFixture _sql;
    private string _connectionString = string.Empty;
    private WebApplicationFactory<CMWallet.API.Program> _api = null!;

    public AutenticacaoApiTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    public async Task InitializeAsync()
    {
        _connectionString = await _sql.CriarBancoAsync();
        _api = new WebApplicationFactory<CMWallet.API.Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testes")
            .UseSetting("ConnectionStrings:DefaultConnection", _connectionString)
            .UseSetting("Database:AplicarMigrationsAoIniciar", "false"));
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task SemSessao_RotasDeDadosRespondem401ComMensagem()
    {
        var resposta = await _api.CreateClient().GetAsync("/api/contas");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("Entre na sua conta para continuar.", await DetalheAsync(resposta));
    }

    [Fact]
    public async Task HealthCheck_NaoExigeSessao()
    {
        var resposta = await _api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Cadastro_IniciaSessao_EDadosFicamIsoladosPorUsuario()
    {
        var ana = _api.CreateClient();
        var cadastro = await ana.PostAsJsonAsync("/api/auth/cadastro", new { email = "ana@teste.local", senha = Senha });
        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);
        Assert.Contains(cadastro.Headers.GetValues("Set-Cookie"), c => c.StartsWith("cmwallet.sessao=") && c.Contains("httponly") && c.Contains("samesite=strict"));

        var eu = await ana.GetFromJsonAsync<JsonElement>("/api/auth/eu");
        Assert.Equal("ana@teste.local", eu.GetProperty("email").GetString());

        var criada = await ana.PostAsJsonAsync("/api/contas", new { nome = "Conta da Ana", saldoInicial = 10, tipoConta = 1 });
        var contaId = (await criada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("contaId").GetInt32();

        var bruno = _api.CreateClient();
        await bruno.PostAsJsonAsync("/api/auth/cadastro", new { email = "bruno@teste.local", senha = Senha });

        Assert.Equal(0, (await bruno.GetFromJsonAsync<JsonElement>("/api/contas")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await bruno.GetAsync($"/api/contas/{contaId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bruno.DeleteAsync($"/api/contas/{contaId}")).StatusCode);
        Assert.Equal(1, (await ana.GetFromJsonAsync<JsonElement>("/api/contas")).GetArrayLength());
    }

    [Fact]
    public async Task PrimeiroUsuario_AssumeOsDadosGravadosAntesDaAutenticacao()
    {
        await using (var contexto = SqlServerFixture.CriarContexto(_connectionString))
        {
            await contexto.Database.ExecuteSqlRawAsync("""
                INSERT INTO Contas (Nome, SaldoInicial, TipoConta, DataCriacao, DataAtualizacao) VALUES (N'Conta antiga', 50, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
                INSERT INTO Categorias (Nome, Tipo) VALUES (N'Mercado', 2);
                """);
        }

        var primeiro = _api.CreateClient();
        await primeiro.PostAsJsonAsync("/api/auth/cadastro", new { email = "primeiro@teste.local", senha = Senha });
        var segundo = _api.CreateClient();
        await segundo.PostAsJsonAsync("/api/auth/cadastro", new { email = "segundo@teste.local", senha = Senha });

        var contas = await primeiro.GetFromJsonAsync<JsonElement>("/api/contas");
        Assert.Equal("Conta antiga", contas[0].GetProperty("nome").GetString());
        Assert.Equal(1, (await primeiro.GetFromJsonAsync<JsonElement>("/api/categorias")).GetArrayLength());
        Assert.Equal(0, (await segundo.GetFromJsonAsync<JsonElement>("/api/contas")).GetArrayLength());
    }

    [Fact]
    public async Task Login_SenhaErrada_MensagemGenerica_ESairEncerraASessao()
    {
        var cliente = _api.CreateClient();
        await cliente.PostAsJsonAsync("/api/auth/cadastro", new { email = "carla@teste.local", senha = Senha });
        await cliente.PostAsync("/api/auth/sair", null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/auth/eu")).StatusCode);

        var errada = await cliente.PostAsJsonAsync("/api/auth/login", new { email = "carla@teste.local", senha = "outra-senha-1" });
        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        Assert.Equal("E-mail ou senha incorretos.", await DetalheAsync(errada));

        var inexistente = await cliente.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.local", senha = Senha });
        Assert.Equal("E-mail ou senha incorretos.", await DetalheAsync(inexistente));

        var certa = await cliente.PostAsJsonAsync("/api/auth/login", new { email = "CARLA@teste.local", senha = Senha });
        Assert.Equal(HttpStatusCode.OK, certa.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/contas")).StatusCode);
    }

    [Fact]
    public async Task Cadastro_EmailRepetido409_SenhaCurta400()
    {
        var cliente = _api.CreateClient();
        await cliente.PostAsJsonAsync("/api/auth/cadastro", new { email = "dani@teste.local", senha = Senha });

        var repetido = await _api.CreateClient().PostAsJsonAsync("/api/auth/cadastro", new { email = "dani@teste.local", senha = Senha });
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal("Já existe uma conta com este e-mail.", await DetalheAsync(repetido));

        var curta = await _api.CreateClient().PostAsJsonAsync("/api/auth/cadastro", new { email = "eva@teste.local", senha = "123" });
        Assert.Equal(HttpStatusCode.BadRequest, curta.StatusCode);
    }

    private static async Task<string?> DetalheAsync(HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
}
