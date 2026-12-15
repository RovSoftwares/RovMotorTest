using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Tests;

public sealed class TestAyarlariTestleri
{
    [Fact]
    public void VarsayilanAyarlar_Gecerlidir()
    {
        var ayarlar = new TestAyarlari();

        var hatalar = ayarlar.Dogrula();

        Assert.Empty(hatalar);
        Assert.Equal(2, ayarlar.Motorlar.Count);
        Assert.Equal(25, ayarlar.RampaHiziYuzdeSaniye);
        Assert.Equal(10, ayarlar.KomutGonderimHz);
        Assert.Equal(1500, ayarlar.PwmNotrUs);
        Assert.Equal(400, ayarlar.PwmAralikUs);
    }

    [Fact]
    public void NormalizeEt_GecersizDegerleri_Sinirlar()
    {
        var ayarlar = new TestAyarlari
        {
            IpAdresi = "   ",
            BaudRate = 9_999_999,
            RampaHiziYuzdeSaniye = 0,
            PwmNotrUs = 5_000,
            PwmAralikUs = 1,
            MaksAkimA = -5,
            MinVoltajV = 10,
            MaksVoltajV = 5,
            HeartbeatZamanAsimiMs = 1,
            KomutGonderimHz = 500
        };

        ayarlar.NormalizeEt();

        Assert.Equal("192.168.2.2", ayarlar.IpAdresi);
        Assert.Equal(921_600, ayarlar.BaudRate);
        Assert.Equal(1, ayarlar.RampaHiziYuzdeSaniye);
        Assert.Equal(2200, ayarlar.PwmNotrUs);
        Assert.Equal(50, ayarlar.PwmAralikUs);
        Assert.Equal(1, ayarlar.MaksAkimA);
        Assert.True(ayarlar.MaksVoltajV > ayarlar.MinVoltajV);
        Assert.Equal(500, ayarlar.HeartbeatZamanAsimiMs);
        Assert.Equal(50, ayarlar.KomutGonderimHz);
        Assert.Empty(ayarlar.Dogrula());
    }

    [Fact]
    public void NormalizeEt_AyniMotorVeKanalNumaralarini_Duzeltir()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.Motorlar[1].MavlinkMotorNo = ayarlar.Motorlar[0].MavlinkMotorNo;
        ayarlar.Motorlar[1].RcKanal = ayarlar.Motorlar[0].RcKanal;

        ayarlar.NormalizeEt();

        Assert.NotEqual(ayarlar.Motorlar[0].MavlinkMotorNo, ayarlar.Motorlar[1].MavlinkMotorNo);
        Assert.NotEqual(ayarlar.Motorlar[0].RcKanal, ayarlar.Motorlar[1].RcKanal);
        Assert.Equal(2, ayarlar.Motorlar.Select(m => m.MotorNo).Distinct().Count());
    }

    [Fact]
    public void Kopyala_DerinKopya_Olusturur()
    {
        var ayarlar = new TestAyarlari();
        var kopya = ayarlar.Kopyala();

        kopya.Motorlar[0].Ad = "Değişti";
        kopya.OtomatikTest.Adimlar[0].HedefYuzde = 99;
        kopya.Saglik.StallRpmEsigi = 999;

        Assert.Equal("Sol", ayarlar.Motorlar[0].Ad);
        Assert.Equal(0, ayarlar.OtomatikTest.Adimlar[0].HedefYuzde);
        Assert.Equal(100, ayarlar.Saglik.StallRpmEsigi);
    }

    [Fact]
    public void Dogrula_GecersizIpAdresi_HataDondurur()
    {
        var ayarlar = new TestAyarlari { IpAdresi = "gecersiz-ip" };

        var hatalar = ayarlar.Dogrula();

        Assert.Contains(hatalar, h => h.Contains("IP"));
    }

    [Fact]
    public void NullOgeIcerenListeler_KopyalaVeNormalizeEtIleTemizlenir()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.Motorlar = [null!, ayarlar.Motorlar[0]];
        ayarlar.OtomatikTest.Adimlar = [null!, new TestAdimi { HedefYuzde = 25, SureMs = 500 }];

        Assert.NotEmpty(ayarlar.Dogrula());

        var kopya = ayarlar.Kopyala();
        kopya.NormalizeEt();

        Assert.Equal(2, kopya.Motorlar.Count);
        Assert.All(kopya.Motorlar, m => Assert.NotNull(m));
        Assert.Single(kopya.OtomatikTest.Adimlar);
        Assert.Equal(25, kopya.OtomatikTest.Adimlar[0].HedefYuzde);
        Assert.Empty(kopya.Dogrula());
    }
}
