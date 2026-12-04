using CMWallet.Domain.Entities;

namespace CMWallet.Application.Dtos
{
    /// <summary>Meta lida junto com o saldo dos aportes (entradas pagas − saídas pagas ligadas a ela), calculado pelo banco.</summary>
    public sealed record MetaComValor(MetaFinanceira Meta, string ContaNome, decimal ValorAportado, int QuantidadeAportes);
}
