using CMWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMWallet.Infrastructure.Persistence.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> entity)
    {
        entity.HasKey(c => c.CategoriaId);

        entity.Property(c => c.Nome)
            .IsRequired()
            .HasMaxLength(200);

        entity.Property(c => c.Tipo)
            .IsRequired();

        entity.Property(c => c.Versao)
            .IsRowVersion();

        // Evita duas categorias com o mesmo nome e tipo (a comparação segue a collation do banco,
        // que no SQL Server padrão ignora maiúsculas e minúsculas).
        entity.HasIndex(c => new { c.Nome, c.Tipo })
            .IsUnique();
    }
}
