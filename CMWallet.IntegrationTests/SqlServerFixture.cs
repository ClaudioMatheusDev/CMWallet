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
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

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

    public static ApplicationDbContext CriarContexto(string connectionString) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
}

[CollectionDefinition(Nome)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "SQL Server";
}
