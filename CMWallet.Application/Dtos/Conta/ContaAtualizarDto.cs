using System.ComponentModel.DataAnnotations;
using CMWallet.Domain.Enums;

namespace CMWallet.Application.Dtos
{
    public class ContaAtualizarDto
    {
        [Required(ErrorMessage = "O nome da conta é obrigatório.")]
        [StringLength(200)]
        public string Nome { get; set; } = string.Empty;

        [Range(typeof(decimal), "-9999999999999999", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "O saldo inicial está fora do limite permitido.")]
        public decimal SaldoInicial { get; set; }

        [EnumDataType(typeof(TipoConta), ErrorMessage = "Tipo de conta inválido.")]
        public TipoConta TipoConta { get; set; }

        /// <summary>
        /// Versão recebida na leitura. Quando informada, a alteração é recusada (409) se o registro
        /// tiver sido modificado depois disso.
        /// </summary>
        public byte[]? Versao { get; set; }
    }
}
