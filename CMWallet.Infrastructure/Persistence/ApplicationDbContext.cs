using CMWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CMWallet.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Conta> Contas { get; set; }
    public DbSet<MetaFinanceira> MetasFinanceiras { get; set; }
    public DbSet<Transacao> Transacoes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        UsarVersaoInformadaComoOriginal();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UsarVersaoInformadaComoOriginal();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>
    /// Os serviços copiam para a entidade a versão que o cliente leu. O EF compara a versão original
    /// no <c>WHERE</c> do UPDATE/DELETE; trocando a original pela informada, uma edição feita a partir
    /// de dados desatualizados falha com <see cref="DbUpdateConcurrencyException"/> em vez de
    /// sobrescrever a alteração de outra pessoa.
    /// </summary>
    private void UsarVersaoInformadaComoOriginal()
    {
        foreach (var entrada in ChangeTracker.Entries())
        {
            if (entrada.State is not (EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            foreach (var propriedade in entrada.Properties)
            {
                if (propriedade.Metadata.IsConcurrencyToken
                    && propriedade.CurrentValue is byte[] { Length: > 0 } informada)
                {
                    propriedade.OriginalValue = informada;
                }
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Datas de negócio usam DateOnly; todo DateTime restante é carimbo de data/hora em UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<DataHoraUtcConverter>();
    }

    /// <summary>
    /// O SQL Server não guarda o <see cref="DateTimeKind"/>; marcar como UTC na leitura faz a API
    /// serializar com o sufixo "Z", e o cliente converte para o fuso local corretamente.
    /// </summary>
    private sealed class DataHoraUtcConverter : ValueConverter<DateTime, DateTime>
    {
        public DataHoraUtcConverter()
            : base(
                valor => valor.Kind == DateTimeKind.Local ? valor.ToUniversalTime() : valor,
                valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc))
        {
        }
    }
}
