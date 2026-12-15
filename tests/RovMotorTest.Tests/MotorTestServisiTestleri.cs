using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.Tests;

public sealed class MotorTestServisiTestleri
{
    private static void Ilerlet(SahteSaat saat, MotorTestServisi servis, int adet, int aralikMs)
    {
        for (var i = 0; i < adet; i++)
        {
            saat.Ilerlet(aralikMs);
            servis.Tick();
        }
    }

    [Fact]
    public void BaglantiYokken_KomutVeTestReddedilir()
    {
        var (servis, _, _, _, _) = TestKurulum.Hazirla();
        using var _servis = servis;

        Assert.False(servis.MotorHedefAyarla(1, 50));
        Assert.False(servis.OtomatikTestiBaslat(TestKapsami.IkiMotor));
        Assert.False(servis.MotorlarAktif);
    }

    [Fact]
    public void ManuelKomut_RampaliUygulanirVeNotrlenir()
    {
        var (servis, arac, saat, _, _) = TestKurulum.Hazirla();
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.MotorHedefAyarla(1, 50));
        Assert.True(servis.MotorlarAktif);

        Ilerlet(saat, servis, 40, 50);

        var durum = servis.MotorDurumlari.Single(m => m.MotorNo == 1);
        Assert.InRange(durum.CikisYuzde, 48, 50);
        Assert.InRange(arac.CikisYuzdesi(1), 48, 50);

        servis.MotorlariNotrle();
        Ilerlet(saat, servis, 60, 50);

        Assert.False(servis.MotorlarAktif);
        Assert.Equal(0, arac.CikisYuzdesi(1), 3);
    }

    [Fact]
    public void BaglantiKopunca_AcilDurdurmaVeKilit()
    {
        var (servis, arac, saat, uyarilar, _) = TestKurulum.Hazirla();
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();
        Assert.True(servis.MotorHedefAyarla(1, 50));
        Ilerlet(saat, servis, 10, 100);

        arac.BaglantiyiKopar();
        servis.Tick();

        Assert.False(servis.MotorlarAktif);
        Assert.True(servis.Kilitli);
        Assert.Equal(0, arac.CikisYuzdesi(1), 3);
        Assert.Contains(uyarilar, u => u.Contains("Bağlantı koptu"));
    }

    [Fact]
    public void AsiriAkim_AcilDurdurmaTetikler()
    {
        var ayarlar = new TestAyarlari { LimitAsimSuresiMs = 300 };
        var (servis, arac, saat, uyarilar, _) = TestKurulum.Hazirla(ayarlar);
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();
        arac.ArizaAyarla(0, SimulasyonAriza.AkimAsimi);
        Assert.True(servis.MotorHedefAyarla(1, 50));

        for (var i = 0; i < 100 && servis.MotorlarAktif; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        Assert.False(servis.MotorlarAktif);
        Assert.True(servis.Kilitli);
        Assert.Equal(0, arac.CikisYuzdesi(1), 3);
        Assert.Contains(uyarilar, u => u.Contains("Akım limiti"));
    }

    [Fact]
    public void TelemetriYok_AcilDurdurmaTetikler()
    {
        var (servis, arac, saat, uyarilar, _) = TestKurulum.Hazirla();
        using var _servis = servis;
        arac.ArizaAyarla(0, SimulasyonAriza.TelemetriYok);
        servis.Baslat();
        servis.Tick();
        Assert.True(servis.MotorHedefAyarla(1, 50));

        for (var i = 0; i < 80 && servis.MotorlarAktif; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        Assert.False(servis.MotorlarAktif);
        Assert.Contains(uyarilar, u => u.Contains("Telemetri yanıtı yok"));
    }

    [Fact]
    public void OtomatikTest_SaglikliMotorlarda_PassRaporuUretir()
    {
        var (servis, _, saat, _, raporlar) = TestKurulum.Hazirla();
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.OtomatikTestiBaslat(TestKapsami.IkiMotor));
        Assert.True(servis.OtomatikTestCalisiyor);

        for (var i = 0; i < 400 && raporlar.Count == 0; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        var rapor = Assert.Single(raporlar);
        var nedenler = string.Join(
            " | ",
            rapor.Motorlar.SelectMany(m => m.Nedenler.Select(n => $"Motor {m.MotorNo}: {n}")));

        Assert.True(rapor.Gecti, nedenler);
        Assert.True(rapor.Tamamlandi);
        Assert.Equal(2, rapor.Motorlar.Count);
        Assert.False(servis.OtomatikTestCalisiyor);
        Assert.Equal("PASS - Tüm motorlar sağlıklı", rapor.Ozet);
    }

    [Fact]
    public void OtomatikTest_StallOlanMotorda_FailRaporuUretir()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.OtomatikTest.Adimlar =
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 200 },
            new TestAdimi { HedefYuzde = 50, SureMs = 3000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 200 }
        ];
        var (servis, arac, saat, _, raporlar) = TestKurulum.Hazirla(ayarlar);
        using var _servis = servis;
        arac.ArizaAyarla(2, SimulasyonAriza.Stall);
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.OtomatikTestiBaslat(TestKapsami.IkiMotor));

        for (var i = 0; i < 300 && raporlar.Count == 0; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        var rapor = Assert.Single(raporlar);
        Assert.False(rapor.Gecti);
        Assert.True(rapor.Tamamlandi);

        var motor2 = rapor.Motorlar.Single(m => m.MotorNo == 2);
        Assert.False(motor2.Gecti);
        Assert.True(motor2.StallTespitEdildi);
        Assert.Contains(motor2.Nedenler, n => n.Contains("Stall"));
    }

    [Fact]
    public void OtomatikTest_TersYonArizasinda_FailRaporuUretir()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.OtomatikTest.Adimlar =
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 200 },
            new TestAdimi { HedefYuzde = 50, SureMs = 3000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 200 }
        ];
        var (servis, arac, saat, _, raporlar) = TestKurulum.Hazirla(ayarlar);
        using var _servis = servis;
        arac.ArizaAyarla(1, SimulasyonAriza.TersYon);
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.OtomatikTestiBaslat(TestKapsami.IkiMotor));

        for (var i = 0; i < 300 && raporlar.Count == 0; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        var rapor = Assert.Single(raporlar);
        Assert.False(rapor.Gecti);
        Assert.True(rapor.Tamamlandi);

        var motor1 = rapor.Motorlar.Single(m => m.MotorNo == 1);
        var motor2 = rapor.Motorlar.Single(m => m.MotorNo == 2);
        Assert.False(motor1.Gecti);
        Assert.True(motor1.TersYonTespitEdildi);
        Assert.Contains(motor1.Nedenler, n => n.Contains("Ters dönüş"));
        Assert.True(motor2.Gecti);
    }

    [Fact]
    public void OtomatikTest_EskiTelemetri_SaglikOrneklerineGirmez()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.OtomatikTest.Adimlar =
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 500 }
        ];
        var saat = new SahteSaat();
        var sim = new SimulasyonAraci(ayarlar);
        using var arac = new EskiTelemetriAraci(sim, TimeSpan.FromSeconds(5));
        using var servis = new MotorTestServisi(arac, new BosLoglayici(), ayarlar, saat.Oku);
        var raporlar = new List<SaglikRaporu>();
        servis.RaporHazir += (_, rapor) => raporlar.Add(rapor);
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.OtomatikTestiBaslat(TestKapsami.IkiMotor));

        for (var i = 0; i < 100 && raporlar.Count == 0; i++)
        {
            saat.Ilerlet(50);
            servis.Tick();
        }

        var rapor = Assert.Single(raporlar);
        Assert.Equal(2, rapor.Motorlar.Count);
        Assert.All(rapor.Motorlar, motor =>
        {
            Assert.False(motor.Gecti);
            Assert.False(motor.TelemetriAlindi);
            Assert.Equal(0, motor.TelemetriOrnekSayisi);
            Assert.False(motor.PwmVerisiVar);
            Assert.Contains(motor.Nedenler, n => n.Contains("Telemetri yanıtı yok"));
        });
    }

    [Fact]
    public void AcilDurdurma_Sonrasi_KilitSuresi_Beklenir()
    {
        var (servis, _, saat, _, _) = TestKurulum.Hazirla();
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();

        servis.AcilDurdur("test");

        Assert.True(servis.Kilitli);
        Assert.False(servis.MotorHedefAyarla(1, 10));

        saat.Ilerlet(5_000);
        Assert.True(servis.Kilitli);
        Assert.False(servis.MotorHedefAyarla(1, 10));

        saat.Ilerlet(5_001);
        servis.Tick();

        Assert.False(servis.Kilitli);
        Assert.True(servis.MotorHedefAyarla(1, 10));
        Assert.True(servis.MotorlarAktif);
    }

    [Fact]
    public void CalisanMotorda_AyarDegisikligi_Reddedilir()
    {
        var (servis, _, _, _, _) = TestKurulum.Hazirla();
        using var _servis = servis;
        servis.Baslat();
        servis.Tick();

        Assert.True(servis.MotorHedefAyarla(1, 50));
        var yeni = servis.Ayarlar;
        yeni.RampaHiziYuzdeSaniye = 50;

        Assert.False(servis.AyarlariGuncelle(yeni));

        servis.AcilDurdur("test");
        Assert.False(servis.MotorlarAktif);
        Assert.True(servis.AyarlariGuncelle(yeni));
        Assert.Equal(50, servis.Ayarlar.RampaHiziYuzdeSaniye);
    }
}
