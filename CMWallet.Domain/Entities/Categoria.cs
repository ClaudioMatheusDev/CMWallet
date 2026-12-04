using CMWallet.Domain.Enums;

namespace CMWallet.Domain.Entities
{
    public class Categoria
    {
        public int CategoriaId { get; set; }
        public required string Nome { get; set; }
        public Tipo Tipo { get; set; }

        /// <summary>Versão do registro (rowversion), usada para detectar edições simultâneas.</summary>
        public byte[] Versao { get; set; } = [];
        public ICollection<Transacao> Transacoes { get; set; } = new List<Transacao>();
    }
}
