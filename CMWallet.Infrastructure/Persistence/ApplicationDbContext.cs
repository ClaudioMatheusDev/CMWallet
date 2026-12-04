using CMWallet.Application.Interfaces;
using CMWallet.Domain.Entities;
using CMWallet.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CMWallet.Infrastructure.Persistence;

public sealed class ApplicationDbContext : IdentityDbContext<Usuario>, IDataProtectionKeyContext
{
    private readonly IUsuarioAtual? _usuarioAtual;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IUsuarioAtual? usuarioAtual = null)
        : base(options)
    {
        _usuarioAtual = usuarioAtual;
    }

    /// <summary>Usuário cujos dados este contexto enxerga. Lido a cada consulta pelos filtros globais.</summary>
    private string? UsuarioIdAtual => _usuarioAtual?.Id;

    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Conta> Contas { get; set; }
    public DbSet<MetaFinanceira> MetasFinanceiras { get; set; }
    public DbSet<Transacao> Transacoes { get; set; }

    /// <summary>Chaves que protegem o cookie de sessão; no banco, o login sobrevive a reinícios e réplicas.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Cada usuário só enxerga os próprios registros, em toda consulta (inclusive em navegações e
        // subconsultas, como o cálculo do saldo). Sem usuário autenticado, nada é retornado: o
        // "UsuarioId != null" impede que um id nulo case com os registros antigos, ainda sem dono.
        modelBuilder.Entity<Conta>().HasQueryFilter(e => e.UsuarioId != null && e.UsuarioId == UsuarioIdAtual);
        modelBuilder.Entity<Categoria>().HasQueryFilter(e => e.UsuarioId != null && e.UsuarioId == UsuarioIdAtual);
        modelBuilder.Entity<Transacao>().HasQueryFilter(e => e.UsuarioId != null && e.UsuarioId == UsuarioIdAtual);
        modelBuilder.Entity<MetaFinanceira>().HasQueryFilter(e => e.UsuarioId != null && e.UsuarioId == UsuarioIdAtual);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Os filtros acima também valem para as entidades relacionadas (conta e categoria de uma transação),
        // e todas pertencem ao mesmo usuário; o aviso do EF sobre navegações obrigatórias não se aplica.
        optionsBuilder.ConfigureWarnings(avisos =>
            avisos.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AtribuirDono();
        UsarVersaoInformadaComoOriginal();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AtribuirDono();
        UsarVersaoInformadaComoOriginal();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>Todo registro novo pertence ao usuário autenticado; o dono de um registro nunca muda.</summary>
    private void AtribuirDono()
    {
        foreach (var entrada in ChangeTracker.Entries<IPertenceAUsuario>())
        {
            if (entrada.State == EntityState.Added)
            {
                entrada.Entity.UsuarioId = UsuarioIdAtual
                    ?? throw new InvalidOperationException("Não há usuário autenticado para ser dono do registro.");
            }
            else if (entrada.State == EntityState.Modified)
            {
                entrada.Property(e => e.UsuarioId).IsModified = false;
            }
        }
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
