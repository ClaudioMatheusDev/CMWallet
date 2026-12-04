using CMWallet.Application.Exceptions;
using CMWallet.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CMWallet.API.Controllers.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly CadastroDeUsuarios _cadastro;
    private readonly SignInManager<Usuario> _signInManager;
    private readonly UserManager<Usuario> _userManager;

    public AuthController(CadastroDeUsuarios cadastro, SignInManager<Usuario> signInManager, UserManager<Usuario> userManager)
    {
        _cadastro = cadastro;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    /// <summary>Cria a conta e já inicia a sessão.</summary>
    [AllowAnonymous]
    [HttpPost("cadastro")]
    public async Task<ActionResult<UsuarioResponseDto>> Cadastrar([FromBody] CadastroDto dto, CancellationToken cancellationToken)
    {
        var email = dto.Email.Trim();
        var (resultado, usuario) = await _cadastro.CadastrarAsync(email, dto.Senha, cancellationToken);

        if (!resultado.Succeeded)
        {
            var mensagem = string.Join(" ", resultado.Errors.Select(e => e.Description).Distinct());
            if (resultado.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                throw new ConflitoNegocioException(mensagem);
            }
            throw new ValidacaoNegocioException(mensagem);
        }

        await _signInManager.SignInAsync(usuario, isPersistent: true);
        return StatusCode(StatusCodes.Status201Created, new UsuarioResponseDto(email));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<UsuarioResponseDto>> Entrar([FromBody] LoginDto dto)
    {
        var resultado = await _signInManager.PasswordSignInAsync(dto.Email.Trim(), dto.Senha, dto.Lembrar, lockoutOnFailure: true);

        if (resultado.IsLockedOut)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Conta bloqueada",
                detail: "Muitas tentativas sem sucesso. Aguarde alguns minutos e tente novamente.");
        }
        if (!resultado.Succeeded)
        {
            // A mesma mensagem para e-mail inexistente e senha errada, para não revelar quem tem conta.
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Não autenticado",
                detail: "E-mail ou senha incorretos.");
        }

        return Ok(new UsuarioResponseDto(dto.Email.Trim()));
    }

    [AllowAnonymous]
    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>Usuário da sessão atual; 401 se não houver sessão.</summary>
    [HttpGet("eu")]
    public async Task<ActionResult<UsuarioResponseDto>> Eu()
    {
        var usuario = await _userManager.GetUserAsync(User);
        if (usuario?.Email is not string email)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Não autenticado", detail: "Entre na sua conta para continuar.");
        }
        return Ok(new UsuarioResponseDto(email));
    }
}
