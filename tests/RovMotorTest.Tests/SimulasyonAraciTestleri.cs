using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.Tests;

public sealed class SimulasyonAraciTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void KomutKesilince_Failsafe_Sifirlar()
    {
        var arac = new SimulasyonAraci();
        arac.Baslat();
        arac.Tick(Zaman);
        arac.KomutGonder([new MotorKomutu(1, 50), new MotorKomutu(2, 50)]);
        arac.Tick(Zaman.AddMilliseconds(100));

        Assert.Equal(50, arac.CikisYuzdesi(1), 3);
        Assert.Equal(50, arac.CikisYuzdesi(2), 3);

        arac.Tick(Zaman.AddMilliseconds(400));
        Assert.Equal(50, arac.CikisYuzdesi(1), 3);

        arac.Tick(Zaman.AddMilliseconds(700));
        Assert.Equal(0, arac.CikisYuzdesi(1), 3);
        Assert.Equal(0, arac.CikisYuzdesi(2), 3);
    }

    [Fact]
    public void Baslat_TumMotorlarIcinTelemetriUretir()
    {
        var arac = new SimulasyonAraci();
        var telemetriler = new List<MotorTelemetri>();
        arac.TelemetriGeldi += (_, telemetri) => telemetriler.Add(telemetri);

        arac.Baslat();
        arac.Tick(Zaman);

        Assert.Equal(2, telemetriler.Count);
        Assert.All(telemetriler, t => Assert.Equal(1500, t.PwmUs!.Value, 3));
        Assert.All(telemetriler, t => Assert.NotNull(t.Rpm));
        Assert.All(telemetriler, t => Assert.NotNull(t.AkimA));
        Assert.All(telemetriler, t => Assert.NotNull(t.VoltajV));
    }

    [Fact]
    public void TelemetriYokArizasi_SadeceSecilenMotoruSusturur()
    {
        var arac = new SimulasyonAraci();
        var telemetriler = new List<MotorTelemetri>();
        arac.TelemetriGeldi += (_, telemetri) => telemetriler.Add(telemetri);
        arac.ArizaAyarla(2, SimulasyonAriza.TelemetriYok);

        arac.Baslat();
        arac.Tick(Zaman);

        var tek = Assert.Single(telemetriler);
        Assert.Equal(1, tek.MotorNo);
    }

    [Fact]
    public void GecersizMotorArizasi_HataOlayiYayinlar()
    {
        var arac = new SimulasyonAraci();
        var hatalar = new List<string>();
        arac.HataOlustu += (_, mesaj) => hatalar.Add(mesaj);

        arac.ArizaAyarla(9, SimulasyonAriza.Stall);

        var hata = Assert.Single(hatalar);
        Assert.Contains("9", hata);
        Assert.Equal(0, arac.CikisYuzdesi(9), 3);
    }

    [Fact]
    public void BaglantiKopunca_CikislarSifirlanir()
    {
        var arac = new SimulasyonAraci();
        var durumlar = new List<BaglantiDurumu>();
        arac.DurumDegisti += (_, durum) => durumlar.Add(durum);
        arac.Baslat();
        arac.Tick(Zaman);
        arac.KomutGonder([new MotorKomutu(1, 40)]);

        arac.BaglantiyiKopar();

        Assert.Equal(0, arac.CikisYuzdesi(1), 3);
        Assert.True(arac.DisarmEdildi);
        Assert.Equal([BaglantiDurumu.Bagli, BaglantiDurumu.Kopuk], durumlar);
    }

    [Fact]
    public void TersYonArizasi_RpmYonunuTersler()
    {
        var arac = new SimulasyonAraci();
        var telemetriler = new List<MotorTelemetri>();
        arac.TelemetriGeldi += (_, telemetri) => telemetriler.Add(telemetri);
        arac.ArizaAyarla(1, SimulasyonAriza.TersYon);
        arac.Baslat();
        arac.Tick(Zaman);

        arac.KomutGonder([new MotorKomutu(1, 50), new MotorKomutu(2, 50)]);
        telemetriler.Clear();
        arac.Tick(Zaman.AddMilliseconds(100));
        arac.Tick(Zaman.AddMilliseconds(200));

        var motor1 = telemetriler.Last(t => t.MotorNo == 1);
        var motor2 = telemetriler.Last(t => t.MotorNo == 2);
        Assert.True(motor1.Rpm < 0, $"Motor 1 RPM: {motor1.Rpm}");
        Assert.True(motor2.Rpm > 0, $"Motor 2 RPM: {motor2.Rpm}");

        arac.KomutGonder([new MotorKomutu(1, -50), new MotorKomutu(2, -50)]);
        telemetriler.Clear();
        arac.Tick(Zaman.AddMilliseconds(300));
        arac.Tick(Zaman.AddMilliseconds(400));

        motor1 = telemetriler.Last(t => t.MotorNo == 1);
        motor2 = telemetriler.Last(t => t.MotorNo == 2);
        Assert.True(motor1.Rpm > 0, $"Motor 1 RPM: {motor1.Rpm}");
        Assert.True(motor2.Rpm < 0, $"Motor 2 RPM: {motor2.Rpm}");
    }
}
