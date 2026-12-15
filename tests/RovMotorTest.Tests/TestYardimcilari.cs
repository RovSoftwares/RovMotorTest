using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.Tests;

internal sealed class SahteSaat
{
    public DateTimeOffset Simdi { get; private set; } =
        new(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(3));

    public DateTimeOffset Oku() => Simdi;

    public void Ilerlet(int milisaniye) => Simdi = Simdi.AddMilliseconds(milisaniye);
}

internal static class TestKurulum
{
    public static (
        MotorTestServisi Servis,
        SimulasyonAraci Arac,
        SahteSaat Saat,
        List<string> Uyarilar,
        List<SaglikRaporu> Raporlar) Hazirla(TestAyarlari? ayarlar = null)
    {
        var saat = new SahteSaat();
        var arac = new SimulasyonAraci(ayarlar);
        var servis = new MotorTestServisi(arac, new BosLoglayici(), ayarlar, saat.Oku);
        var uyarilar = new List<string>();
        var raporlar = new List<SaglikRaporu>();

        servis.Uyari += (_, mesaj) => uyarilar.Add(mesaj);
        servis.RaporHazir += (_, rapor) => raporlar.Add(rapor);

        return (servis, arac, saat, uyarilar, raporlar);
    }
}
