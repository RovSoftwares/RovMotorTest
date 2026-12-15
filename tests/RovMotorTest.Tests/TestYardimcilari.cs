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

internal sealed class EskiTelemetriAraci : IAracBaglantisi
{
    private readonly IAracBaglantisi _ic;
    private readonly TimeSpan _gecikme;

    public EskiTelemetriAraci(IAracBaglantisi ic, TimeSpan gecikme)
    {
        _ic = ic;
        _gecikme = gecikme;
        _ic.DurumDegisti += (_, durum) => DurumDegisti?.Invoke(this, durum);
        _ic.TelemetriGeldi += (_, telemetri) =>
            TelemetriGeldi?.Invoke(this, telemetri with { Zaman = telemetri.Zaman - _gecikme });
        _ic.HataOlustu += (_, mesaj) => HataOlustu?.Invoke(this, mesaj);
    }

    public string Ad => _ic.Ad;

    public BaglantiDurumu Durum => _ic.Durum;

    public event EventHandler<BaglantiDurumu>? DurumDegisti;

    public event EventHandler<MotorTelemetri>? TelemetriGeldi;

    public event EventHandler<string>? HataOlustu;

    public void Baslat() => _ic.Baslat();

    public void Durdur() => _ic.Durdur();

    public void AyarlariGuncelle(TestAyarlari ayarlar) => _ic.AyarlariGuncelle(ayarlar);

    public void KomutGonder(IReadOnlyList<MotorKomutu> komutlar) => _ic.KomutGonder(komutlar);

    public void AcilNotrle() => _ic.AcilNotrle();

    public void Tick(DateTimeOffset simdi) => _ic.Tick(simdi);

    public void Dispose() => _ic.Dispose();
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
