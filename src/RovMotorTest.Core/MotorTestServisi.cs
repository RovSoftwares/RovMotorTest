using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class MotorTestServisi : IDisposable
{
    private readonly object _kilit = new();
    private readonly IAracBaglantisi _arac;
    private readonly ILoglayici _log;
    private readonly Func<DateTimeOffset> _saat;
    private readonly Dictionary<int, MotorIcDurum> _motorlar = new();
    private readonly Dictionary<int, MotorTelemetri> _sonTelemetri = new();
    private readonly Dictionary<int, DateTimeOffset> _sonTelemetriZamani = new();
    private readonly Queue<MotorTelemetri> _telemetriKuyrugu = new();
    private readonly Dictionary<int, DateTimeOffset?> _akimLimitBaslangic = new();
    private readonly Dictionary<int, DateTimeOffset?> _voltajLimitBaslangic = new();
    private readonly Dictionary<int, DateTimeOffset> _aktifBaslangic = new();

    private TestAyarlari _ayarlar;
    private DateTimeOffset? _sonTick;
    private DateTimeOffset _sonKomutGonderim = DateTimeOffset.MinValue;
    private bool _sonGonderimAktif;
    private bool _notrGonderildi = true;
    private BaglantiDurumu _sonDurum;
    private BaglantiDurumu _sonBildirilenDurum;
    private bool _baglantiKoptuBildirimi;
    private string? _acilDurumNedeni;
    private OtomatikTestProfili? _profil;
    private List<int> _otomatikMotorlar = [];
    private TestKapsami _kapsam = TestKapsami.IkiMotor;
    private bool _otomatikAktif;
    private SaglikDegerlendirici? _saglik;
    private DateTimeOffset? _kilitBitis;
    private SaglikRaporu? _sonRapor;
    private bool _disposed;

    public MotorTestServisi(
        IAracBaglantisi arac,
        ILoglayici loglayici,
        TestAyarlari? ayarlar = null,
        Func<DateTimeOffset>? saat = null)
    {
        _arac = arac ?? throw new ArgumentNullException(nameof(arac));
        _log = loglayici ?? new BosLoglayici();
        _ayarlar = (ayarlar ?? new TestAyarlari()).Kopyala();
        _ayarlar.NormalizeEt();
        _saat = saat ?? (() => DateTimeOffset.UtcNow);
        _sonDurum = _arac.Durum;
        _sonBildirilenDurum = _arac.Durum;
        MotorDurumlariniOlustur();

        _arac.DurumDegisti += AracDurumDegisti;
        _arac.TelemetriGeldi += AracTelemetriGeldi;
        _arac.HataOlustu += AracHataOlustu;
    }

    public event EventHandler<string>? Uyari;

    public event EventHandler<SaglikRaporu>? RaporHazir;

    public string AracAdi => _arac.Ad;

    public BaglantiDurumu BaglantiDurumu => _arac.Durum;

    public TestAyarlari Ayarlar
    {
        get
        {
            lock (_kilit)
            {
                return _ayarlar.Kopyala();
            }
        }
    }

    public bool MotorlarAktif
    {
        get
        {
            lock (_kilit)
            {
                return MotorlarAktifInternal();
            }
        }
    }

    public bool OtomatikTestCalisiyor
    {
        get
        {
            lock (_kilit)
            {
                return _otomatikAktif;
            }
        }
    }

    public bool Kilitli
    {
        get
        {
            var simdi = _saat();
            lock (_kilit)
            {
                return KilitliInternal(simdi);
            }
        }
    }

    public int KilitKalanSaniye
    {
        get
        {
            var simdi = _saat();
            lock (_kilit)
            {
                return KilitKalanSaniyeInternal(simdi);
            }
        }
    }

    public double OtomatikTestIlerleme
    {
        get
        {
            lock (_kilit)
            {
                return _profil?.Ilerleme ?? 0;
            }
        }
    }

    public string OtomatikTestAdimEtiketi
    {
        get
        {
            lock (_kilit)
            {
                return _profil?.AdimEtiketi ?? string.Empty;
            }
        }
    }

    public TestKapsami OtomatikTestKapsami
    {
        get
        {
            lock (_kilit)
            {
                return _kapsam;
            }
        }
    }

    public SaglikRaporu? SonRapor
    {
        get
        {
            lock (_kilit)
            {
                return _sonRapor;
            }
        }
    }

    public IReadOnlyList<MotorDurum> MotorDurumlari
    {
        get
        {
            lock (_kilit)
            {
                return _motorlar.Values
                    .OrderBy(m => m.MotorNo)
                    .Select(m => new MotorDurum(m.MotorNo, m.Hedef, m.Cikis, m.Aktif))
                    .ToList();
            }
        }
    }

    public MotorTelemetri? SonTelemetri(int motorNo)
    {
        lock (_kilit)
        {
            return _sonTelemetri.TryGetValue(motorNo, out var telemetri) ? telemetri : null;
        }
    }

    public void Baslat()
    {
        if (_disposed)
        {
            return;
        }

        _log.Olay(LogSeviyesi.Bilgi, $"Bağlantı başlatılıyor: {_arac.Ad}");
        try
        {
            _arac.Baslat();
        }
        catch (Exception ex)
        {
            _log.Olay(LogSeviyesi.Hata, $"Bağlantı başlatılamadı: {ex.Message}");
            Uyari?.Invoke(this, $"Bağlantı başlatılamadı: {ex.Message}");
        }
    }

    public void BaglantiyiKes()
    {
        if (_disposed)
        {
            return;
        }

        if (MotorlarAktif || OtomatikTestCalisiyor)
        {
            AcilDurdur("Bağlantı kesildi");
        }

        try
        {
            _arac.Durdur();
            _log.Olay(LogSeviyesi.Bilgi, "Bağlantı kapatıldı.");
        }
        catch (Exception ex)
        {
            _log.Olay(LogSeviyesi.Hata, $"Bağlantı kapatılamadı: {ex.Message}");
        }
    }

    public bool MotorHedefAyarla(int motorNo, double yuzde)
    {
        if (_disposed)
        {
            return false;
        }

        var simdi = _saat();
        lock (_kilit)
        {
            if (!_motorlar.TryGetValue(motorNo, out var motor))
            {
                return false;
            }

            if (KilitliInternal(simdi))
            {
                _log.Olay(LogSeviyesi.Uyari, "Güvenlik beklemesi sürüyor; motor komutu reddedildi.");
                return false;
            }

            if (_otomatikAktif)
            {
                _log.Olay(LogSeviyesi.Uyari, "Otomatik test sırasında manuel motor komutu reddedildi.");
                return false;
            }

            if (_arac.Durum != BaglantiDurumu.Bagli)
            {
                _log.Olay(LogSeviyesi.Uyari, "Bağlantı yokken motor komutu reddedildi.");
                return false;
            }

            motor.ManuelHedef = Math.Clamp(yuzde, -100, 100);
            if (Math.Abs(motor.ManuelHedef) > 0.0001 || Math.Abs(motor.Cikis) > 0.0001)
            {
                motor.Aktif = true;
                _aktifBaslangic.TryAdd(motorNo, simdi);
                _notrGonderildi = false;
            }

            return true;
        }
    }

    public void MotorlariNotrle()
    {
        if (_disposed)
        {
            return;
        }

        lock (_kilit)
        {
            if (_otomatikAktif)
            {
                _log.Olay(LogSeviyesi.Uyari, "Otomatik test sırasında manuel nötrleme reddedildi.");
                return;
            }

            foreach (var motor in _motorlar.Values)
            {
                motor.ManuelHedef = 0;
                motor.Aktif = motor.Aktif || Math.Abs(motor.Cikis) > 0.0001;
            }

            _log.Olay(LogSeviyesi.Bilgi, "Motorlar nötre alınıyor (rampalı).");
        }
    }

    public bool OtomatikTestiBaslat(TestKapsami kapsam)
    {
        if (_disposed)
        {
            return false;
        }

        var simdi = _saat();
        lock (_kilit)
        {
            if (_otomatikAktif)
            {
                _log.Olay(LogSeviyesi.Uyari, "Otomatik test zaten çalışıyor.");
                return false;
            }

            if (KilitliInternal(simdi))
            {
                _log.Olay(LogSeviyesi.Uyari, "Güvenlik beklemesi sürüyor; test başlatılamaz.");
                return false;
            }

            if (_arac.Durum != BaglantiDurumu.Bagli)
            {
                _log.Olay(LogSeviyesi.Uyari, "Bağlantı yok; otomatik test başlatılamaz.");
                return false;
            }

            if (_motorlar.Values.Any(m =>
                    m.Aktif ||
                    Math.Abs(m.Cikis) > 0.01 ||
                    Math.Abs(m.ManuelHedef) > 0.01))
            {
                _log.Olay(LogSeviyesi.Uyari, "Motorlar nötr değil; test başlatılamaz.");
                return false;
            }

            OtomatikTestProfili profil;
            try
            {
                profil = new OtomatikTestProfili(_ayarlar.OtomatikTest.Adimlar);
            }
            catch (Exception ex)
            {
                _log.Olay(LogSeviyesi.Hata, $"Test profili geçersiz: {ex.Message}");
                return false;
            }

            _profil = profil;
            _kapsam = kapsam;
            _otomatikMotorlar = kapsam switch
            {
                TestKapsami.Motor1 => [1],
                TestKapsami.Motor2 => [2],
                _ => [1, 2]
            };
            _otomatikAktif = true;
            _acilDurumNedeni = null;
            _saglik = new SaglikDegerlendirici(_ayarlar);
            _saglik.Sifirla(_otomatikMotorlar);
            _sonTick = simdi;
            _sonKomutGonderim = DateTimeOffset.MinValue;
            _sonGonderimAktif = false;
            _notrGonderildi = true;
            _kilitBitis = null;

            foreach (var motor in _motorlar.Values)
            {
                motor.ManuelHedef = 0;
                motor.Hedef = 0;
            }

            _log.Olay(LogSeviyesi.Bilgi, $"Otomatik test başlatıldı ({KapsamAdi(kapsam)}).");
            return true;
        }
    }

    public void AcilDurdur(string neden)
    {
        if (_disposed)
        {
            return;
        }

        AcilDurdurUygula(string.IsNullOrWhiteSpace(neden) ? "Kullanıcı acil durdurma" : neden);
    }

    public bool AyarlariGuncelle(TestAyarlari yeniAyarlar)
    {
        if (_disposed || yeniAyarlar is null)
        {
            return false;
        }

        var kopya = yeniAyarlar.Kopyala();
        kopya.NormalizeEt();

        lock (_kilit)
        {
            if (_otomatikAktif || MotorlarAktifInternal())
            {
                _log.Olay(LogSeviyesi.Uyari, "Test sırasında ayarlar değiştirilemez.");
                return false;
            }

            _ayarlar = kopya;
            foreach (var motor in _motorlar.Values)
            {
                var ayar = _ayarlar.Motorlar.FirstOrDefault(m => m.MotorNo == motor.MotorNo);
                if (ayar is not null)
                {
                    motor.Ad = ayar.Ad;
                }
            }

            _log.Olay(LogSeviyesi.Bilgi, "Ayarlar güncellendi.");
        }

        try
        {
            _arac.AyarlariGuncelle(kopya.Kopyala());
        }
        catch (Exception ex)
        {
            _log.Olay(LogSeviyesi.Hata, $"Bağlantı ayarları uygulanamadı: {ex.Message}");
            return false;
        }

        return true;
    }

    public void Tick()
    {
        if (_disposed)
        {
            return;
        }

        var simdi = _saat();
        string? uyari = null;
        SaglikRaporu? yayinlanacakRapor = null;
        List<MotorKomutu>? gonderilecek = null;
        var acilNotr = false;

        try
        {
            try
            {
                _arac.Tick(simdi);
            }
            catch (Exception ex)
            {
                lock (_kilit)
                {
                    _acilDurumNedeni ??= $"Araç tick hatası: {ex.Message}";
                }

                _log.Olay(LogSeviyesi.Hata, $"Araç tick hatası: {ex.Message}");
            }

            lock (_kilit)
            {
                TelemetriKuyrugunuLogla();

                var hamDt = _sonTick.HasValue
                    ? Math.Max(0, (simdi - _sonTick.Value).TotalMilliseconds)
                    : 0;
                var dtMs = (int)Math.Clamp(hamDt, 0, 250);
                _sonTick = simdi;

                var durum = _arac.Durum;
                if (durum != _sonDurum)
                {
                    _log.Olay(LogSeviyesi.Bilgi, $"Bağlantı durumu: {DurumAdi(durum)}");
                    _sonDurum = durum;
                }

                var acil = false;

                if (_baglantiKoptuBildirimi)
                {
                    _baglantiKoptuBildirimi = false;
                    if (MotorlarAktifInternal() || _otomatikAktif)
                    {
                        acil = AcilDurdurIc("Bağlantı koptu", simdi, ref uyari, ref yayinlanacakRapor, ref acilNotr);
                    }
                    else
                    {
                        uyari ??= "Bağlantı koptu";
                    }
                }

                if (!acil && _acilDurumNedeni is not null)
                {
                    var neden = _acilDurumNedeni;
                    _acilDurumNedeni = null;
                    if (MotorlarAktifInternal() || _otomatikAktif)
                    {
                        acil = AcilDurdurIc(neden, simdi, ref uyari, ref yayinlanacakRapor, ref acilNotr);
                    }
                    else
                    {
                        uyari ??= neden;
                    }
                }

                if (!acil &&
                    (MotorlarAktifInternal() || _otomatikAktif) &&
                    _sonDurum != BaglantiDurumu.Bagli)
                {
                    acil = AcilDurdurIc("Bağlantı koptu", simdi, ref uyari, ref yayinlanacakRapor, ref acilNotr);
                }

                if (!acil && MotorlarAktifInternal() && hamDt > _ayarlar.KontrolDongusuZamanAsimiMs)
                {
                    acil = AcilDurdurIc(
                        "Kontrol döngüsü kesildi; motorlar nötre alındı",
                        simdi,
                        ref uyari,
                        ref yayinlanacakRapor,
                        ref acilNotr);
                }

                if (!acil && _otomatikAktif && _profil is not null)
                {
                    _profil.Ilerle(dtMs);
                }

                if (!acil)
                {
                    HedefleriUygula();
                    acil = TelemetriVeLimitKontrolu(simdi, ref uyari, ref yayinlanacakRapor, ref acilNotr);
                }

                if (!acil)
                {
                    Rampala(dtMs);
                    SaglikOrnekle(simdi, dtMs);
                    GonderimHazirla(simdi, ref gonderilecek);

                    var tamamlananRapor = OtomatikTestTamamlandiMi(simdi);
                    if (tamamlananRapor is not null)
                    {
                        yayinlanacakRapor = tamamlananRapor;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _log.Olay(LogSeviyesi.Hata, $"Servis tick hatası: {ex.Message}");
            try
            {
                _arac.AcilNotrle();
            }
            catch
            {
            }

            return;
        }

        if (acilNotr)
        {
            GuvenliAcilNotrle();
        }

        if (gonderilecek is not null)
        {
            GuvenliKomutGonder(gonderilecek);
        }

        if (uyari is not null)
        {
            _log.Olay(LogSeviyesi.Uyari, uyari);
            Uyari?.Invoke(this, uyari);
        }

        if (yayinlanacakRapor is not null)
        {
            RaporHazir?.Invoke(this, yayinlanacakRapor);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _arac.DurumDegisti -= AracDurumDegisti;
        _arac.TelemetriGeldi -= AracTelemetriGeldi;
        _arac.HataOlustu -= AracHataOlustu;

        try
        {
            _arac.AcilNotrle();
        }
        catch
        {
        }

        try
        {
            _arac.Durdur();
        }
        catch
        {
        }

        try
        {
            _arac.Dispose();
        }
        catch
        {
        }

        _log.Olay(LogSeviyesi.Bilgi, "Motor test servisi kapatıldı.");
    }

    private void AracDurumDegisti(object? sender, BaglantiDurumu durum)
    {
        lock (_kilit)
        {
            if (_sonBildirilenDurum == BaglantiDurumu.Bagli && durum != BaglantiDurumu.Bagli)
            {
                _baglantiKoptuBildirimi = true;
            }

            _sonBildirilenDurum = durum;
        }
    }

    private void AracTelemetriGeldi(object? sender, MotorTelemetri telemetri)
    {
        lock (_kilit)
        {
            _sonTelemetri[telemetri.MotorNo] = telemetri;
            _sonTelemetriZamani[telemetri.MotorNo] = telemetri.Zaman;
            _telemetriKuyrugu.Enqueue(telemetri);
            while (_telemetriKuyrugu.Count > 5000)
            {
                _telemetriKuyrugu.Dequeue();
            }
        }
    }

    private void AracHataOlustu(object? sender, string mesaj)
    {
        lock (_kilit)
        {
            _acilDurumNedeni ??= $"Bağlantı hatası: {mesaj}";
        }

        _log.Olay(LogSeviyesi.Hata, mesaj);
    }

    private void TelemetriKuyrugunuLogla()
    {
        while (_telemetriKuyrugu.Count > 0)
        {
            _log.Telemetri(_telemetriKuyrugu.Dequeue());
        }
    }

    private void HedefleriUygula()
    {
        if (_otomatikAktif && _profil is not null)
        {
            var hedef = _profil.Tamamlandi ? 0 : _profil.HedefYuzde;
            foreach (var motor in _motorlar.Values)
            {
                motor.Hedef = _otomatikMotorlar.Contains(motor.MotorNo) ? hedef : 0;
            }

            return;
        }

        foreach (var motor in _motorlar.Values)
        {
            motor.Hedef = motor.ManuelHedef;
        }
    }

    private bool TelemetriVeLimitKontrolu(
        DateTimeOffset simdi,
        ref string? uyari,
        ref SaglikRaporu? rapor,
        ref bool acilNotr)
    {
        foreach (var motor in _motorlar.Values.OrderBy(m => m.MotorNo))
        {
            if (!motor.Aktif)
            {
                _aktifBaslangic.Remove(motor.MotorNo);
                _akimLimitBaslangic[motor.MotorNo] = null;
                _voltajLimitBaslangic[motor.MotorNo] = null;
                continue;
            }

            if (!_aktifBaslangic.ContainsKey(motor.MotorNo))
            {
                _aktifBaslangic[motor.MotorNo] = simdi;
            }

            var referans = _aktifBaslangic[motor.MotorNo];
            if (_sonTelemetriZamani.TryGetValue(motor.MotorNo, out var telemetriZamani) &&
                telemetriZamani > referans)
            {
                referans = telemetriZamani;
            }

            if ((simdi - referans).TotalMilliseconds > _ayarlar.AktifTelemetriZamanAsimiMs)
            {
                return AcilDurdurIc("Telemetri yanıtı yok", simdi, ref uyari, ref rapor, ref acilNotr);
            }

            if (!_sonTelemetri.TryGetValue(motor.MotorNo, out var telemetri) ||
                !_sonTelemetriZamani.TryGetValue(motor.MotorNo, out var zaman) ||
                (simdi - zaman).TotalMilliseconds > _ayarlar.AktifTelemetriZamanAsimiMs)
            {
                continue;
            }

            if (telemetri.AkimA is double akim && akim > _ayarlar.MaksAkimA)
            {
                if (LimitAsildi(_akimLimitBaslangic, motor.MotorNo, simdi))
                {
                    return AcilDurdurIc(
                        $"Akım limiti aşıldı: {akim:0.00} A > {_ayarlar.MaksAkimA:0.00} A",
                        simdi,
                        ref uyari,
                        ref rapor,
                        ref acilNotr);
                }
            }
            else
            {
                _akimLimitBaslangic[motor.MotorNo] = null;
            }

            if (telemetri.VoltajV is double voltaj &&
                (voltaj < _ayarlar.MinVoltajV || voltaj > _ayarlar.MaksVoltajV))
            {
                if (LimitAsildi(_voltajLimitBaslangic, motor.MotorNo, simdi))
                {
                    return AcilDurdurIc(
                        $"Voltaj limiti aşıldı: {voltaj:0.00} V (izin {_ayarlar.MinVoltajV:0.00}-{_ayarlar.MaksVoltajV:0.00} V)",
                        simdi,
                        ref uyari,
                        ref rapor,
                        ref acilNotr);
                }
            }
            else
            {
                _voltajLimitBaslangic[motor.MotorNo] = null;
            }
        }

        return false;
    }

    private bool LimitAsildi(Dictionary<int, DateTimeOffset?> baslangiclar, int motorNo, DateTimeOffset simdi)
    {
        if (!baslangiclar.TryGetValue(motorNo, out var baslangic) || baslangic is null)
        {
            baslangiclar[motorNo] = simdi;
            return _ayarlar.LimitAsimSuresiMs <= 0;
        }

        return (simdi - baslangic.Value).TotalMilliseconds >= _ayarlar.LimitAsimSuresiMs;
    }

    private void Rampala(int dtMs)
    {
        var azamiAdim = _ayarlar.RampaHiziYuzdeSaniye * dtMs / 1000.0;
        foreach (var motor in _motorlar.Values)
        {
            var fark = motor.Hedef - motor.Cikis;
            if (Math.Abs(fark) <= azamiAdim)
            {
                motor.Cikis = motor.Hedef;
            }
            else
            {
                motor.Cikis += Math.Sign(fark) * azamiAdim;
            }

            motor.Cikis = Math.Clamp(motor.Cikis, -100, 100);
            var hareketVar = Math.Abs(motor.Hedef) > 0.0001 || Math.Abs(motor.Cikis) > 0.0001;
            motor.Aktif = hareketVar;
            if (!hareketVar)
            {
                _aktifBaslangic.Remove(motor.MotorNo);
                _akimLimitBaslangic[motor.MotorNo] = null;
                _voltajLimitBaslangic[motor.MotorNo] = null;
            }
        }
    }

    private void SaglikOrnekle(DateTimeOffset simdi, int dtMs)
    {
        if (!_otomatikAktif || _saglik is null)
        {
            return;
        }

        foreach (var motorNo in _otomatikMotorlar)
        {
            if (!_motorlar.TryGetValue(motorNo, out var motor))
            {
                continue;
            }

            MotorTelemetri? telemetri = null;
            if (_sonTelemetri.TryGetValue(motorNo, out var sonTelemetri) &&
                _sonTelemetriZamani.TryGetValue(motorNo, out var zaman) &&
                (simdi - zaman).TotalMilliseconds <= _ayarlar.AktifTelemetriZamanAsimiMs)
            {
                telemetri = sonTelemetri;
            }

            _saglik.OrnekEkle(motorNo, motor.Cikis, telemetri, dtMs);
        }
    }

    private void GonderimHazirla(DateTimeOffset simdi, ref List<MotorKomutu>? gonderilecek)
    {
        var aktif = _motorlar.Values.Any(m =>
            Math.Abs(m.Hedef) > 0.0001 || Math.Abs(m.Cikis) > 0.0001);
        var aralikMs = 1000.0 / Math.Max(1, _ayarlar.KomutGonderimHz);

        if (aktif)
        {
            if ((simdi - _sonKomutGonderim).TotalMilliseconds >= aralikMs)
            {
                gonderilecek = _motorlar.Values
                    .OrderBy(m => m.MotorNo)
                    .Select(m => new MotorKomutu(m.MotorNo, Math.Round(m.Cikis, 3)))
                    .ToList();

                foreach (var komut in gonderilecek)
                {
                    var motor = _motorlar[komut.MotorNo];
                    _log.Komut(simdi, komut.MotorNo, motor.Hedef, komut.Yuzde, true);
                }

                _sonKomutGonderim = simdi;
                _sonGonderimAktif = true;
                _notrGonderildi = false;
            }

            return;
        }

        if (_sonGonderimAktif && !_notrGonderildi)
        {
            gonderilecek = _motorlar.Values
                .OrderBy(m => m.MotorNo)
                .Select(m => new MotorKomutu(m.MotorNo, 0))
                .ToList();

            foreach (var komut in gonderilecek)
            {
                _log.Komut(simdi, komut.MotorNo, 0, 0, false);
            }

            _sonKomutGonderim = simdi;
            _sonGonderimAktif = false;
            _notrGonderildi = true;
        }
    }

    private SaglikRaporu? OtomatikTestTamamlandiMi(DateTimeOffset simdi)
    {
        if (!_otomatikAktif || _profil is null || !_profil.Tamamlandi)
        {
            return null;
        }

        if (_motorlar.Values.Any(m => Math.Abs(m.Cikis) > 0.001))
        {
            return null;
        }

        _otomatikAktif = false;
        var rapor = RaporOlustur(true, null, simdi);
        _sonRapor = rapor;
        _saglik = null;
        _log.Olay(LogSeviyesi.Bilgi, $"Otomatik test tamamlandı. {rapor.Ozet}");
        return rapor;
    }

    private SaglikRaporu RaporOlustur(bool tamamlandi, string? iptalNedeni, DateTimeOffset simdi)
    {
        var sonuclar = new List<MotorSaglikSonucu>();
        if (_saglik is not null)
        {
            foreach (var motorNo in _otomatikMotorlar)
            {
                _motorlar.TryGetValue(motorNo, out var motor);
                sonuclar.Add(_saglik.Degerlendir(
                    motorNo,
                    motor?.Ad ?? $"Motor {motorNo}",
                    tamamlandi,
                    iptalNedeni));
            }
        }

        var gecti = tamamlandi && sonuclar.Count > 0 && sonuclar.All(s => s.Gecti);
        return new SaglikRaporu(simdi, gecti, tamamlandi, sonuclar);
    }

    private bool AcilDurdurIc(
        string neden,
        DateTimeOffset simdi,
        ref string? uyari,
        ref SaglikRaporu? rapor,
        ref bool acilNotr)
    {
        foreach (var motor in _motorlar.Values)
        {
            motor.ManuelHedef = 0;
            motor.Hedef = 0;
            motor.Cikis = 0;
            motor.Aktif = false;
        }

        _aktifBaslangic.Clear();
        foreach (var anahtar in _akimLimitBaslangic.Keys.ToList())
        {
            _akimLimitBaslangic[anahtar] = null;
        }

        foreach (var anahtar in _voltajLimitBaslangic.Keys.ToList())
        {
            _voltajLimitBaslangic[anahtar] = null;
        }

        _sonGonderimAktif = false;
        _notrGonderildi = true;
        _sonKomutGonderim = simdi;
        _acilDurumNedeni = null;
        acilNotr = true;

        if (_otomatikAktif)
        {
            _otomatikAktif = false;
            var raporYerel = RaporOlustur(false, neden, simdi);
            _sonRapor = raporYerel;
            rapor = raporYerel;
            _saglik = null;
            _log.Olay(LogSeviyesi.Hata, $"Otomatik test durduruldu: {neden}");
        }

        if (_ayarlar.DurdurmaKilitSaniye > 0)
        {
            _kilitBitis = simdi.AddSeconds(_ayarlar.DurdurmaKilitSaniye);
        }

        _log.Olay(LogSeviyesi.Uyari, $"ACİL DURDURMA: {neden}");
        uyari = neden;
        return true;
    }

    private void AcilDurdurUygula(string neden)
    {
        var simdi = _saat();
        string? uyari = null;
        SaglikRaporu? rapor = null;
        var acilNotr = false;

        lock (_kilit)
        {
            AcilDurdurIc(neden, simdi, ref uyari, ref rapor, ref acilNotr);
        }

        if (acilNotr)
        {
            GuvenliAcilNotrle();
        }

        if (uyari is not null)
        {
            _log.Olay(LogSeviyesi.Uyari, uyari);
            Uyari?.Invoke(this, uyari);
        }

        if (rapor is not null)
        {
            RaporHazir?.Invoke(this, rapor);
        }
    }

    private void GuvenliAcilNotrle()
    {
        try
        {
            _arac.AcilNotrle();
        }
        catch (Exception ex)
        {
            _log.Olay(LogSeviyesi.Hata, $"Acil nötrleme gönderilemedi: {ex.Message}");
        }
    }

    private void GuvenliKomutGonder(List<MotorKomutu> komutlar)
    {
        try
        {
            _arac.KomutGonder(komutlar);
        }
        catch (Exception ex)
        {
            lock (_kilit)
            {
                _acilDurumNedeni ??= $"Komut gönderilemedi: {ex.Message}";
            }

            _log.Olay(LogSeviyesi.Hata, $"Komut gönderilemedi: {ex.Message}");
        }
    }

    private void MotorDurumlariniOlustur()
    {
        _motorlar.Clear();
        _akimLimitBaslangic.Clear();
        _voltajLimitBaslangic.Clear();
        _aktifBaslangic.Clear();

        foreach (var ayar in _ayarlar.Motorlar)
        {
            _motorlar[ayar.MotorNo] = new MotorIcDurum
            {
                MotorNo = ayar.MotorNo,
                Ad = ayar.Ad
            };
            _akimLimitBaslangic[ayar.MotorNo] = null;
            _voltajLimitBaslangic[ayar.MotorNo] = null;
        }
    }

    private bool MotorlarAktifInternal()
    {
        return _motorlar.Values.Any(m =>
            m.Aktif || Math.Abs(m.Cikis) > 0.0001 || Math.Abs(m.Hedef) > 0.0001);
    }

    private bool KilitliInternal(DateTimeOffset simdi)
    {
        return _kilitBitis.HasValue && simdi < _kilitBitis.Value;
    }

    private int KilitKalanSaniyeInternal(DateTimeOffset simdi)
    {
        if (!_kilitBitis.HasValue)
        {
            return 0;
        }

        var kalan = (_kilitBitis.Value - simdi).TotalSeconds;
        return kalan <= 0 ? 0 : (int)Math.Ceiling(kalan);
    }

    private static string DurumAdi(BaglantiDurumu durum)
    {
        return durum switch
        {
            BaglantiDurumu.Bagli => "Bağlı",
            BaglantiDurumu.Baglaniyor => "Bekleniyor",
            _ => "Kopuk"
        };
    }

    private static string KapsamAdi(TestKapsami kapsam)
    {
        return kapsam switch
        {
            TestKapsami.Motor1 => "Motor 1",
            TestKapsami.Motor2 => "Motor 2",
            _ => "İki motor"
        };
    }

    private sealed class MotorIcDurum
    {
        public int MotorNo;
        public string Ad = string.Empty;
        public double ManuelHedef;
        public double Hedef;
        public double Cikis;
        public bool Aktif;
    }
}
