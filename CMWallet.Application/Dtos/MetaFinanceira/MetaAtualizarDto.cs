using System.ComponentModel.DataAnnotations;

namespace CMWallet.Application.Dtos
{
    public class MetaAtualizarDto
    {
        [Required(ErrorMessage = "O nome da meta é obrigatório.")]
        [StringLength(100, ErrorMessage = "O nome da meta deve ter no máximo {1} caracteres.")]
        public string Nome { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "O valor da meta deve ser maior que zero.")]
        public decimal ValorMeta { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "O valor atual não pode ser negativo.")]
        public decimal ValorAtual { get; set; }

        [Required(ErrorMessage = "A data da meta é obrigatória.")]
        public DateOnly? DataMeta { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "A conta é obrigatória.")]
        public int ContaId { get; set; }

        /// <summary>
        /// Versão recebida na leitura. Quando informada, a alteração é recusada (409) se o registro
        /// tiver sido modificado depois disso.
        /// </summary>
        public byte[]? Versao { get; set; }
    }
}
