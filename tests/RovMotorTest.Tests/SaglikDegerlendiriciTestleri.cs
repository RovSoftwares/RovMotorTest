using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Tests;

public sealed class SaglikDegerlendiriciTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static MotorTelemetri Telemetri(
        double pwm,
        double rpm,
        double akim,
        double voltaj) => new(1, pwm, rpm, akim, voltaj, Zaman);

    private static void Ornekler(
        SaglikDegerlendirici saglik,
        double komut,
        MotorTelemetri telemetri,
        int adet = 10)
    {
        for (var i = 0; i < adet; i++)
        {
            saglik.OrnekEkle(1, komut, telemetri, 100);
        }
    }

    [Fact]
    public void SaglikliTelemetri_Gecer()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, 2000, 10, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.True(sonuc.Gecti);
        Assert.Empty(sonuc.Nedenler);
        Assert.True(sonuc.TelemetriAlindi);
        Assert.True(sonuc.UyusmaDegerlendirildi);
        Assert.Equal(1.0, sonuc.UyusmaOrani, 3);
    }

    [Fact]
    public void Stall_TespitEdilir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, 50, 5, 16), 20);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.True(sonuc.StallTespitEdildi);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Stall"));
    }

    [Fact]
    public void NegatifRpm_StallSayilmaz()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, -50, Telemetri(1300, -2000, 8, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.True(sonuc.Gecti);
        Assert.False(sonuc.StallTespitEdildi);
        Assert.Equal(2000, sonuc.MaksRpm, 3);
    }

    [Fact]
    public void UyusmaHatasi_Raporlanir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1500, 2000, 10, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("uyuşmazlığı"));
    }

    [Fact]
    public void AsiriAkim_Raporlanir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, 2000, 40, 16), 1);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Akım"));
    }

    [Fact]
    public void DusukVoltaj_Raporlanir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, 2000, 10, 8), 1);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Voltaj"));
    }

    [Fact]
    public void TelemetriYoksa_Raporlanir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        saglik.OrnekEkle(1, 50, null, 100);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Telemetri"));
    }

    [Fact]
    public void TamamlanmayanTest_Gecmez()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, 2000, 10, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: false, iptalNedeni: "acil durdurma");

        Assert.False(sonuc.Gecti);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("acil durdurma"));
    }

    [Fact]
    public void PozitifKomuttaNegatifRpm_TersYonTespitEdilir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1700, -2000, 8, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.True(sonuc.TersYonTespitEdildi);
        Assert.Equal(10, sonuc.TersYonOrnekSayisi);
        Assert.False(sonuc.StallTespitEdildi);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Ters dönüş"));
    }

    [Fact]
    public void NegatifKomuttaPozitifRpm_TersYonTespitEdilir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, -50, Telemetri(1300, 2000, 8, 16));

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.Gecti);
        Assert.True(sonuc.TersYonTespitEdildi);
        Assert.Equal(10, sonuc.TersYonOrnekSayisi);
        Assert.Contains(sonuc.Nedenler, n => n.Contains("Ters dönüş"));
    }

    [Fact]
    public void EsikAltiRpm_TersYonSayilmaz()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        saglik.OrnekEkle(1, 50, Telemetri(1700, -50, 5, 16), 100);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.False(sonuc.TersYonTespitEdildi);
        Assert.Equal(0, sonuc.TersYonOrnekSayisi);
    }

    [Fact]
    public void NotrTelemetri_PwmVeRpmVerisiRaporlanir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 0, Telemetri(1500, 0, 0.2, 16), 5);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);

        Assert.True(sonuc.Gecti);
        Assert.True(sonuc.PwmVerisiVar);
        Assert.True(sonuc.RpmVerisiVar);
        Assert.Equal(1500, sonuc.PwmMinUs, 3);
        Assert.Equal(1500, sonuc.PwmOrtalamaUs, 3);
        Assert.Equal(1500, sonuc.PwmMaksUs, 3);
        Assert.Equal(5, sonuc.TelemetriOrnekSayisi);
        Assert.False(sonuc.UyusmaDegerlendirildi);
        Assert.Empty(sonuc.Nedenler);
    }

    [Fact]
    public void AyrintiliOlcumler_HesaplanirVeRaporaYazilir()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        saglik.OrnekEkle(1, 0, Telemetri(1500, 0, 0.2, 16.2), 100);
        saglik.OrnekEkle(1, 50, Telemetri(1700, 2000, 10, 16), 100);
        saglik.OrnekEkle(1, 50, Telemetri(1720, 2200, 12, 15), 100);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);
        var rapor = new SaglikRaporu(Zaman, sonuc.Gecti, true, [sonuc]);

        Assert.True(sonuc.Gecti);
        Assert.Equal(3, sonuc.OrnekSayisi);
        Assert.Equal(3, sonuc.TelemetriOrnekSayisi);
        Assert.Equal(1500, sonuc.PwmMinUs, 3);
        Assert.Equal(1640, sonuc.PwmOrtalamaUs, 3);
        Assert.Equal(1720, sonuc.PwmMaksUs, 3);
        Assert.Equal(2, sonuc.UyusmaOrnekSayisi);
        Assert.Equal(0, sonuc.UyusmaHatasi);
        Assert.Equal(1700, sonuc.BeklenenAktifPwmOrtalamaUs, 3);
        Assert.Equal(1710, sonuc.OlcumlenenAktifPwmOrtalamaUs, 3);
        Assert.Equal(1400, sonuc.OrtalamaRpm, 3);
        Assert.Equal(2200, sonuc.MaksRpm, 3);
        Assert.Equal(7.4, sonuc.OrtalamaAkimA, 3);
        Assert.Equal(0.2, sonuc.NotrAkimA, 3);
        Assert.Equal(15, sonuc.MinVoltajV, 3);
        Assert.Equal(15.733333, sonuc.OrtalamaVoltajV, 3);
        Assert.Equal(16.2, sonuc.MaksVoltajV, 3);
        Assert.Equal(1.2, sonuc.VoltajDususuV, 3);
        Assert.Equal(100, sonuc.StallRpmEsigi, 3);
        Assert.Equal(1500, sonuc.StallSuresiMs);
        Assert.Equal(30, sonuc.MaksAkimLimitiA, 3);

        var metin = rapor.RaporMetni;
        Assert.Contains("min 1500 µs / ort 1640 µs / maks 1720 µs", metin);
        Assert.Contains("beklenen ort 1700 µs / ölçülen ort 1710 µs (2 örnek)", metin);
        Assert.Contains("hatalı 0/2 örnek", metin);
        Assert.Contains("ort 1400 / maks 2200", metin);
        Assert.Contains("ort 7,40 A / maks 12,00 A / limit 30,00 A", metin);
        Assert.Contains("Nötr akım  : 0,20 A", metin);
        Assert.Contains("min 15,00 V / ort 15,73 V / maks 16,20 V / düşüş 1,20 V (izin 10,00-30,00 V)", metin);
        Assert.Contains("Olası arıza nedenleri: Belirgin arıza bulgusu yok.", metin);
    }

    [Fact]
    public void AyrintiliRapor_SorunlariVeOlasiNedenleriListeler()
    {
        var saglik = new SaglikDegerlendirici(new TestAyarlari());
        saglik.Sifirla([1]);
        Ornekler(saglik, 50, Telemetri(1500, 50, 40, 8), 20);
        saglik.OrnekEkle(1, 50, Telemetri(1500, -2000, 40, 8), 100);

        var sonuc = saglik.Degerlendir(1, "Sol", tamamlandi: true, iptalNedeni: null);
        var metin = new SaglikRaporu(Zaman, sonuc.Gecti, true, [sonuc]).RaporMetni;

        Assert.False(sonuc.Gecti);
        Assert.Contains("Komut-telemetri uyuşmazlığı", metin);
        Assert.Contains("Stall (tıkanma)", metin);
        Assert.Contains("Akım limiti aşıldı", metin);
        Assert.Contains("Voltaj limiti aşıldı", metin);
        Assert.Contains("Olası arıza nedenleri:", metin);
        Assert.Contains("ESC faz sırası", metin);
        Assert.Contains("Mekanik sıkışma", metin);
        Assert.Contains("Batarya şarjı", metin);
    }
}
