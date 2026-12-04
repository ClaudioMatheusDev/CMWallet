using CMWallet.Application;

namespace CMWallet.Tests;

public class RelogioComFusoTests
{
    [Fact]
    public void Criar_SemFuso_UsaHorarioDeBrasilia()
    {
        var relogio = RelogioComFuso.Criar(null);

        // 23h30 de 4/12 em Brasília já é 5/12 em UTC; "hoje" deve continuar sendo 4/12.
        var utc = new DateTimeOffset(2026, 12, 5, 2, 30, 0, TimeSpan.Zero);
        var local = TimeZoneInfo.ConvertTime(utc, relogio.LocalTimeZone);

        Assert.Equal(new DateOnly(2026, 12, 4), DateOnly.FromDateTime(local.DateTime));
    }

    [Fact]
    public void Criar_FusoInexistente_FalhaComMensagemClara()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => RelogioComFuso.Criar("Lugar/Nenhum"));

        Assert.Contains("FusoHorario", ex.Message);
    }
}
