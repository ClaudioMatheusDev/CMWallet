using CMWallet.Application.Interfaces;
using CMWallet.Infrastructure.Identity;
using CMWallet.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

namespace CMWallet.IntegrationTests;

/// <summary>
/// Sobe um SQL Server em container uma vez para todos os testes (requer Docker).
/// Cada teste usa um banco próprio, criado pelas migrations, para não depender da ordem de execução.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>Cria um banco vazio com todas as migrations aplicadas e devolve a connection string.</summary>
    public async Task<string> CriarBancoAsync()
    {
        var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"CMWallet_{Guid.NewGuid():N}"
        };

        await using var contexto = CriarContexto(builder.ConnectionString);
        await contexto.Database.MigrateAsync();

        return builder.ConnectionString;
    }

    /// <summary>Banco novo com um usuário já cadastrado, dono dos dados criados pelo teste.</summary>
    public async Task<string> CriarBancoComUsuarioAsync(string usuarioId)
    {
        var connectionString = await CriarBancoAsync();
        await CriarUsuarioAsync(connectionString, usuarioId);
        return connectionString;
    }

    public static async Task CriarUsuarioAsync(string connectionString, string usuarioId)
    {
        await using var contexto = CriarContexto(connectionString);
        var email = $"{usuarioId}@teste.local";
        contexto.Users.Add(new Usuario
        {
            Id = usuarioId,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant()
        });
        await contexto.SaveChangesAsync();
    }

    /// <summary>Contexto que enxerga e grava dados como <paramref name="usuarioId"/> (ou como ninguém, se nulo).</summary>
    public static ApplicationDbContext CriarContexto(string connectionString, string? usuarioId = null) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options, new UsuarioFixo(usuarioId));

    public sealed record UsuarioFixo(string? Id) : IUsuarioAtual;
}

[CollectionDefinition(Nome)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "SQL Server";
}
