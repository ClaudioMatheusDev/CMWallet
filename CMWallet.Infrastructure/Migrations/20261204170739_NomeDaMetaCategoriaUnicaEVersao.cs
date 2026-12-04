using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMWallet.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NomeDaMetaCategoriaUnicaEVersao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "Transacoes",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<string>(
                name: "Nome",
                table: "MetasFinanceiras",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                // Metas criadas antes desta versão não tinham nome.
                defaultValue: "Meta");

            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "MetasFinanceiras",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "Contas",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "Categorias",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            // O índice único falharia com duplicatas já gravadas: a partir da segunda ocorrência do mesmo
            // nome e tipo, acrescenta o id ao nome (ex.: "Mercado (7)").
            migrationBuilder.Sql("""
                WITH Ordenadas AS (
                    SELECT CategoriaId,
                           ROW_NUMBER() OVER (PARTITION BY Nome, Tipo ORDER BY CategoriaId) AS Ordem
                    FROM Categorias
                )
                UPDATE c
                SET Nome = LEFT(c.Nome, 185) + N' (' + CAST(c.CategoriaId AS nvarchar(10)) + N')'
                FROM Categorias c
                JOIN Ordenadas o ON o.CategoriaId = c.CategoriaId
                WHERE o.Ordem > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nome_Tipo",
                table: "Categorias",
                columns: new[] { "Nome", "Tipo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Categorias_Nome_Tipo",
                table: "Categorias");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Transacoes");

            migrationBuilder.DropColumn(
                name: "Nome",
                table: "MetasFinanceiras");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "MetasFinanceiras");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Contas");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Categorias");
        }
    }
}
