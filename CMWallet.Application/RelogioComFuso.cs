namespace CMWallet.Application;

/// <summary>
/// Relógio do sistema com o fuso horário do negócio, e não o da máquina. Assim, "hoje" (data padrão de
/// uma transação e mês corrente do resumo) é o mesmo num servidor em UTC e num computador no Brasil.
/// </summary>
public sealed class RelogioComFuso : TimeProvider
{
    public const string FusoPadrao = "America/Sao_Paulo";

    private readonly TimeZoneInfo _fuso;

    public RelogioComFuso(TimeZoneInfo fuso)
    {
        _fuso = fuso;
    }

    public override TimeZoneInfo LocalTimeZone => _fuso;

    /// <summary>Lê o fuso pelo id IANA (ex.: <c>America/Sao_Paulo</c>) ou do Windows.</summary>
    public static RelogioComFuso Criar(string? idFuso)
    {
        var id = string.IsNullOrWhiteSpace(idFuso) ? FusoPadrao : idFuso.Trim();
        try
        {
            return new RelogioComFuso(TimeZoneInfo.FindSystemTimeZoneById(id));
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException(
                $"O fuso horário \"{id}\" configurado em 'FusoHorario' não existe nesta máquina.", ex);
        }
    }
}
