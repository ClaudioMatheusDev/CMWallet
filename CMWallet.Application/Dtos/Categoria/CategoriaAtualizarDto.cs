using System.ComponentModel.DataAnnotations;
using CMWallet.Domain.Enums;

namespace CMWallet.Application.Dtos
{
    public class CategoriaAtualizarDto
    {
        [Required(ErrorMessage = "O nome da categoria é obrigatório.")]
        [StringLength(200)]
        public string Nome { get; set; } = string.Empty;

        [EnumDataType(typeof(Tipo), ErrorMessage = "Tipo inválido.")]
        public Tipo Tipo { get; set; }

        /// <summary>
        /// Versão recebida na leitura. Quando informada, a alteração é recusada (409) se o registro
        /// tiver sido modificado depois disso.
        /// </summary>
        public byte[]? Versao { get; set; }
    }
}
