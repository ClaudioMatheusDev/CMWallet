using CMWallet.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CMWallet.Infrastructure.Identity;

public sealed class CadastroDeUsuarios
{
    private readonly UserManager<Usuario> _userManager;
    private readonly ApplicationDbContext _context;

    public CadastroDeUsuarios(UserManager<Usuario> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    /// <summary>
    /// Cria o usuário. O primeiro usuário do sistema assume os registros gravados antes da autenticação
    /// existir (sem dono), para que nada se perca. Tudo numa transação: ou o cadastro e a transferência
    /// acontecem juntos, ou nada muda.
    /// </summary>
    public async Task<(IdentityResult Resultado, Usuario Usuario)> CadastrarAsync(
        string email,
        string senha,
        CancellationToken cancellationToken = default)
    {
        var usuario = new Usuario { UserName = email, Email = email };

        await using var transacao = await _context.Database.BeginTransactionAsync(cancellationToken);

        var resultado = await _userManager.CreateAsync(usuario, senha);
        if (!resultado.Succeeded)
        {
            return (resultado, usuario);
        }

        if (await _context.Users.CountAsync(cancellationToken) == 1)
        {
            await AssumirDadosSemDonoAsync(usuario.Id, cancellationToken);
        }

        await transacao.CommitAsync(cancellationToken);
        return (resultado, usuario);
    }

    private async Task AssumirDadosSemDonoAsync(string usuarioId, CancellationToken cancellationToken)
    {
        await _context.Contas.IgnoreQueryFilters().Where(e => e.UsuarioId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.UsuarioId, usuarioId), cancellationToken);
        await _context.Categorias.IgnoreQueryFilters().Where(e => e.UsuarioId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.UsuarioId, usuarioId), cancellationToken);
        await _context.MetasFinanceiras.IgnoreQueryFilters().Where(e => e.UsuarioId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.UsuarioId, usuarioId), cancellationToken);
        await _context.Transacoes.IgnoreQueryFilters().Where(e => e.UsuarioId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.UsuarioId, usuarioId), cancellationToken);
    }
}
