using System.Globalization;
using System.Text;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Infrastructure;

public sealed class CsvLoglayici : ILoglayici
{
    private const string Baslik =
        "Zaman;Tur;MotorNo;HedefYuzde;CikisYuzde;PwmUs;Rpm;AkimA;VoltajV;Mesaj";

    private readonly object _kilit = new();
    private readonly StreamWriter? _yazici;
    private bool _disposed;

    public CsvLoglayici(string? klasor = null)
    {
        try
        {
            var kok = klasor ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "RovMotorTest",
                "Logs");
            Directory.CreateDirectory(kok);

            DosyaYolu = Path.Combine(kok, $"rov_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            var akis = new FileStream(DosyaYolu, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
            _yazici = new StreamWriter(akis, new UTF8Encoding(true)) { AutoFlush = true };
            _yazici.WriteLine(Baslik);
        }
        catch
        {
            _yazici = null;
            DosyaYolu = null;
        }
    }

    public event EventHandler<LogKaydi>? KayitEklendi;

    public string? DosyaYolu { get; }

    public void Olay(LogSeviyesi seviye, string mesaj)
    {
        var zaman = DateTimeOffset.Now;
        SatirYaz(zaman, seviye.ToString(), null, null, null, null, null, null, null, mesaj);
        KayitEklendi?.Invoke(this, new LogKaydi(zaman, seviye, mesaj));
    }

    public void Komut(DateTimeOffset zaman, int motorNo, double hedefYuzde, double cikisYuzde, bool aktif)
    {
        var mesaj = string.Create(
            CultureInfo.InvariantCulture,
            $"Motor {motorNo}: hedef %{hedefYuzde:0.#}, çıkış %{cikisYuzde:0.#}, {(aktif ? "aktif" : "pasif")}");
        SatirYaz(
            zaman,
            LogSeviyesi.Komut.ToString(),
            motorNo.ToString(CultureInfo.InvariantCulture),
            hedefYuzde.ToString("0.###", CultureInfo.InvariantCulture),
            cikisYuzde.ToString("0.###", CultureInfo.InvariantCulture),
            null,
            null,
            null,
            null,
            mesaj);
        KayitEklendi?.Invoke(this, new LogKaydi(zaman, LogSeviyesi.Komut, mesaj));
    }

    public void Telemetri(MotorTelemetri telemetri)
    {
        var mesaj = string.Create(
            CultureInfo.InvariantCulture,
            $"Motor {telemetri.MotorNo} telemetrisi");
        SatirYaz(
            telemetri.Zaman,
            LogSeviyesi.Telemetri.ToString(),
            telemetri.MotorNo.ToString(CultureInfo.InvariantCulture),
            null,
            null,
            Sayi(telemetri.PwmUs, "0.#"),
            Sayi(telemetri.Rpm, "0.#"),
            Sayi(telemetri.AkimA, "0.###"),
            Sayi(telemetri.VoltajV, "0.###"),
            mesaj);
        KayitEklendi?.Invoke(this, new LogKaydi(telemetri.Zaman, LogSeviyesi.Telemetri, mesaj));
    }

    public void DisaAktar(string hedefYol)
    {
        if (string.IsNullOrWhiteSpace(hedefYol))
        {
            throw new ArgumentException("Hedef dosya yolu boş olamaz.", nameof(hedefYol));
        }

        lock (_kilit)
        {
            if (_yazici is null || DosyaYolu is null)
            {
                throw new InvalidOperationException("Log dosyası açılamadığı için dışa aktarılamıyor.");
            }

            _yazici.Flush();

            var hedef = Path.GetFullPath(hedefYol);
            var kaynak = Path.GetFullPath(DosyaYolu);
            if (string.Equals(hedef, kaynak, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var klasor = Path.GetDirectoryName(hedef);
            if (!string.IsNullOrWhiteSpace(klasor))
            {
                Directory.CreateDirectory(klasor);
            }

            using var kaynakAkis = new FileStream(
                kaynak,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var hedefAkis = new FileStream(hedef, FileMode.Create, FileAccess.Write, FileShare.None);
            kaynakAkis.CopyTo(hedefAkis);
        }
    }

    public void Dispose()
    {
        lock (_kilit)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _yazici?.Dispose();
            }
            catch
            {
            }
        }
    }

    private static string Sayi(double? deger, string bicim)
    {
        return deger?.ToString(bicim, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static string Kacis(string? metin)
    {
        if (string.IsNullOrEmpty(metin))
        {
            return string.Empty;
        }

        return metin
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace(";", ",");
    }

    private void SatirYaz(
        DateTimeOffset zaman,
        string tur,
        string? motorNo,
        string? hedefYuzde,
        string? cikisYuzde,
        string? pwmUs,
        string? rpm,
        string? akim,
        string? voltaj,
        string? mesaj)
    {
        if (_yazici is null)
        {
            return;
        }

        var satir = string.Join(
            ';',
            zaman.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            Kacis(tur),
            motorNo ?? string.Empty,
            hedefYuzde ?? string.Empty,
            cikisYuzde ?? string.Empty,
            pwmUs ?? string.Empty,
            rpm ?? string.Empty,
            akim ?? string.Empty,
            voltaj ?? string.Empty,
            Kacis(mesaj));

        lock (_kilit)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _yazici.WriteLine(satir);
            }
            catch
            {
            }
        }
    }
}
