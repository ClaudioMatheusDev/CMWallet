namespace CMWallet.Domain.Entities
{
    /// <summary>Registro que pertence a um único usuário e só pode ser visto e alterado por ele.</summary>
    public interface IPertenceAUsuario
    {
        /// <summary>
        /// Dono do registro. É preenchido automaticamente ao salvar, com o usuário autenticado.
        /// Nulo apenas em dados gravados antes da autenticação, até o primeiro usuário se cadastrar.
        /// </summary>
        string? UsuarioId { get; set; }
    }
}
