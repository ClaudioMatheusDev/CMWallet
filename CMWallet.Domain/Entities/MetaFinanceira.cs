namespace CMWallet.Domain.Entities
{
    public class MetaFinanceira
    {
        public int MetaId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal ValorMeta { get; set; }
        public decimal ValorAtual { get; set; }
        public DateOnly DataMeta { get; set; }
        public int ContaId { get; set; }
        public Conta? Conta { get; set; }

        /// <summary>Versão do registro (rowversion), usada para detectar edições simultâneas.</summary>
        public byte[] Versao { get; set; } = [];
    }
}
