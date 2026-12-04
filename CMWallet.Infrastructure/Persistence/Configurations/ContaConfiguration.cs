using CMWallet.Domain.Entities;
using CMWallet.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMWallet.Infrastructure.Persistence.Configurations;

public class ContaConfiguration : IEntityTypeConfiguration<Conta>
{
    public void Configure(EntityTypeBuilder<Conta> entity)
    {
        entity.HasKey(c => c.ContaId);

        entity.Property(c => c.Nome)
            .IsRequired()
            .HasMaxLength(200);

        entity.Property(c => c.SaldoInicial)
            .HasColumnType("decimal(18,2)");

        entity.Property(c => c.TipoConta)
            .IsRequired();

        entity.Property(c => c.Versao)
            .IsRowVersion();

        // Sem cascata: excluir um usuário não apaga dados financeiros por acidente.
        entity.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
