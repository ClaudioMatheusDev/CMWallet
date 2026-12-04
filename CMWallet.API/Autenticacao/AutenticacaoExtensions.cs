using CMWallet.Application.Interfaces;
using CMWallet.Infrastructure.Identity;
using CMWallet.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CMWallet.API.Autenticacao;

public static class AutenticacaoExtensions
{
    public const string NomeDoCookie = "cmwallet.sessao";

    /// <summary>
    /// Login próprio com ASP.NET Core Identity e sessão em cookie HttpOnly. Toda rota exige usuário
    /// autenticado, salvo as marcadas com <see cref="AllowAnonymousAttribute"/>.
    /// </summary>
    public static IServiceCollection AddAutenticacao(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioAtual, UsuarioAtualHttp>();
        services.AddScoped<CadastroDeUsuarios>();

        services.AddIdentityCore<Usuario>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddErrorDescriber<DescritorDeErrosPtBr>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = NomeDoCookie;
            options.Cookie.HttpOnly = true;
            // Strict: o navegador não envia o cookie em requisições iniciadas por outros sites (CSRF).
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;

            // É uma API: em vez de redirecionar para uma página de login, responde 401/403.
            options.Events.OnRedirectToLogin = contexto =>
                ResponderProblema(contexto, StatusCodes.Status401Unauthorized, "Não autenticado", "Entre na sua conta para continuar.");
            options.Events.OnRedirectToAccessDenied = contexto =>
                ResponderProblema(contexto, StatusCodes.Status403Forbidden, "Acesso negado", "Você não tem permissão para esta operação.");
        });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        // As chaves que assinam o cookie ficam no banco: a sessão continua válida após reiniciar a API.
        services.AddDataProtection()
            .SetApplicationName("CMWallet")
            .PersistKeysToDbContext<ApplicationDbContext>();

        return services;
    }

    private static async Task ResponderProblema(RedirectContext<CookieAuthenticationOptions> contexto, int status, string titulo, string detalhe)
    {
        contexto.Response.StatusCode = status;
        await contexto.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto.HttpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe }
        });
    }
}
