using CMWallet.Application.Interfaces;
using CMWallet.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CMWallet.Application;

public static class DependencyInjection
{
    /// <param name="fusoHorario">
    /// Fuso que define "hoje" para as regras de negócio. Sem valor, usa <see cref="RelogioComFuso.FusoPadrao"/>.
    /// </param>
    public static IServiceCollection AddApplication(this IServiceCollection services, string? fusoHorario = null)
    {
        services.AddSingleton<TimeProvider>(RelogioComFuso.Criar(fusoHorario));

        services.AddScoped<IContaService, ContaService>();
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<ITransacaoService, TransacaoService>();
        services.AddScoped<IMetaService, MetaService>();
        services.AddScoped<IResumoService, ResumoService>();

        return services;
    }
}
