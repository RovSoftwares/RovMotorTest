using RovMotorTest.Infrastructure;

namespace RovMotorTest.Tests;

public sealed class AkimPaylastiriciTestleri
{
    [Fact]
    public void BilinenEscAkimleriKorunur_KalanAkimOransalPaylasilir()
    {
        var sonuc = AkimPaylastirici.Paylastir(10.0, [3.0, null], [0.2, 0.8]);

        Assert.Equal(3.0, sonuc[0]!.Value, 6);
        Assert.Equal(7.0, sonuc[1]!.Value, 6);
    }

    [Fact]
    public void EscAkimleriYoksa_AgirligaGorePaylastirir()
    {
        var sonuc = AkimPaylastirici.Paylastir(10.0, [null, null], [1, 3]);

        Assert.Equal(2.5, sonuc[0]!.Value, 6);
        Assert.Equal(7.5, sonuc[1]!.Value, 6);
    }

    [Fact]
    public void AgirliklarSifirsa_EsitPaylastirir()
    {
        var sonuc = AkimPaylastirici.Paylastir(4.0, [null, null], [0, 0]);

        Assert.Equal(2.0, sonuc[0]!.Value, 6);
        Assert.Equal(2.0, sonuc[1]!.Value, 6);
    }

    [Fact]
    public void BilinenToplamBataryayiAsarsa_KalanSifirOlur()
    {
        var sonuc = AkimPaylastirici.Paylastir(2.0, [3.0, null], [0, 1]);

        Assert.Equal(3.0, sonuc[0]!.Value, 6);
        Assert.Equal(0.0, sonuc[1]!.Value, 6);
    }

    [Fact]
    public void TumEscAkimleriBiliniyorsa_BataryaAkimiDegistirmez()
    {
        var sonuc = AkimPaylastirici.Paylastir(10.0, [3.0, 4.0], [1, 1]);

        Assert.Equal(3.0, sonuc[0]!.Value, 6);
        Assert.Equal(4.0, sonuc[1]!.Value, 6);
    }

    [Fact]
    public void BataryaAkimiYoksa_BilinmeyenlerNullKalir()
    {
        var sonuc = AkimPaylastirici.Paylastir(null, [3.0, null], [1, 1]);

        Assert.Equal(3.0, sonuc[0]!.Value, 6);
        Assert.Null(sonuc[1]);
    }

    [Fact]
    public void SifirAgirlikliMotor_PayAlmaz()
    {
        var sonuc = AkimPaylastirici.Paylastir(9.0, [null, null, null], [1, 0, 3]);

        Assert.Equal(2.25, sonuc[0]!.Value, 6);
        Assert.Equal(0.0, sonuc[1]!.Value, 6);
        Assert.Equal(6.75, sonuc[2]!.Value, 6);
    }
}
