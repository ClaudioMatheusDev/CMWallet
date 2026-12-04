namespace CMWallet.Application.Interfaces
{
    /// <summary>Usuário da requisição atual. A persistência usa o id para isolar os dados de cada usuário.</summary>
    public interface IUsuarioAtual
    {
        /// <summary>Id do usuário autenticado; nulo fora de uma requisição autenticada.</summary>
        string? Id { get; }
    }
}
