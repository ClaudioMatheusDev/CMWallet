using CMWallet.Domain.Enums;

namespace CMWallet.Domain.Entities
{
    public class Transacao : IPertenceAUsuario
    {
        public int TransacaoId { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateOnly Data { get; set; }
        public Tipo Tipo { get; set; }
        public int CategoriaId { get; set; }
        public Categoria Categoria { get; set; } = null!;
        public int ContaId { get; set; }
        public Conta Conta { get; set; } = null!;
        public bool Pago { get; set; }

        /// <summary>Meta para a qual esta transação é um aporte (entrada) ou um resgate (saída).</summary>
        public int? MetaId { get; set; }
        public MetaFinanceira? Meta { get; set; }
        public DateTime DataCriacao { get; set; }
        public string? UsuarioId { get; set; }

        /// <summary>Versão do registro (rowversion), usada para detectar edições simultâneas.</summary>
        public byte[] Versao { get; set; } = [];
    }
}
