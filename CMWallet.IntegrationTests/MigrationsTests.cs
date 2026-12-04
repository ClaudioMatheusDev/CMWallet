using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CMWallet.IntegrationTests;

[Collection(SqlServerCollection.Nome)]
public class MigrationsTests
{
    private const string AntesDoIndiceUnico = "20261012161930_DatasSemHorarioEExclusaoRestrita";

    private readonly SqlServerFixture _sql;

    public MigrationsTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    [Fact]
    public async Task IndiceUnicoDeCategoria_RenomeiaDuplicatasJaExistentes_EMetasRecebemNome()
    {
        var connectionString = await _sql.CriarBancoAsync();
        await using var contexto = SqlServerFixture.CriarContexto(connectionString);
        var migrator = contexto.GetService<IMigrator>();

        // Volta para antes do índice e grava dados que o violariam.
        await migrator.MigrateAsync(AntesDoIndiceUnico);
        await contexto.Database.ExecuteSqlRawAsync("""
            INSERT INTO Categorias (Nome, Tipo) VALUES (N'Mercado', 2), (N'mercado', 2), (N'Mercado', 1);
            INSERT INTO Contas (Nome, SaldoInicial, TipoConta, DataCriacao, DataAtualizacao) VALUES (N'Corrente', 0, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
            INSERT INTO MetasFinanceiras (ValorMeta, ValorAtual, DataMeta, ContaId) VALUES (100, 0, '2027-01-01', SCOPE_IDENTITY());
            """);

        await migrator.MigrateAsync();

        var categorias = await contexto.Categorias.IgnoreQueryFilters().OrderBy(c => c.CategoriaId).Select(c => c.Nome).ToListAsync();
        Assert.Equal(["Mercado", "mercado (2)", "Mercado"], categorias);
        Assert.Equal("Meta", await contexto.MetasFinanceiras.IgnoreQueryFilters().Select(m => m.Nome).SingleAsync());
    }
}
