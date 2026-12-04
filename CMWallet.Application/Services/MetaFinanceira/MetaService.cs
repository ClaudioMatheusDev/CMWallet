using CMWallet.Application.Dtos;
using CMWallet.Application.Exceptions;
using CMWallet.Application.Interfaces;
using CMWallet.Domain.Entities;

namespace CMWallet.Application.Services
{
    public class MetaService : IMetaService
    {
        private readonly IMetaRepository _metaRepository;
        private readonly IContaRepository _contaRepository;

        public MetaService(IMetaRepository metaRepository, IContaRepository contaRepository)
        {
            _metaRepository = metaRepository;
            _contaRepository = contaRepository;
        }

        public async Task<int> CriarMetaAsync(MetaCriarDto dto, CancellationToken cancellationToken = default)
        {
            await GarantirContaExisteAsync(dto.ContaId, cancellationToken);

            var meta = new MetaFinanceira
            {
                Nome = dto.Nome.Trim(),
                ValorMeta = dto.ValorMeta,
                ValorInicial = dto.ValorInicial,
                DataMeta = dto.DataMeta!.Value,
                ContaId = dto.ContaId
            };

            await _metaRepository.AdicionarMetaAsync(meta, cancellationToken);
            await _metaRepository.SalvarAlteracoesAsync(cancellationToken);

            return meta.MetaId;
        }

        public async Task<MetaResponseDto> BuscarMetaPorIdAsync(int metaId, CancellationToken cancellationToken = default)
        {
            var meta = await _metaRepository.BuscarMetaComValorAsync(metaId, cancellationToken)
                ?? throw new MetaNaoEncontradaException(metaId);

            return ParaDto(meta);
        }

        public async Task<List<MetaResponseDto>> ListarMetasAsync(CancellationToken cancellationToken = default)
        {
            var metas = await _metaRepository.ListarMetasComValorAsync(cancellationToken);
            return metas.Select(ParaDto).ToList();
        }

        /// <summary>As transações ligadas à meta continuam existindo; apenas deixam de ser aportes.</summary>
        public async Task ApagarMetaAsync(int metaId, CancellationToken cancellationToken = default)
        {
            var meta = await ObterParaEdicaoAsync(metaId, cancellationToken);

            _metaRepository.DeletarMeta(meta);
            await _metaRepository.SalvarAlteracoesAsync(cancellationToken);
        }

        public async Task AtualizarMetaAsync(int metaId, MetaAtualizarDto dto, CancellationToken cancellationToken = default)
        {
            var meta = await ObterParaEdicaoAsync(metaId, cancellationToken);

            if (meta.ContaId != dto.ContaId)
            {
                await GarantirContaExisteAsync(dto.ContaId, cancellationToken);

                // Os aportes são transações da conta atual; mudar a conta os deixaria em outra conta.
                var aportes = await _metaRepository.ContarAportesAsync(metaId, cancellationToken);
                if (aportes > 0)
                {
                    throw new ConflitoNegocioException(
                        $"A meta \"{meta.Nome}\" possui {Texto.Quantidade(aportes, "aporte", "aportes")} na conta atual; " +
                        "a conta dela não pode ser alterada.");
                }
            }

            meta.Nome = dto.Nome.Trim();
            meta.ValorMeta = dto.ValorMeta;
            meta.ValorInicial = dto.ValorInicial;
            meta.DataMeta = dto.DataMeta!.Value;
            meta.ContaId = dto.ContaId;

            if (dto.Versao is { Length: > 0 })
            {
                meta.Versao = dto.Versao;
            }

            await _metaRepository.SalvarAlteracoesAsync(cancellationToken);
        }

        private async Task<MetaFinanceira> ObterParaEdicaoAsync(int metaId, CancellationToken cancellationToken)
        {
            return await _metaRepository.BuscarMetaParaEdicaoAsync(metaId, cancellationToken)
                ?? throw new MetaNaoEncontradaException(metaId);
        }

        private async Task GarantirContaExisteAsync(int contaId, CancellationToken cancellationToken)
        {
            if (!await _contaRepository.ExisteContaAsync(contaId, cancellationToken))
            {
                throw new ContaNaoEncontradaException(contaId);
            }
        }

        private static MetaResponseDto ParaDto(MetaComValor item) => new()
        {
            MetaId = item.Meta.MetaId,
            Nome = item.Meta.Nome,
            ValorMeta = item.Meta.ValorMeta,
            ValorInicial = item.Meta.ValorInicial,
            ValorAportado = item.ValorAportado,
            QuantidadeAportes = item.QuantidadeAportes,
            ValorAtual = item.Meta.ValorInicial + item.ValorAportado,
            DataMeta = item.Meta.DataMeta,
            ContaId = item.Meta.ContaId,
            ContaNome = item.ContaNome,
            Versao = item.Meta.Versao
        };
    }
}
