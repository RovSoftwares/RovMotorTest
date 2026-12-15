using System.Text.Json;
using System.Text.Json.Serialization;
using RovMotorTest.Core;

namespace RovMotorTest.Infrastructure;

public sealed class AyarlarYoneticisi
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() }
    };

    public AyarlarYoneticisi(string? dosyaYolu = null)
    {
        AyarDosyasi = dosyaYolu ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RovMotorTest",
            "ayarlar.json");
    }

    public string AyarDosyasi { get; }

    public string? SonUyari { get; private set; }

    public TestAyarlari Yukle()
    {
        SonUyari = null;
        try
        {
            if (!File.Exists(AyarDosyasi))
            {
                return Varsayilan();
            }

            var json = File.ReadAllText(AyarDosyasi);
            var ayarlar = JsonSerializer.Deserialize<TestAyarlari>(json, Secenekler);
            if (ayarlar is null)
            {
                SonUyari = "Ayar dosyası okunamadı; varsayılan ayarlar kullanılıyor.";
                return Varsayilan();
            }

            ayarlar.NormalizeEt();
            return ayarlar;
        }
        catch (Exception ex)
        {
            SonUyari = $"Ayar dosyası okunamadı ({ex.Message}); varsayılan ayarlar kullanılıyor.";
            Yedekle();
            return Varsayilan();
        }
    }

    public void Kaydet(TestAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);

        var kopya = ayarlar.Kopyala();
        kopya.NormalizeEt();

        var klasor = Path.GetDirectoryName(AyarDosyasi);
        if (!string.IsNullOrWhiteSpace(klasor))
        {
            Directory.CreateDirectory(klasor);
        }

        var json = JsonSerializer.Serialize(kopya, Secenekler);
        var gecici = AyarDosyasi + ".tmp";
        File.WriteAllText(gecici, json);
        File.Move(gecici, AyarDosyasi, overwrite: true);
    }

    private static TestAyarlari Varsayilan()
    {
        var ayarlar = new TestAyarlari();
        ayarlar.NormalizeEt();
        return ayarlar;
    }

    private void Yedekle()
    {
        try
        {
            if (!File.Exists(AyarDosyasi))
            {
                return;
            }

            var klasor = Path.GetDirectoryName(AyarDosyasi) ?? ".";
            var ad = Path.GetFileNameWithoutExtension(AyarDosyasi);
            var uzanti = Path.GetExtension(AyarDosyasi);
            var yedek = Path.Combine(
                klasor,
                $"{ad}.bozuk_{DateTime.Now:yyyyMMdd_HHmmss}{uzanti}");
            File.Copy(AyarDosyasi, yedek, overwrite: true);
        }
        catch
        {
        }
    }
}
