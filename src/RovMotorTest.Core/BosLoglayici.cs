using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class BosLoglayici : ILoglayici
{
    public event EventHandler<LogKaydi>? KayitEklendi
    {
        add { }
        remove { }
    }

    public string? DosyaYolu => null;

    public void Olay(LogSeviyesi seviye, string mesaj)
    {
    }

    public void Komut(DateTimeOffset zaman, int motorNo, double hedefYuzde, double cikisYuzde, bool aktif)
    {
    }

    public void Telemetri(MotorTelemetri telemetri)
    {
    }

    public void DisaAktar(string hedefYol)
    {
    }

    public void Dispose()
    {
    }
}
