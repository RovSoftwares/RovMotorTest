using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public interface IAracBaglantisi : IDisposable
{
    string Ad { get; }

    BaglantiDurumu Durum { get; }

    event EventHandler<BaglantiDurumu>? DurumDegisti;

    event EventHandler<MotorTelemetri>? TelemetriGeldi;

    event EventHandler<string>? HataOlustu;

    void Baslat();

    void Durdur();

    void AyarlariGuncelle(TestAyarlari ayarlar);

    void KomutGonder(IReadOnlyList<MotorKomutu> komutlar);

    void AcilNotrle();

    void Tick(DateTimeOffset simdi);
}
