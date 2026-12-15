using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure.Mavlink;

namespace RovMotorTest.Infrastructure;

public sealed class JetsonBaglantisi : IAracBaglantisi
{
    private const int SioUdpConnReset = -1744830452;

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
    private TcpClient? _tcp;
    private NetworkStream? _tcpAkisi;
    private SerialPort? _seri;
    private IPEndPoint? _hedefUcNokta;
    private IPEndPoint? _sonGelenUcNokta;
    private bool _otomatikUcNoktaModu;
    private CancellationTokenSource? _iptal;
    private Task? _okumaGorevi;
    private bool _ciktiUs;
    private bool _ciktiAlindi;
    private double? _bataryaVoltajV;
    private double? _bataryaAkimA;
    private int _algilananSistemId;
    private int _algilananBilesenId;
    private bool _aracArmli;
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

    public string Ad => _ayarlar.BaglantiTuru switch
    {
        BaglantiTuru.Tcp => "Ethernet TCP MAVLink",
        BaglantiTuru.Seri => "Seri MAVLink",
        _ => "Ethernet UDP MAVLink"
    };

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

    public string? EtkinUcNoktaBilgisi
    {
        get
        {
            lock (_kilit)
            {
                var ucNokta = EtkinUdpUcNoktasiKilitli();
                if (ucNokta is not null)
                {
                    return _algilananSistemId > 0
                        ? $"{ucNokta} • SYS {_algilananSistemId}/{_algilananBilesenId}"
                        : ucNokta.ToString();
                }

                if (_algilananSistemId > 0)
                {
                    return $"SYS {_algilananSistemId}/{_algilananBilesenId}";
                }

                return null;
            }
        }
    }

    public bool AracArmli
    {
        get
        {
            lock (_kilit)
            {
                return _aracArmli;
            }
        }
    }

    public event EventHandler<BaglantiDurumu>? DurumDegisti;

    public event EventHandler<MotorTelemetri>? TelemetriGeldi;

    public event EventHandler<string>? HataOlustu;

    public event EventHandler<string>? BilgiGeldi;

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
                eski.TcpPort != kopya.TcpPort ||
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
        int hedefSistem;
        int hedefBilesen;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
            (hedefSistem, hedefBilesen) = HedefKimliklerKilitli(ayarlar);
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
                    hedefSistem,
                    hedefBilesen,
                    motor.MavlinkMotorNo,
                    komut.Yuzde);
                CerceveGonder(MavlinkSabitleri.MesajCommandLong, yuk);
            }

            return;
        }

        if (ayarlar.KomutYontemi == KomutYontemi.DoMotorTestPwm)
        {
            foreach (var komut in komutlar)
            {
                var motor = ayarlar.Motorlar.FirstOrDefault(m => m.MotorNo == komut.MotorNo);
                if (motor is null)
                {
                    continue;
                }

                var pwmUs = Math.Clamp(
                    Math.Round(ayarlar.PwmNotrUs + (komut.Yuzde / 100.0) * ayarlar.PwmAralikUs),
                    800,
                    2200);
                var yuk = MavlinkYuku.DoMotorTestPwm(
                    hedefSistem,
                    hedefBilesen,
                    motor.MavlinkMotorNo,
                    pwmUs);
                CerceveGonder(MavlinkSabitleri.MesajCommandLong, yuk);
            }

            return;
        }

        var pwm = new ushort[8];
        Array.Fill(pwm, ushort.MaxValue);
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

        var rcYuk = MavlinkYuku.RcChannelsOverride(hedefSistem, hedefBilesen, pwm);
        CerceveGonder(MavlinkSabitleri.MesajRcChannelsOverride, rcYuk);
    }

    public void AcilNotrle()
    {
        if (_disposed)
        {
            return;
        }

        TestAyarlari ayarlar;
        int hedefSistem;
        int hedefBilesen;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
            (hedefSistem, hedefBilesen) = HedefKimliklerKilitli(ayarlar);
        }

        var sifirlar = ayarlar.Motorlar
            .Select(m => new MotorKomutu(m.MotorNo, 0))
            .ToList();
        KomutGonder(sifirlar);

        if (ayarlar.KomutYontemi == KomutYontemi.RcKanallari)
        {
            var serbest = MavlinkYuku.RcChannelsRelease(hedefSistem, hedefBilesen);
            CerceveGonder(MavlinkSabitleri.MesajRcChannelsOverride, serbest);
        }

        var disarm = MavlinkYuku.Disarm(hedefSistem, hedefBilesen);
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
            tasimaVar = _udp is not null || _tcp is not null || _seri is not null;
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
            HataYayinla("Cihazdan heartbeat alınamadı; yeniden bağlanılacak.");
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
            _bataryaVoltajV = null;
            _bataryaAkimA = null;
            _algilananSistemId = 0;
            _algilananBilesenId = 0;
            _aracArmli = false;
            _sonGelenUcNokta = null;
            _otomatikUcNoktaModu = false;
            Array.Clear(_sonCikti);
            Array.Clear(_escVar);
        }

        DurumAyarla(BaglantiDurumu.Baglaniyor);

        try
        {
            if (ayarlar.BaglantiTuru == BaglantiTuru.Udp)
            {
                UdpBaglantisiAc(ayarlar);
            }
            else if (ayarlar.BaglantiTuru == BaglantiTuru.Tcp)
            {
                var iptal = new CancellationTokenSource();
                lock (_tasimaKilit)
                {
                    _iptal = iptal;
                    _okumaGorevi = Task.Run(() => TcpBaglanVeOkuAsync(ayarlar, iptal.Token));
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

                HeartbeatGonder(DateTimeOffset.UtcNow, zorla: true);
            }
        }
        catch (Exception ex)
        {
            HataYayinla($"Bağlantı açılamadı: {ex.Message}");
            TransportuKapat();
            DurumAyarla(BaglantiDurumu.Kopuk);
        }
    }

    private void UdpBaglantisiAc(TestAyarlari ayarlar)
    {
        var hamIp = ayarlar.IpAdresi.Trim();
        var otomatikMod =
            string.Equals(hamIp, "0.0.0.0", StringComparison.Ordinal) ||
            string.Equals(hamIp, "255.255.255.255", StringComparison.Ordinal);

        IPEndPoint? hedef = null;
        if (!otomatikMod)
        {
            var ip = AgYardimcisi.AdresCozumleAsync(hamIp).GetAwaiter().GetResult()
                     ?? throw new InvalidOperationException($"Hedef adres çözümlenemedi: {hamIp}");
            hedef = new IPEndPoint(ip, ayarlar.UdpPort);
        }
        else if (string.Equals(hamIp, "255.255.255.255", StringComparison.Ordinal))
        {
            hedef = new IPEndPoint(IPAddress.Broadcast, ayarlar.UdpPort);
        }

        var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        udp.ExclusiveAddressUse = false;
        udp.EnableBroadcast = true;
        if (OperatingSystem.IsWindows())
        {
            try
            {
                udp.Client.IOControl((IOControlCode)SioUdpConnReset, new byte[] { 0, 0, 0, 0 }, null);
            }
            catch
            {
            }
        }

        udp.Client.Bind(new IPEndPoint(IPAddress.Any, ayarlar.UdpYerelPort));
        var iptal = new CancellationTokenSource();

        lock (_kilit)
        {
            _otomatikUcNoktaModu = otomatikMod;
        }

        lock (_tasimaKilit)
        {
            _udp = udp;
            _hedefUcNokta = hedef;
            _iptal = iptal;
            _okumaGorevi = Task.Run(() => UdpOkumaDongusu(udp, iptal.Token));
        }

        HeartbeatGonder(DateTimeOffset.UtcNow, zorla: true);
    }

    private async Task TcpBaglanVeOkuAsync(TestAyarlari ayarlar, CancellationToken token)
    {
        TcpClient? tcp = null;
        try
        {
            var adres = await AgYardimcisi.AdresCozumleAsync(ayarlar.IpAdresi, token).ConfigureAwait(false);
            if (adres is null)
            {
                throw new InvalidOperationException($"TCP hedef adresi çözümlenemedi: {ayarlar.IpAdresi}");
            }

            tcp = new TcpClient { NoDelay = true };
            using var baglanIptal = CancellationTokenSource.CreateLinkedTokenSource(token);
            baglanIptal.CancelAfter(Math.Min(ayarlar.HeartbeatZamanAsimiMs, 3000));
            await tcp.ConnectAsync(adres, ayarlar.TcpPort, baglanIptal.Token).ConfigureAwait(false);

            var akis = tcp.GetStream();
            lock (_tasimaKilit)
            {
                if (token.IsCancellationRequested || _disposed)
                {
                    tcp.Dispose();
                    return;
                }

                _tcp = tcp;
                _tcpAkisi = akis;
            }

            HeartbeatGonder(DateTimeOffset.UtcNow, zorla: true);

            var tampon = new byte[4096];
            while (!token.IsCancellationRequested)
            {
                var okunan = await akis.ReadAsync(tampon.AsMemory(), token).ConfigureAwait(false);
                if (okunan <= 0)
                {
                    throw new IOException("Uzak cihaz TCP bağlantısını kapattı.");
                }

                VeriyiIsle(tampon.AsSpan(0, okunan), null);
            }
        }
        catch (OperationCanceledException)
        {
            tcp?.Dispose();
        }
        catch (ObjectDisposedException)
        {
            tcp?.Dispose();
        }
        catch (Exception ex)
        {
            tcp?.Dispose();
            if (!token.IsCancellationRequested && !_disposed)
            {
                DurumAyarla(BaglantiDurumu.Kopuk);
                HataYayinla($"TCP bağlantı/okuma hatası: {ex.Message}");
                TransportuKapat();
            }
        }
    }

    private void TransportuKapat()
    {
        UdpClient? udp;
        TcpClient? tcp;
        NetworkStream? tcpAkisi;
        SerialPort? seri;
        CancellationTokenSource? iptal;
        lock (_tasimaKilit)
        {
            udp = _udp;
            tcp = _tcp;
            tcpAkisi = _tcpAkisi;
            seri = _seri;
            iptal = _iptal;
            _udp = null;
            _tcp = null;
            _tcpAkisi = null;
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
            tcpAkisi?.Dispose();
        }
        catch
        {
        }

        try
        {
            tcp?.Dispose();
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
                try
                {
                    var sonuc = await udp.ReceiveAsync(token).ConfigureAwait(false);
                    VeriyiIsle(sonuc.Buffer, sonuc.RemoteEndPoint);
                }
                catch (SocketException ex) when (
                    ex.SocketErrorCode is SocketError.ConnectionReset or SocketError.TimedOut or SocketError.Interrupted)
                {
                    if (token.IsCancellationRequested || _disposed)
                    {
                        break;
                    }
                }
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
                        VeriyiIsle(tampon.AsSpan(0, okunan), null);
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

    private void VeriyiIsle(ReadOnlySpan<byte> veri, IPEndPoint? kaynakUcNokta)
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
            CerceveIsle(cerceve, kaynakUcNokta);
        }
    }

    private void CerceveIsle(MavlinkCerceve cerceve, IPEndPoint? kaynakUcNokta)
    {
        switch (cerceve.MesajId)
        {
            case MavlinkSabitleri.MesajHeartbeat:
                var hb = MavlinkYuku.HeartbeatAyristir(cerceve.Yuk);
                if (cerceve.SistemId != MavlinkSabitleri.GcsSistemId &&
                    hb?.AracTuru != MavlinkSabitleri.MavTypeGcs)
                {
                    HeartbeatAlindi(cerceve, hb, kaynakUcNokta);
                }

                break;

            case MavlinkSabitleri.MesajSysStatus:
                var sys = MavlinkYuku.SysStatusAyristir(cerceve.Yuk);
                if (sys is not null)
                {
                    BataryaGuncelle(sys);
                }

                break;

            case MavlinkSabitleri.MesajBatteryStatus:
                var bat = MavlinkYuku.BatteryStatusAyristir(cerceve.Yuk);
                if (bat is not null)
                {
                    BataryaGuncelle(bat);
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

            case MavlinkSabitleri.MesajEscTelemetry1To4:
                var escTelemetri = MavlinkYuku.EscTelemetry1To4Ayristir(cerceve.Yuk);
                if (escTelemetri is not null)
                {
                    EscTelemetriGuncelle(escTelemetri);
                }

                break;

            case MavlinkSabitleri.MesajCommandAck:
                var ack = MavlinkYuku.CommandAckAyristir(cerceve.Yuk);
                if (ack.Komut != 0 &&
                    ack.Sonuc is not MavlinkSabitleri.MavSonucKabulEdildi and not MavlinkSabitleri.MavSonucDevamEdiyor)
                {
                    CommandAckIsle(ack.Komut, ack.Sonuc);
                }

                break;

            case MavlinkSabitleri.MesajStatustext:
                var status = MavlinkYuku.StatustextAyristir(cerceve.Yuk);
                if (status is not null)
                {
                    BilgiYayinla($"[Araç] {status.Metin}");
                }

                break;
        }
    }

    private void HeartbeatAlindi(MavlinkCerceve cerceve, HeartbeatBilgisi? hb, IPEndPoint? kaynakUcNokta)
    {
        var yeniDurum = false;
        string? kesifBilgisi = null;

        lock (_kilit)
        {
            _sonHeartbeatZamani = DateTimeOffset.UtcNow;

            if (hb is not null)
            {
                _aracArmli = hb.Armli;
            }

            var otopilotMu = hb is not null && hb.Otopilot != MavlinkSabitleri.MavAutopilotInvalid;
            if (_algilananSistemId == 0 || otopilotMu)
            {
                _algilananSistemId = cerceve.SistemId;
                _algilananBilesenId = cerceve.BilesenId;
            }

            if (kaynakUcNokta is not null)
            {
                var ilkKesif = _sonGelenUcNokta is null || !_sonGelenUcNokta.Equals(kaynakUcNokta);
                _sonGelenUcNokta = kaynakUcNokta;
                if (ilkKesif)
                {
                    kesifBilgisi = $"Ethernet MAVLink cihazı algılandı: {kaynakUcNokta} (SYS {cerceve.SistemId}/COMP {cerceve.BilesenId})";
                }
            }

            if (_durum != BaglantiDurumu.Bagli)
            {
                _durum = BaglantiDurumu.Bagli;
                _sonAralikIstegi = DateTimeOffset.MinValue;
                yeniDurum = true;
            }
        }

        if (kesifBilgisi is not null)
        {
            BilgiYayinla(kesifBilgisi);
        }

        if (yeniDurum)
        {
            DurumDegisti?.Invoke(this, BaglantiDurumu.Bagli);
        }
    }

    private void BataryaGuncelle(BataryaDurumu batarya)
    {
        List<MotorTelemetri>? yayin = null;
        lock (_kilit)
        {
            if (batarya.VoltajV is double v)
            {
                _bataryaVoltajV = v;
            }

            if (batarya.AkimA is double a)
            {
                _bataryaAkimA = a;
            }

            if (!_ciktiAlindi)
            {
                yayin = TelemetriOlusturKilitli();
            }
        }

        if (yayin is { Count: > 0 })
        {
            Yayinla(yayin);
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

    private void EscTelemetriGuncelle(EscTelemetri1To4 esc)
    {
        List<MotorTelemetri>? yayin = null;
        lock (_kilit)
        {
            for (var i = 0; i < 4; i++)
            {
                if (esc.Rpm[i] is null && esc.VoltajV[i] is null && esc.AkimA[i] is null)
                {
                    continue;
                }

                _escVar[i] = true;
                _escRpm[i] = esc.Rpm[i] ?? _escRpm[i];
                _escVoltaj[i] = (float)(esc.VoltajV[i] ?? _escVoltaj[i]);
                _escAkim[i] = (float)(esc.AkimA[i] ?? _escAkim[i]);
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
        var gecici = new List<GeciciTelemetri>();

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
            double? escAkim = null;
            if (motor.EscIndex >= 0 && motor.EscIndex < _escVar.Length && _escVar[motor.EscIndex])
            {
                rpm = _escRpm[motor.EscIndex];
                if (_escVoltaj[motor.EscIndex] > 0.1f)
                {
                    voltaj = _escVoltaj[motor.EscIndex];
                }

                if (_escAkim[motor.EscIndex] >= 0)
                {
                    escAkim = _escAkim[motor.EscIndex];
                }
            }

            var agirlik = pwm is double pwmDegeri
                ? Math.Abs(pwmDegeri - _ayarlar.PwmNotrUs)
                : 0;
            gecici.Add(new GeciciTelemetri(motor.MotorNo, pwm, rpm, voltaj, escAkim, agirlik));
        }

        var escAkimlari = gecici.Select(g => g.EscAkim).ToArray();
        var agirliklar = gecici.Select(g => g.Agirlik).ToArray();
        var akimlar = AkimPaylastirici.Paylastir(_bataryaAkimA, escAkimlari, agirliklar);

        for (var i = 0; i < gecici.Count; i++)
        {
            var veri = gecici[i];
            var voltaj = veri.Voltaj ?? _bataryaVoltajV;
            var akim = akimlar[i];

            if (veri.Pwm is null && veri.Rpm is null && voltaj is null && akim is null)
            {
                continue;
            }

            liste.Add(new MotorTelemetri(veri.MotorNo, veri.Pwm, veri.Rpm, akim, voltaj, zaman));
        }

        return liste;
    }

    private void CommandAckIsle(ushort komut, byte sonuc)
    {
        var aciklama = MavlinkYuku.AckAciklamasi(sonuc);
        if (komut == MavlinkSabitleri.KomutDoMotorTest)
        {
            HataYayinla(
                $"Araç motor test komutunu reddetti: {aciklama} (COMMAND_ACK={sonuc}).");
            return;
        }

        BilgiYayinla(
            $"Araç {KomutAdi(komut)} komutunu reddetti: {aciklama} (COMMAND_ACK={sonuc}).");
    }

    private static string KomutAdi(ushort komut)
    {
        return komut switch
        {
            MavlinkSabitleri.KomutDoMotorTest => "DO_MOTOR_TEST",
            MavlinkSabitleri.KomutComponentArmDisarm => "ARM/DISARM",
            MavlinkSabitleri.KomutSetMessageInterval => "SET_MESSAGE_INTERVAL",
            _ => $"#{komut}"
        };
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
        int hedefSistem;
        int hedefBilesen;
        lock (_kilit)
        {
            ayarlar = _ayarlar;
            (hedefSistem, hedefBilesen) = HedefKimliklerKilitli(ayarlar);
        }

        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajServoOutputRaw, 100_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajSysStatus, 200_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajBatteryStatus, 250_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajEscStatus, 200_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajEscTelemetry1To4, 200_000));
        CerceveGonder(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(hedefSistem, hedefBilesen, MavlinkSabitleri.MesajActuatorOutputStatus, 100_000));
        CerceveGonder(
            MavlinkSabitleri.MesajRequestDataStream,
            MavlinkYuku.RequestDataStream(hedefSistem, hedefBilesen, 0, 10, 1));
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
        NetworkStream? tcpAkisi;
        SerialPort? seri;
        IPEndPoint? hedef;
        IPEndPoint? gelen;
        bool otomatikMod;

        lock (_kilit)
        {
            otomatikMod = _otomatikUcNoktaModu;
            gelen = _sonGelenUcNokta;
        }

        lock (_tasimaKilit)
        {
            udp = _udp;
            tcpAkisi = _tcpAkisi;
            seri = _seri;
            hedef = _hedefUcNokta;
        }

        if (udp is not null)
        {
            if (otomatikMod)
            {
                if (gelen is not null)
                {
                    udp.Send(cerceve, cerceve.Length, gelen);
                }
                else if (hedef is not null)
                {
                    udp.Send(cerceve, cerceve.Length, hedef);
                }

                return;
            }

            if (hedef is not null)
            {
                udp.Send(cerceve, cerceve.Length, hedef);
            }

            if (gelen is not null &&
                (hedef is null || (gelen.Address.Equals(hedef.Address) && gelen.Port != hedef.Port)))
            {
                udp.Send(cerceve, cerceve.Length, gelen);
            }

            return;
        }

        if (tcpAkisi is not null)
        {
            tcpAkisi.Write(cerceve, 0, cerceve.Length);
            tcpAkisi.Flush();
            return;
        }

        if (seri is { IsOpen: true })
        {
            seri.BaseStream.Write(cerceve, 0, cerceve.Length);
            seri.BaseStream.Flush();
        }
    }

    private IPEndPoint? EtkinUdpUcNoktasiKilitli()
    {
        if (_otomatikUcNoktaModu && _sonGelenUcNokta is not null)
        {
            return _sonGelenUcNokta;
        }

        if (_sonGelenUcNokta is not null &&
            _hedefUcNokta is not null &&
            _sonGelenUcNokta.Address.Equals(_hedefUcNokta.Address))
        {
            return _sonGelenUcNokta;
        }

        return _hedefUcNokta;
    }

    private (int SistemId, int BilesenId) HedefKimliklerKilitli(TestAyarlari ayarlar)
    {
        var sys = ayarlar.HedefSistem > 0
            ? ayarlar.HedefSistem
            : _algilananSistemId > 0
                ? _algilananSistemId
                : 1;
        var comp = ayarlar.HedefBilesen > 0
            ? ayarlar.HedefBilesen
            : _algilananBilesenId > 0
                ? _algilananBilesenId
                : 1;
        return (sys, comp);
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

    private void BilgiYayinla(string mesaj)
    {
        if (_disposed)
        {
            return;
        }

        BilgiGeldi?.Invoke(this, mesaj);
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

    private sealed record GeciciTelemetri(
        int MotorNo,
        double? Pwm,
        double? Rpm,
        double? Voltaj,
        double? EscAkim,
        double Agirlik);
}
