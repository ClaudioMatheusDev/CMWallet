using CMWallet.Domain.Entities;
using CMWallet.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMWallet.Infrastructure.Persistence.Configurations;

public class MetaFinanceiraConfiguration : IEntityTypeConfiguration<MetaFinanceira>
{
    public void Configure(EntityTypeBuilder<MetaFinanceira> entity)
    {
        entity.HasKey(m => m.MetaId);

        entity.Property(m => m.Nome)
            .IsRequired()
            .HasMaxLength(100);

        entity.Property(m => m.ValorMeta)
            .HasColumnType("decimal(18,2)");

        entity.Property(m => m.ValorInicial)
            .HasColumnType("decimal(18,2)");

        entity.Property(m => m.DataMeta)
            .IsRequired();

        entity.Property(m => m.Versao)
            .IsRowVersion();

        // Sem cascata: excluir um usuário não apaga dados financeiros por acidente.
        entity.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(m => m.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Excluir uma conta com metas é bloqueado pelo serviço; a FK garante o mesmo no banco.
        entity.HasOne(m => m.Conta)
            .WithMany(c => c.MetasFinanceiras)
            .HasForeignKey(m => m.ContaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
