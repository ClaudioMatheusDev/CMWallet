using CMWallet.Domain.Entities;
using CMWallet.Domain.Enums;

namespace CMWallet.Application.Interfaces
{
    public interface ICategoriaRepository
    {
        Task AdicionarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken = default);

        /// <summary>Categoria rastreada pelo contexto, para alteração ou exclusão.</summary>
        Task<Categoria?> BuscarCategoriaParaEdicaoAsync(int categoriaId, CancellationToken cancellationToken = default);

        Task<Categoria?> BuscarCategoriaPorIdAsync(int categoriaId, CancellationToken cancellationToken = default);

        Task<List<Categoria>> ListarTodasCategoriasAsync(CancellationToken cancellationToken = default);

        /// <summary>Indica se já existe outra categoria com o mesmo nome e tipo (sem diferenciar maiúsculas).</summary>
        Task<bool> ExisteCategoriaComNomeAsync(string nome, Tipo tipo, int? ignorarCategoriaId, CancellationToken cancellationToken = default);

        Task<int> ContarTransacoesAsync(int categoriaId, CancellationToken cancellationToken = default);

        void DeletarCategoria(Categoria categoria);

        Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
    }
}
