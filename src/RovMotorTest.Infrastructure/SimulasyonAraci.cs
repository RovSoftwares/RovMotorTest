using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Infrastructure;

public enum SimulasyonAriza
{
    Yok,
    Stall,
    AkimAsimi,
    TelemetriYok,
    DusukVoltaj,
    TersYon
}

public sealed class SimulasyonAraci : IAracBaglantisi
{
    private const int TelemetriAraligiMs = 100;

    private readonly object _kilit = new();
    private readonly Dictionary<int, SimulasyonAriza> _arizalar = new();
    private readonly Dictionary<int, double> _komutlar = new();
    private readonly Dictionary<int, double> _cikislar = new();
    private readonly Dictionary<int, double> _anlikRpm = new();
    private readonly Dictionary<int, double> _anlikAkim = new();
    private TestAyarlari _ayarlar;
    private BaglantiDurumu _durum = BaglantiDurumu.Kopuk;
    private DateTimeOffset _simdi = DateTimeOffset.MinValue;
    private DateTimeOffset? _sonKomutZamani;
    private DateTimeOffset? _sonTelemetriZamani;
    private bool _disarm = true;
    private bool _baslatildi;
    private bool _disposed;

    public SimulasyonAraci(TestAyarlari? ayarlar = null)
    {
        _ayarlar = (ayarlar ?? new TestAyarlari()).Kopyala();
        _ayarlar.NormalizeEt();
        DurumlariHazirla();
    }

    public string Ad => "Simülasyon (donanımsız)";

    public BaglantiDurumu Durum
    {
        get
        {
            lock (_kilit)
            {
                return _durum;
            }
        }
    }

    public bool DisarmEdildi
    {
        get
        {
            lock (_kilit)
            {
                return _disarm;
            }
        }
    }

    public DateTimeOffset? SonKomutZamani
    {
        get
        {
            lock (_kilit)
            {
                return _sonKomutZamani;
            }
        }
    }

    public event EventHandler<BaglantiDurumu>? DurumDegisti;

    public event EventHandler<MotorTelemetri>? TelemetriGeldi;

    public event EventHandler<string>? HataOlustu;

    public double CikisYuzdesi(int motorNo)
    {
        lock (_kilit)
        {
            return _cikislar.TryGetValue(motorNo, out var deger) ? deger : 0;
        }
    }

    public void ArizaAyarla(int motorNo, SimulasyonAriza ariza)
    {
        lock (_kilit)
        {
            if (motorNo == 0)
            {
                foreach (var ayar in _ayarlar.Motorlar)
                {
                    _arizalar[ayar.MotorNo] = ariza;
                }

                return;
            }

            if (!_arizalar.ContainsKey(motorNo))
            {
                HataOlustu?.Invoke(this, $"Simülasyon arızası için geçersiz motor numarası: {motorNo}");
                return;
            }

            _arizalar[motorNo] = ariza;
        }
    }

    public void TumArizalariTemizle()
    {
        lock (_kilit)
        {
            foreach (var anahtar in _arizalar.Keys.ToList())
            {
                _arizalar[anahtar] = SimulasyonAriza.Yok;
            }
        }
    }

    public void Baslat()
    {
        var yeniDurum = false;
        lock (_kilit)
        {
            if (_disposed || _baslatildi)
            {
                return;
            }

            _baslatildi = true;
            _durum = BaglantiDurumu.Bagli;
            _disarm = true;
            _sonKomutZamani = null;
            _sonTelemetriZamani = null;
            foreach (var anahtar in _komutlar.Keys.ToList())
            {
                _komutlar[anahtar] = 0;
                _cikislar[anahtar] = 0;
            }

            yeniDurum = true;
        }

        if (yeniDurum)
        {
            DurumDegisti?.Invoke(this, BaglantiDurumu.Bagli);
        }
    }

    public void Durdur()
    {
        var yeniDurum = false;
        lock (_kilit)
        {
            if (!_baslatildi)
            {
                return;
            }

            _baslatildi = false;
            _durum = BaglantiDurumu.Kopuk;
            _disarm = true;
            _sonKomutZamani = null;
            foreach (var anahtar in _komutlar.Keys.ToList())
            {
                _komutlar[anahtar] = 0;
                _cikislar[anahtar] = 0;
            }

            yeniDurum = true;
        }

        if (yeniDurum)
        {
            DurumDegisti?.Invoke(this, BaglantiDurumu.Kopuk);
        }
    }

    public void BaglantiyiKopar()
    {
        var yeniDurum = false;
        lock (_kilit)
        {
            if (!_baslatildi || _durum == BaglantiDurumu.Kopuk)
            {
                return;
            }

            _baslatildi = false;
            _durum = BaglantiDurumu.Kopuk;
            _disarm = true;
            _sonKomutZamani = null;
            foreach (var anahtar in _komutlar.Keys.ToList())
            {
                _komutlar[anahtar] = 0;
                _cikislar[anahtar] = 0;
            }

            yeniDurum = true;
        }

        if (yeniDurum)
        {
            DurumDegisti?.Invoke(this, BaglantiDurumu.Kopuk);
        }
    }

    public void YenidenBagla()
    {
        lock (_kilit)
        {
            if (_disposed)
            {
                return;
            }

            _baslatildi = true;
            _durum = BaglantiDurumu.Bagli;
        }

        DurumDegisti?.Invoke(this, BaglantiDurumu.Bagli);
    }

    public void AyarlariGuncelle(TestAyarlari ayarlar)
    {
        if (ayarlar is null)
        {
            return;
        }

        var kopya = ayarlar.Kopyala();
        kopya.NormalizeEt();
        lock (_kilit)
        {
            _ayarlar = kopya;
            DurumlariHazirla();
        }
    }

    public void KomutGonder(IReadOnlyList<MotorKomutu> komutlar)
    {
        lock (_kilit)
        {
            if (_durum != BaglantiDurumu.Bagli || komutlar is null)
            {
                return;
            }

            _sonKomutZamani = _simdi == DateTimeOffset.MinValue ? DateTimeOffset.UtcNow : _simdi;
            _disarm = false;

            foreach (var komut in komutlar)
            {
                if (!_komutlar.ContainsKey(komut.MotorNo))
                {
                    continue;
                }

                var yuzde = Math.Clamp(komut.Yuzde, -100, 100);
                _komutlar[komut.MotorNo] = yuzde;
                _cikislar[komut.MotorNo] = yuzde;
            }
        }
    }

    public void AcilNotrle()
    {
        lock (_kilit)
        {
            _disarm = true;
            _sonKomutZamani = null;
            foreach (var anahtar in _komutlar.Keys.ToList())
            {
                _komutlar[anahtar] = 0;
                _cikislar[anahtar] = 0;
            }
        }
    }

    public void Tick(DateTimeOffset simdi)
    {
        var telemetriler = new List<MotorTelemetri>();

        lock (_kilit)
        {
            if (_disposed)
            {
                return;
            }

            _simdi = simdi;

            if (_durum != BaglantiDurumu.Bagli)
            {
                return;
            }

            if (_sonKomutZamani is DateTimeOffset sonKomut &&
                (simdi - sonKomut).TotalMilliseconds >= _ayarlar.FailsafeKomutMs)
            {
                _disarm = true;
                _sonKomutZamani = null;
                foreach (var anahtar in _komutlar.Keys.ToList())
                {
                    _komutlar[anahtar] = 0;
                    _cikislar[anahtar] = 0;
                }
            }

            if (_sonTelemetriZamani.HasValue &&
                (simdi - _sonTelemetriZamani.Value).TotalMilliseconds < TelemetriAraligiMs)
            {
                return;
            }

            var dtSn = _sonTelemetriZamani.HasValue
                ? Math.Clamp((simdi - _sonTelemetriZamani.Value).TotalSeconds, 0.02, 0.5)
                : 0.1;
            _sonTelemetriZamani = simdi;

            var gecici = new List<(int MotorNo, double Pwm, double Rpm, double Akim)>();
            var toplamAkim = 0.0;

            foreach (var motor in _ayarlar.Motorlar.OrderBy(m => m.MotorNo))
            {
                var ariza = _arizalar.TryGetValue(motor.MotorNo, out var ayarliAriza)
                    ? ayarliAriza
                    : SimulasyonAriza.Yok;

                if (ariza == SimulasyonAriza.TelemetriYok)
                {
                    continue;
                }

                var komut = _komutlar.TryGetValue(motor.MotorNo, out var komutDeger) ? komutDeger : 0;
                var frak = Math.Abs(komut) / 100.0;
                var pwm = _ayarlar.PwmNotrUs + (komut / 100.0) * _ayarlar.PwmAralikUs;

                // Gerçekçi ROV fırçasız itici tepkisi: ölü bant, geri itiş verim farkı (~%85) ve hidrodinamik atalet
                var efektifFrak = frak < 0.04 ? 0.0 : frak;
                var yon = Math.Sign(komut);
                var maksRpm = yon < 0 ? 3200.0 : 3800.0;
                var hedefRpm = yon * efektifFrak * maksRpm;
                if (frak >= 0.1 && ariza == SimulasyonAriza.TersYon)
                {
                    hedefRpm = -hedefRpm;
                }

                var hedefAkim = 0.18 + Math.Pow(efektifFrak, 1.85) * 21.0;

                var ataletKatsayisi = Math.Clamp(dtSn / 0.15, 0.15, 1.0);
                var oncekiRpm = _anlikRpm.TryGetValue(motor.MotorNo, out var r0) ? r0 : 0;
                var oncekiAkim = _anlikAkim.TryGetValue(motor.MotorNo, out var a0) ? a0 : 0.18;
                var rpm = oncekiRpm + (hedefRpm - oncekiRpm) * ataletKatsayisi;
                var akim = oncekiAkim + (hedefAkim - oncekiAkim) * ataletKatsayisi;

                if (frak >= 0.1)
                {
                    switch (ariza)
                    {
                        case SimulasyonAriza.Stall:
                            rpm = 0;
                            akim = 15.0;
                            break;
                        case SimulasyonAriza.AkimAsimi:
                            akim = _ayarlar.MaksAkimA + 10.0;
                            break;
                    }
                }

                _anlikRpm[motor.MotorNo] = rpm;
                _anlikAkim[motor.MotorNo] = akim;
                toplamAkim += akim;
                gecici.Add((motor.MotorNo, pwm, rpm, akim));
            }

            // 4S LiPo akü modeli: toplam çekilen akıma göre gerçekçi voltaj çökmesi
            var temelVoltaj = Math.Clamp(16.4 - toplamAkim * 0.045, 0, _ayarlar.MaksVoltajV);
            foreach (var veri in gecici)
            {
                var ariza = _arizalar.TryGetValue(veri.MotorNo, out var ayarliAriza)
                    ? ayarliAriza
                    : SimulasyonAriza.Yok;
                var komut = _komutlar.TryGetValue(veri.MotorNo, out var komutDeger) ? komutDeger : 0;
                var voltaj = temelVoltaj;
                if (Math.Abs(komut) >= 10.0 && ariza == SimulasyonAriza.DusukVoltaj)
                {
                    voltaj = Math.Max(0, _ayarlar.MinVoltajV - 2.0);
                }

                telemetriler.Add(new MotorTelemetri(
                    veri.MotorNo,
                    Math.Round(veri.Pwm, 1),
                    Math.Round(veri.Rpm),
                    Math.Round(veri.Akim, 2),
                    Math.Round(voltaj, 2),
                    simdi));
            }
        }

        foreach (var telemetri in telemetriler)
        {
            TelemetriGeldi?.Invoke(this, telemetri);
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
            _baslatildi = false;
            _durum = BaglantiDurumu.Kopuk;
            _disarm = true;
            foreach (var anahtar in _komutlar.Keys.ToList())
            {
                _komutlar[anahtar] = 0;
                _cikislar[anahtar] = 0;
            }
        }
    }

    private void DurumlariHazirla()
    {
        foreach (var motor in _ayarlar.Motorlar)
        {
            _komutlar.TryAdd(motor.MotorNo, 0);
            _cikislar.TryAdd(motor.MotorNo, 0);
            _anlikRpm.TryAdd(motor.MotorNo, 0);
            _anlikAkim.TryAdd(motor.MotorNo, 0.18);
            _arizalar.TryAdd(motor.MotorNo, SimulasyonAriza.Yok);
        }
    }
}
