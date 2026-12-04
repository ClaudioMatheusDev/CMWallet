namespace CMWallet.Application.Dtos
{
    public class MetaResponseDto
    {
        public int MetaId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal ValorMeta { get; set; }
        public decimal ValorInicial { get; set; }

        /// <summary>Soma dos aportes pagos: entradas ligadas à meta menos saídas (resgates).</summary>
        public decimal ValorAportado { get; set; }

        public int QuantidadeAportes { get; set; }

        /// <summary>Valor guardado até agora: <see cref="ValorInicial"/> + <see cref="ValorAportado"/>.</summary>
        public decimal ValorAtual { get; set; }
        public DateOnly DataMeta { get; set; }
        public int ContaId { get; set; }
        public string ContaNome { get; set; } = string.Empty;

        /// <summary>Versão do registro, para enviar de volta na atualização.</summary>
        public byte[] Versao { get; set; } = [];
    }
}
