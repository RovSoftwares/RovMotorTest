using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public interface ILoglayici : IDisposable
{
    event EventHandler<LogKaydi>? KayitEklendi;

    string? DosyaYolu { get; }

    void Olay(LogSeviyesi seviye, string mesaj);

    void Komut(DateTimeOffset zaman, int motorNo, double hedefYuzde, double cikisYuzde, bool aktif);

    void Telemetri(MotorTelemetri telemetri);

    void DisaAktar(string hedefYol);
}
