namespace CMWallet.Domain.Entities
{
    public class MetaFinanceira : IPertenceAUsuario
    {
        public int MetaId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal ValorMeta { get; set; }

        /// <summary>
        /// Valor já guardado antes de a meta ser acompanhada pelo app. O valor atual é este valor
        /// mais os aportes (transações pagas ligadas à meta).
        /// </summary>
        public decimal ValorInicial { get; set; }

        public DateOnly DataMeta { get; set; }
        public int ContaId { get; set; }
        public Conta? Conta { get; set; }
        public ICollection<Transacao> Aportes { get; set; } = new List<Transacao>();
        public string? UsuarioId { get; set; }

        /// <summary>Versão do registro (rowversion), usada para detectar edições simultâneas.</summary>
        public byte[] Versao { get; set; } = [];
    }
}
