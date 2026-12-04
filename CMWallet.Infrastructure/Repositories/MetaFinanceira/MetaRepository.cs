using System.Linq.Expressions;
using CMWallet.Application.Dtos;
using CMWallet.Application.Interfaces;
using CMWallet.Domain.Entities;
using CMWallet.Domain.Enums;
using CMWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CMWallet.Infrastructure.Repositories
{
    public class MetaRepository : IMetaRepository
    {
        /// <summary>Entradas pagas ligadas à meta somam; saídas pagas (resgates) subtraem. Calculado no banco.</summary>
        private static readonly Expression<Func<MetaFinanceira, MetaComValor>> ComValor = m => new MetaComValor(
            m,
            m.Conta!.Nome,
            m.Aportes
                .Where(t => t.Pago)
                .Sum(t => (decimal?)(t.Tipo == Tipo.Entrada ? t.Valor : -t.Valor)) ?? 0m,
            m.Aportes.Count());

        private readonly ApplicationDbContext _context;

        public MetaRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AdicionarMetaAsync(MetaFinanceira meta, CancellationToken cancellationToken = default)
        {
            await _context.MetasFinanceiras.AddAsync(meta, cancellationToken);
        }

        public async Task<MetaFinanceira?> BuscarMetaParaEdicaoAsync(int metaId, CancellationToken cancellationToken = default)
        {
            return await _context.MetasFinanceiras.FirstOrDefaultAsync(m => m.MetaId == metaId, cancellationToken);
        }

        public async Task<MetaFinanceira?> BuscarMetaPorIdAsync(int metaId, CancellationToken cancellationToken = default)
        {
            return await _context.MetasFinanceiras
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MetaId == metaId, cancellationToken);
        }

        public async Task<MetaComValor?> BuscarMetaComValorAsync(int metaId, CancellationToken cancellationToken = default)
        {
            return await _context.MetasFinanceiras
                .AsNoTracking()
                .Where(m => m.MetaId == metaId)
                .Select(ComValor)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<MetaComValor>> ListarMetasComValorAsync(CancellationToken cancellationToken = default)
        {
            return await _context.MetasFinanceiras
                .AsNoTracking()
                .OrderBy(m => m.DataMeta)
                .ThenBy(m => m.Nome)
                .Select(ComValor)
                .ToListAsync(cancellationToken);
        }

        public async Task<int> ContarAportesAsync(int metaId, CancellationToken cancellationToken = default)
        {
            return await _context.Transacoes.CountAsync(t => t.MetaId == metaId, cancellationToken);
        }

        public void DeletarMeta(MetaFinanceira meta)
        {
            _context.MetasFinanceiras.Remove(meta);
        }

        public async Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
