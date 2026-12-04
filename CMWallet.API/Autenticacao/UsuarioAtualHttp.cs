using System.Security.Claims;
using CMWallet.Application.Interfaces;

namespace CMWallet.API.Autenticacao;

/// <summary>Lê o usuário do cookie de sessão da requisição em andamento.</summary>
public sealed class UsuarioAtualHttp : IUsuarioAtual
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UsuarioAtualHttp(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? Id => _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
