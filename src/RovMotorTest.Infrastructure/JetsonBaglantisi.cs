using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure.Mavlink;

namespace RovMotorTest.Infrastructure;

public sealed class JetsonBaglantisi : IAracBaglantisi
{
    private readonly object _kilit = new();
    private readonly object _gonderimKilit = new();
    private readonly object _tasimaKilit = new();
    private readonly double?[] _sonCikti = new double?[32];
    private readonly bool[] _escVar = new bool[64];
    private readonly int[] _escRpm = new int[64];
    private readonly float[] _escVoltaj = new float[64];
    private readonly float[] _escAkim = new float[64];

    private TestAyarlari _ayarlar;
    private MavlinkAyristirici _ayristirici = new();
    private BaglantiDurumu _durum = BaglantiDurumu.Kopuk;
    private UdpClient? _udp;
    private SerialPort? _seri;
    private IPEndPoint? _hedefUcNokta;
    private CancellationTokenSource? _iptal;
    private Task? _okumaGorevi;
    private bool _ciktiUs;
    private bool _ciktiAlindi;
    private bool _aktifIstek;
    private bool _disposed;
    private byte _sira;
    private DateTimeOffset _sonHeartbeatZamani = DateTimeOffset.MinValue;
    private DateTimeOffset _sonGonderilenHeartbeat = DateTimeOffset.MinValue;
    private DateTimeOffset _sonAralikIstegi = DateTimeOffset.MinValue;
    private DateTimeOffset _sonBaglanmaDenemesi = DateTimeOffset.MinValue;
    private DateTimeOffset _sonHataZamani = DateTimeOffset.MinValue;

    public JetsonBaglantisi(TestAyarlari ayarlar)
    {
        _ayarlar = (ayarlar ?? throw new ArgumentNullException(nameof(ayarlar))).Kopyala();
        _ayarlar.NormalizeEt();
    }

    public string Ad => "Jetson MAVLink";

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

    public event EventHandler<BaglantiDurumu>? DurumDegisti;

    public event EventHandler<MotorTelemetri>? TelemetriGeldi;

    public event EventHandler<string>? HataOlustu;

    public void Baslat()
    {
        lock (_kilit)
        {
            if (_disposed || _aktifIstek)
            {
                return;
            }

            _aktifIstek = true;
        }

        BaglantiAc();
    }

    public void Durdur()
    {
        lock (_kilit)
        {
            _aktifIstek = false;
        }

        TransportuKapat();
        DurumAyarla(BaglantiDurumu.Kopuk);
    }

    public void AyarlariGuncelle(TestAyarlari ayarlar)
    {
        if (ayarlar is null || _disposed)
        {
            return;
        }

        var kopya = ayarlar.Kopyala();
        kopya.NormalizeEt();

        bool kritikDegisti;
        bool aktif;
        lock (_kilit)
        {
            var eski = _ayarlar;
            kritikDegisti =
                eski.BaglantiTuru != kopya.BaglantiTuru ||
                eski.IpAdresi != kopya.IpAdresi ||
                eski.UdpPort != kopya.UdpPort ||
                eski.UdpYerelPort != kopya.UdpYerelPort ||
                eski.ComPort != kopya.ComPort ||
                eski.BaudRate != kopya.BaudRate;
            _ayarlar = kopya;
            aktif = _aktifIstek;
        }

        if (kritikDegisti && aktif)
        {
            Durdur();
            Baslat();
        }
    }

    public void KomutGonder(IReadOnlyList<MotorKomutu> komutlar)
    {
        if (_disposed || komutlar is null || komutlar.Count == 0)
        {
            return;
        }

        TestAyarlari ayarlar;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
        }

        if (ayarlar.KomutYontemi == KomutYontemi.DoMotorTest)
        {
            foreach (var komut in komutlar)
            {
                var motor = ayarlar.Motorlar.FirstOrDefault(m => m.MotorNo == komut.MotorNo);
                if (motor is null)
                {
                    continue;
                }

                var yuk = MavlinkYuku.DoMotorTest(
                    ayarlar.HedefSistem,
                    ayarlar.HedefBilesen,
                    motor.MavlinkMotorNo,
                    komut.Yuzde);
                CerceveGonder(MavlinkSabitleri.MesajCommandLong, yuk);
            }

            return;
        }

        var pwm = new ushort[8];
        foreach (var komut in komutlar)
        {
            var motor = ayarlar.Motorlar.FirstOrDefault(m => m.MotorNo == komut.MotorNo);
            if (motor is null || motor.RcKanal is < 1 or > 8)
            {
                continue;
            }

            var deger = ayarlar.PwmNotrUs + (komut.Yuzde / 100.0) * ayarlar.PwmAralikUs;
            pwm[motor.RcKanal - 1] = (ushort)Math.Clamp(Math.Round(deger), 0, 65535);
        }

        var rcYuk = MavlinkYuku.RcChannelsOverride(ayarlar.HedefSistem, ayarlar.HedefBilesen, pwm);
        CerceveGonder(MavlinkSabitleri.MesajRcChannelsOverride, rcYuk);
    }

    public void AcilNotrle()
    {
        if (_disposed)
        {
            return;
        }

        TestAyarlari ayarlar;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
        }

        var sifirlar = ayarlar.Motorlar
            .Select(m => new MotorKomutu(m.MotorNo, 0))
            .ToList();
        KomutGonder(sifirlar);

        var disarm = MavlinkYuku.Disarm(ayarlar.HedefSistem, ayarlar.HedefBilesen);
        CerceveGonder(MavlinkSabitleri.MesajCommandLong, disarm);
    }

    public void Tick(DateTimeOffset simdi)
    {
        if (_disposed)
        {
            return;
        }

        TestAyarlari ayarlar;
        BaglantiDurumu durum;
        bool aktif;
        bool tasimaVar;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
            durum = _durum;
            aktif = _aktifIstek;
            tasimaVar = _udp is not null || _seri is not null;
        }

        if (!aktif)
        {
            return;
        }

        if (!tasimaVar)
        {
            if ((simdi - _sonBaglanmaDenemesi).TotalMilliseconds >= ayarlar.YenidenBaglanmaAraligiMs)
            {
                BaglantiAc();
            }

            return;
        }

        HeartbeatGonder(simdi);

        if (durum == BaglantiDurumu.Bagli)
        {
            var sonHeartbeat = _sonHeartbeatZamani;
            if ((simdi - sonHeartbeat).TotalMilliseconds > ayarlar.HeartbeatZamanAsimiMs)
            {
                DurumAyarla(BaglantiDurumu.Kopuk);
                HataYayinla("Bağlantı koptu (heartbeat zaman aşımı).");
                TransportuKapat();
                lock (_kilit)
                {
                    _sonBaglanmaDenemesi = simdi;
                }

                return;
            }

            MesajAraliklariIste(simdi);
            return;
        }

        if (durum == BaglantiDurumu.Baglaniyor &&
            (simdi - _sonBaglanmaDenemesi).TotalMilliseconds > ayarlar.HeartbeatZamanAsimiMs)
        {
            DurumAyarla(BaglantiDurumu.Kopuk);
            HataYayinla("Jetson'dan heartbeat alınamadı; yeniden bağlanılacak.");
            TransportuKapat();
            lock (_kilit)
            {
                _sonBaglanmaDenemesi = simdi;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        lock (_kilit)
        {
            _aktifIstek = false;
        }

        TransportuKapat();
        DurumAyarla(BaglantiDurumu.Kopuk);
    }

    private void BaglantiAc()
    {
        if (_disposed)
        {
            return;
        }

        TransportuKapat();

        TestAyarlari ayarlar;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
            _ayristirici = new MavlinkAyristirici();
            _sonHeartbeatZamani = DateTimeOffset.MinValue;
            _sonGonderilenHeartbeat = DateTimeOffset.MinValue;
            _sonAralikIstegi = DateTimeOffset.MinValue;
            _sonBaglanmaDenemesi = DateTimeOffset.UtcNow;
            _ciktiAlindi = false;
            Array.Clear(_sonCikti);
            Array.Clear(_escVar);
        }

        DurumAyarla(BaglantiDurumu.Baglaniyor);

        try
        {
            if (ayarlar.BaglantiTuru == BaglantiTuru.Udp)
            {
                var yerel = new IPEndPoint(IPAddress.Any, ayarlar.UdpYerelPort);
                var udp = new UdpClient(yerel);
                var hedef = new IPEndPoint(IPAddress.Parse(ayarlar.IpAdresi), ayarlar.UdpPort);
                var iptal = new CancellationTokenSource();

                lock (_tasimaKilit)
                {
                    _udp = udp;
                    _hedefUcNokta = hedef;
                    _iptal = iptal;
                    _okumaGorevi = Task.Run(() => UdpOkumaDongusu(udp, iptal.Token));
                }
            }
            else
            {
                var seri = new SerialPort(
                    ayarlar.ComPort,
                    ayarlar.BaudRate,
                    Parity.None,
                    8,
                    StopBits.One)
                {
                    ReadTimeout = 200,
                    WriteTimeout = 500
                };
                seri.Open();
                var iptal = new CancellationTokenSource();

                lock (_tasimaKilit)
                {
                    _seri = seri;
                    _iptal = iptal;
                    _okumaGorevi = Task.Run(() => SeriOkumaDongusu(seri, iptal.Token));
                }
            }

            HeartbeatGonder(DateTimeOffset.UtcNow, zorla: true);
        }
        catch (Exception ex)
        {
            HataYayinla($"Bağlantı açılamadı: {ex.Message}");
            TransportuKapat();
            DurumAyarla(BaglantiDurumu.Kopuk);
        }
    }

    private void TransportuKapat()
    {
        UdpClient? udp;
        SerialPort? seri;
        CancellationTokenSource? iptal;
        lock (_tasimaKilit)
        {
            udp = _udp;
            seri = _seri;
            iptal = _iptal;
            _udp = null;
            _seri = null;
            _iptal = null;
            _hedefUcNokta = null;
            _okumaGorevi = null;
        }

        try
        {
            iptal?.Cancel();
        }
        catch
        {
        }

        try
        {
            udp?.Dispose();
        }
        catch
        {
        }

        try
        {
            if (seri is not null)
            {
                if (seri.IsOpen)
                {
                    seri.Close();
                }

                seri.Dispose();
            }
        }
        catch
        {
        }
    }

    private async Task UdpOkumaDongusu(UdpClient udp, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var sonuc = await udp.ReceiveAsync(token).ConfigureAwait(false);
                VeriyiIsle(sonuc.Buffer);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested && !_disposed)
            {
                DurumAyarla(BaglantiDurumu.Kopuk);
                HataYayinla($"UDP okuma hatası: {ex.Message}");
                TransportuKapat();
            }
        }
    }

    private void SeriOkumaDongusu(SerialPort seri, CancellationToken token)
    {
        var tampon = new byte[4096];
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var okunan = seri.Read(tampon, 0, tampon.Length);
                    if (okunan > 0)
                    {
                        VeriyiIsle(tampon.AsSpan(0, okunan));
                    }
                }
                catch (TimeoutException)
                {
                }
            }
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested && !_disposed)
            {
                DurumAyarla(BaglantiDurumu.Kopuk);
                HataYayinla($"Seri port okuma hatası: {ex.Message}");
                TransportuKapat();
            }
        }
    }

    private void VeriyiIsle(ReadOnlySpan<byte> veri)
    {
        if (_disposed)
        {
            return;
        }

        IReadOnlyList<MavlinkCerceve> cerceveler;
        lock (_kilit)
        {
            cerceveler = _ayristirici.Besle(veri);
        }

        foreach (var cerceve in cerceveler)
        {
            CerceveIsle(cerceve);
        }
    }

    private void CerceveIsle(MavlinkCerceve cerceve)
    {
        switch (cerceve.MesajId)
        {
            case MavlinkSabitleri.MesajHeartbeat:
                if (cerceve.SistemId != MavlinkSabitleri.GcsSistemId)
                {
                    HeartbeatAlindi();
                }

                break;

            case MavlinkSabitleri.MesajServoOutputRaw:
                var servo = MavlinkYuku.ServoOutputRawAyristir(cerceve.Yuk);
                if (servo is not null)
                {
                    var degerler = new double?[servo.Pwm.Length];
                    for (var i = 0; i < servo.Pwm.Length; i++)
                    {
                        degerler[i] = servo.Pwm[i] == 0 ? null : servo.Pwm[i];
                    }

                    CiktilariGuncelle(degerler, true);
                }

                break;

            case MavlinkSabitleri.MesajActuatorOutputStatus:
                var actuator = MavlinkYuku.ActuatorOutputStatusAyristir(cerceve.Yuk);
                if (actuator is not null)
                {
                    var degerler = new double?[actuator.Aktuatorler.Length];
                    for (var i = 0; i < actuator.Aktuatorler.Length; i++)
                    {
                        degerler[i] = actuator.Aktuatorler[i];
                    }

                    CiktilariGuncelle(degerler, false);
                }

                break;

            case MavlinkSabitleri.MesajEscStatus:
                var esc = MavlinkYuku.EscStatusAyristir(cerceve.Yuk);
                if (esc is not null)
                {
                    EscGuncelle(esc);
                }

                break;
        }
    }

    private void HeartbeatAlindi()
    {
        var yeniDurum = false;
        lock (_kilit)
        {
            _sonHeartbeatZamani = DateTimeOffset.UtcNow;
            if (_durum != BaglantiDurumu.Bagli)
            {
                _durum = BaglantiDurumu.Bagli;
                _sonAralikIstegi = DateTimeOffset.MinValue;
                yeniDurum = true;
            }
        }

        if (yeniDurum)
        {
            DurumDegisti?.Invoke(this, BaglantiDurumu.Bagli);
        }
    }

    private void CiktilariGuncelle(double?[] degerler, bool usDegeri)
    {
        List<MotorTelemetri> yayin;
        lock (_kilit)
        {
            for (var i = 0; i < _sonCikti.Length; i++)
            {
                _sonCikti[i] = i < degerler.Length ? degerler[i] : null;
            }

            _ciktiUs = usDegeri;
            _ciktiAlindi = true;
            yayin = TelemetriOlusturKilitli();
        }

        Yayinla(yayin);
    }

    private void EscGuncelle(EscStatus esc)
    {
        List<MotorTelemetri>? yayin = null;
        lock (_kilit)
        {
            for (var i = 0; i < 4; i++)
            {
                var index = esc.Index + i;
                if (index < 0 || index >= _escVar.Length)
                {
                    continue;
                }

                _escVar[index] = true;
                _escRpm[index] = esc.Rpm[i];
                _escVoltaj[index] = esc.Voltaj[i];
                _escAkim[index] = esc.Akim[i];
            }

            if (!_ciktiAlindi)
            {
                yayin = TelemetriOlusturKilitli();
            }
        }

        if (yayin is not null)
        {
            Yayinla(yayin);
        }
    }

    private List<MotorTelemetri> TelemetriOlusturKilitli()
    {
        var liste = new List<MotorTelemetri>();
        var zaman = DateTimeOffset.UtcNow;

        foreach (var motor in _ayarlar.Motorlar.OrderBy(m => m.MotorNo))
        {
            double? pwm = null;
            var index = motor.AktuatorIndex;
            if (index >= 0 && index < _sonCikti.Length && _sonCikti[index] is double ham)
            {
                if (_ciktiUs)
                {
                    pwm = ham > 0 ? ham : null;
                }
                else if (Math.Abs(ham) <= 1.5)
                {
                    pwm = _ayarlar.PwmNotrUs + ham * _ayarlar.PwmAralikUs;
                }
                else if (ham is >= 500 and <= 2500)
                {
                    pwm = ham;
                }
            }

            double? rpm = null;
            double? voltaj = null;
            double? akim = null;
            if (motor.EscIndex >= 0 && motor.EscIndex < _escVar.Length && _escVar[motor.EscIndex])
            {
                rpm = _escRpm[motor.EscIndex];
                if (_escVoltaj[motor.EscIndex] > 0.1f)
                {
                    voltaj = _escVoltaj[motor.EscIndex];
                }

                if (_escAkim[motor.EscIndex] >= 0)
                {
                    akim = _escAkim[motor.EscIndex];
                }
            }

            if (pwm is null && rpm is null && voltaj is null && akim is null)
            {
                continue;
            }

            liste.Add(new MotorTelemetri(motor.MotorNo, pwm, rpm, akim, voltaj, zaman));
        }

        return liste;
    }

    private void Yayinla(List<MotorTelemetri> telemetriler)
    {
        foreach (var telemetri in telemetriler)
        {
            TelemetriGeldi?.Invoke(this, telemetri);
        }
    }

    private void HeartbeatGonder(DateTimeOffset simdi, bool zorla = false)
    {
        Exception? hata = null;
        lock (_gonderimKilit)
        {
            if (!zorla && (simdi - _sonGonderilenHeartbeat).TotalMilliseconds < 1000)
            {
                return;
            }

            _sonGonderilenHeartbeat = simdi;
            try
            {
                CerceveGonderKilitli(MavlinkSabitleri.MesajHeartbeat, MavlinkYuku.Heartbeat());
            }
            catch (Exception ex)
            {
                hata = ex;
            }
        }

        if (hata is not null)
        {
            GonderimHatasi(hata);
        }
    }

    private void MesajAraliklariIste(DateTimeOffset simdi)
    {
        if ((simdi - _sonAralikIstegi).TotalSeconds < 10)
        {
            return;
        }

        _sonAralikIstegi = simdi;

        TestAyarlari ayarlar;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
        }

        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(
                ayarlar.HedefSistem,
                ayarlar.HedefBilesen,
                MavlinkSabitleri.MesajServoOutputRaw,
                100_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(
                ayarlar.HedefSistem,
                ayarlar.HedefBilesen,
                MavlinkSabitleri.MesajEscStatus,
                200_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(
                ayarlar.HedefSistem,
                ayarlar.HedefBilesen,
                MavlinkSabitleri.MesajActuatorOutputStatus,
                100_000));
    }

    private void CerceveGonder(uint mesajId, byte[] yuk)
    {
        Exception? hata = null;
        lock (_gonderimKilit)
        {
            try
            {
                CerceveGonderKilitli(mesajId, yuk);
            }
            catch (Exception ex)
            {
                hata = ex;
            }
        }

        if (hata is not null)
        {
            GonderimHatasi(hata);
        }
    }

    private void CerceveGonderKilitli(uint mesajId, byte[] yuk)
    {
        var cerceve = MavlinkCodec.CerceveOlustur(mesajId, yuk, ref _sira);
        UdpClient? udp;
        SerialPort? seri;
        IPEndPoint? hedef;
        lock (_tasimaKilit)
        {
            udp = _udp;
            seri = _seri;
            hedef = _hedefUcNokta;
        }

        if (udp is not null && hedef is not null)
        {
            udp.Send(cerceve, cerceve.Length, hedef);
            return;
        }

        if (seri is { IsOpen: true })
        {
            seri.BaseStream.Write(cerceve, 0, cerceve.Length);
            seri.BaseStream.Flush();
        }
    }

    private void GonderimHatasi(Exception ex)
    {
        if (_disposed)
        {
            return;
        }

        DurumAyarla(BaglantiDurumu.Kopuk);
        HataYayinla($"Gönderim hatası: {ex.Message}");
        TransportuKapat();
        lock (_kilit)
        {
            _sonBaglanmaDenemesi = DateTimeOffset.UtcNow;
        }
    }

    private void HataYayinla(string mesaj)
    {
        if (_disposed)
        {
            return;
        }

        var simdi = DateTimeOffset.UtcNow;
        var yayinla = false;
        lock (_kilit)
        {
            if ((simdi - _sonHataZamani).TotalSeconds >= 1)
            {
                _sonHataZamani = simdi;
                yayinla = true;
            }
        }

        if (yayinla)
        {
            HataOlustu?.Invoke(this, mesaj);
        }
    }

    private void DurumAyarla(BaglantiDurumu yeniDurum)
    {
        var degisti = false;
        lock (_kilit)
        {
            if (_durum != yeniDurum)
            {
                _durum = yeniDurum;
                degisti = true;
            }
        }

        if (degisti)
        {
            DurumDegisti?.Invoke(this, yeniDurum);
        }
    }
}
