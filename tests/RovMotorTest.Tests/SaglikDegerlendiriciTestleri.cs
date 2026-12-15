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
}
