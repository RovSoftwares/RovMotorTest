using System.Text;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.Tests;

public sealed class DepolamaTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(
        Path.GetTempPath(),
        "RovMotorTestTests",
        Guid.NewGuid().ToString("N"));

    public DepolamaTestleri()
    {
        Directory.CreateDirectory(_klasor);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_klasor, recursive: true);
        }
        catch
        {
        }
    }

    [Fact]
    public void Ayarlar_KaydetVeYukle_AyniDegerleriDondurur()
    {
        var dosya = Path.Combine(_klasor, "ayarlar.json");
        var yonetici = new AyarlarYoneticisi(dosya);
        var ayarlar = new TestAyarlari
        {
            BaglantiTuru = BaglantiTuru.Seri,
            ComPort = "COM7",
            BaudRate = 115_200,
            RampaHiziYuzdeSaniye = 42.5,
            KomutGonderimHz = 20,
            KomutYontemi = KomutYontemi.RcKanallari
        };
        ayarlar.Motorlar[0].Ad = "Ön Sol";
        ayarlar.OtomatikTest.Adimlar =
        [
            new TestAdimi { HedefYuzde = 30, SureMs = 500 },
            new TestAdimi { HedefYuzde = 0, SureMs = 800 }
        ];

        yonetici.Kaydet(ayarlar);
        var yuklenen = yonetici.Yukle();

        Assert.Null(yonetici.SonUyari);
        Assert.True(File.Exists(dosya));
        Assert.Equal(BaglantiTuru.Seri, yuklenen.BaglantiTuru);
        Assert.Equal("COM7", yuklenen.ComPort);
        Assert.Equal(115_200, yuklenen.BaudRate);
        Assert.Equal(42.5, yuklenen.RampaHiziYuzdeSaniye);
        Assert.Equal(20, yuklenen.KomutGonderimHz);
        Assert.Equal(KomutYontemi.RcKanallari, yuklenen.KomutYontemi);
        Assert.Equal("Ön Sol", yuklenen.Motorlar[0].Ad);
        Assert.Equal(2, yuklenen.OtomatikTest.Adimlar.Count);
        Assert.Equal(30, yuklenen.OtomatikTest.Adimlar[0].HedefYuzde);
    }

    [Fact]
    public void Ayarlar_BozukDosyada_VarsayilanaDonerVeYedekler()
    {
        var dosya = Path.Combine(_klasor, "ayarlar.json");
        File.WriteAllText(dosya, "{ bu gecerli json degil ");
        var yonetici = new AyarlarYoneticisi(dosya);

        var yuklenen = yonetici.Yukle();

        Assert.NotNull(yonetici.SonUyari);
        Assert.Equal(2, yuklenen.Motorlar.Count);
        Assert.Single(Directory.GetFiles(_klasor, "ayarlar.bozuk_*.json"));
    }

    [Fact]
    public void Ayarlar_DosyaYoksa_VarsayilanDoner()
    {
        var yonetici = new AyarlarYoneticisi(Path.Combine(_klasor, "yok.json"));

        var yuklenen = yonetici.Yukle();

        Assert.Null(yonetici.SonUyari);
        Assert.Empty(yuklenen.Dogrula());
    }

    [Fact]
    public void CsvLog_SatirYazarVeDisaAktarir()
    {
        var log = new CsvLoglayici(_klasor);
        var kayitlar = new List<LogKaydi>();
        log.KayitEklendi += (_, kayit) => kayitlar.Add(kayit);

        Assert.NotNull(log.DosyaYolu);
        log.Olay(LogSeviyesi.Bilgi, "Başlatıldı");
        log.Komut(DateTimeOffset.Now, 1, 50, 25, true);
        log.Telemetri(new MotorTelemetri(1, 1700, 2000, 10, 16, DateTimeOffset.Now));

        var ham = Oku(log.DosyaYolu!);
        Assert.Equal(0xEF, ham[0]);
        Assert.Equal(0xBB, ham[1]);
        Assert.Equal(0xBF, ham[2]);

        var metin = Encoding.UTF8.GetString(ham);
        Assert.Contains("Zaman;Tur;MotorNo;HedefYuzde;CikisYuzde;PwmUs;Rpm;AkimA;VoltajV;Mesaj", metin);
        Assert.Contains("Motor 1", metin);
        Assert.Contains(";Komut;", metin);
        Assert.Contains(";Telemetri;", metin);
        Assert.Equal(3, kayitlar.Count);

        var hedef = Path.Combine(_klasor, "kopya.csv");
        log.DisaAktar(hedef);

        Assert.True(File.Exists(hedef));
        Assert.Equal(ham.Length, new FileInfo(hedef).Length);

        log.Dispose();
        log.Dispose();
    }

    private static byte[] Oku(string dosya)
    {
        using var akis = new FileStream(
            dosya,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        using var bellek = new MemoryStream();
        akis.CopyTo(bellek);
        return bellek.ToArray();
    }
}
