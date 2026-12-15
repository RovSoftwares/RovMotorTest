using System.Globalization;
using RovMotorTest.App.Kontroller;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.App;

public sealed class AyarlarFormu : Form
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly TestAyarlari _ayarlar;
    private readonly Panel _kaydirma;
    private readonly Panel _icerik;
    private readonly List<KartPaneli> _kartlar = [];
    private readonly Label _hataEtiketi;
    private readonly Label _agBilgiEtiketi;
    private readonly OzelButon _agTestButonu;
    private readonly OzelButon _otomatikDinleButonu;

    private readonly ComboBox _baglantiTuru;
    private readonly ComboBox _komutYontemi;
    private readonly TextBox _ipAdresi;
    private readonly NumericUpDown _udpPort;
    private readonly NumericUpDown _udpYerelPort;
    private readonly NumericUpDown _tcpPort;
    private readonly TextBox _comPort;
    private readonly NumericUpDown _baudRate;
    private readonly NumericUpDown _hedefSistem;
    private readonly NumericUpDown _hedefBilesen;

    private readonly TextBox[] _motorAdlari = new TextBox[2];
    private readonly NumericUpDown[] _mavlinkMotorNo = new NumericUpDown[2];
    private readonly NumericUpDown[] _rcKanal = new NumericUpDown[2];
    private readonly NumericUpDown[] _escIndex = new NumericUpDown[2];
    private readonly NumericUpDown[] _aktuatorIndex = new NumericUpDown[2];

    private readonly NumericUpDown _rampa;
    private readonly NumericUpDown _komutHz;
    private readonly NumericUpDown _pwmNotr;
    private readonly NumericUpDown _pwmAralik;
    private readonly NumericUpDown _maksAkim;
    private readonly NumericUpDown _minVoltaj;
    private readonly NumericUpDown _maksVoltaj;
    private readonly NumericUpDown _failsafeMs;
    private readonly NumericUpDown _heartbeatMs;
    private readonly NumericUpDown _aktifTelemetriMs;
    private readonly NumericUpDown _kilitSaniye;
    private readonly NumericUpDown _limitAsimMs;
    private readonly NumericUpDown _yenidenBaglanmaMs;
    private readonly NumericUpDown _kontrolDongusuMs;

    private readonly NumericUpDown _uyusmaToleransi;
    private readonly NumericUpDown _uyusmaMinKomut;
    private readonly NumericUpDown _uyusmaOrani;
    private readonly NumericUpDown _stallRpm;
    private readonly NumericUpDown _stallSuresi;

    private readonly DataGridView _adimlar;

    public AyarlarFormu(TestAyarlari ayarlar)
    {
        _ayarlar = (ayarlar ?? new TestAyarlari()).Kopyala();
        _ayarlar.NormalizeEt();

        _baglantiTuru = Secim("UDP (Ethernet)", "TCP (Ethernet)", "Seri Port (USB/UART)");
        _komutYontemi = Secim("DO_MOTOR_TEST (%)", "DO_MOTOR_TEST (PWM µs)", "RC_CHANNELS_OVERRIDE");
        _ipAdresi = MetinKutusu(_ayarlar.IpAdresi);
        _udpPort = Sayi(1, 65535, _ayarlar.UdpPort);
        _udpYerelPort = Sayi(1, 65535, _ayarlar.UdpYerelPort);
        _tcpPort = Sayi(1, 65535, _ayarlar.TcpPort);
        _comPort = MetinKutusu(_ayarlar.ComPort);
        _baudRate = Sayi(1200, 921600, _ayarlar.BaudRate, 0, 100);
        _hedefSistem = Sayi(0, 255, _ayarlar.HedefSistem);
        _hedefBilesen = Sayi(0, 255, _ayarlar.HedefBilesen);

        _agBilgiEtiketi = Tema.Etiket(YerelAgMetni(), Tema.SolukMetin, Tema.Mini);
        _agTestButonu = OzelButon.Ikincil("AĞ TESTİ");
        _otomatikDinleButonu = OzelButon.Ikincil("OTO DİNLE (0.0.0.0)");

        _rampa = Sayi(1, 200, (decimal)_ayarlar.RampaHiziYuzdeSaniye);
        _komutHz = Sayi(1, 50, _ayarlar.KomutGonderimHz);
        _pwmNotr = Sayi(800, 2200, _ayarlar.PwmNotrUs);
        _pwmAralik = Sayi(50, 600, _ayarlar.PwmAralikUs);
        _maksAkim = Sayi(1, 500, (decimal)_ayarlar.MaksAkimA, 1, 1);
        _minVoltaj = Sayi(0, 200, (decimal)_ayarlar.MinVoltajV, 1, 0.5m);
        _maksVoltaj = Sayi(0, 200, (decimal)_ayarlar.MaksVoltajV, 1, 0.5m);
        _failsafeMs = Sayi(100, 5000, _ayarlar.FailsafeKomutMs, 0, 50);
        _heartbeatMs = Sayi(500, 30000, _ayarlar.HeartbeatZamanAsimiMs, 0, 100);
        _aktifTelemetriMs = Sayi(200, 10000, _ayarlar.AktifTelemetriZamanAsimiMs, 0, 100);
        _kilitSaniye = Sayi(0, 300, _ayarlar.DurdurmaKilitSaniye);
        _limitAsimMs = Sayi(0, 5000, _ayarlar.LimitAsimSuresiMs, 0, 50);
        _yenidenBaglanmaMs = Sayi(200, 30000, _ayarlar.YenidenBaglanmaAraligiMs, 0, 100);
        _kontrolDongusuMs = Sayi(500, 10000, _ayarlar.KontrolDongusuZamanAsimiMs, 0, 100);

        _uyusmaToleransi = Sayi(1, 100, (decimal)_ayarlar.Saglik.UyusmaToleransiYuzde);
        _uyusmaMinKomut = Sayi(0, 100, (decimal)_ayarlar.Saglik.UyusmaMinKomutYuzde);
        _uyusmaOrani = Sayi(0.01m, 1m, (decimal)_ayarlar.Saglik.UyusmaBasarisizlikOrani, 2, 0.05m);
        _stallRpm = Sayi(0, 100000, (decimal)_ayarlar.Saglik.StallRpmEsigi);
        _stallSuresi = Sayi(200, 60000, _ayarlar.Saglik.StallSuresiMs, 0, 100);

        _adimlar = AdimTablosuOlustur();
        _hataEtiketi = Tema.Etiket(string.Empty, Tema.Metin, Tema.Kucuk);
        _kaydirma = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        _icerik = new Panel
        {
            BackColor = Tema.ArkaPlan,
            Location = Point.Empty
        };
        _kaydirma.Controls.Add(_icerik);
        _kaydirma.Resize += (_, _) => KartlariYerlestir();

        _baglantiTuru.SelectedIndex = _ayarlar.BaglantiTuru switch
        {
            BaglantiTuru.Tcp => 1,
            BaglantiTuru.Seri => 2,
            _ => 0
        };
        _komutYontemi.SelectedIndex = _ayarlar.KomutYontemi switch
        {
            KomutYontemi.DoMotorTestPwm => 1,
            KomutYontemi.RcKanallari => 2,
            _ => 0
        };
        _baglantiTuru.SelectedIndexChanged += (_, _) => BaglantiAlanlariniGuncelle();

        Kur();
        AdimlariYukle();
        BaglantiAlanlariniGuncelle();
        Tema.IkonUygula(this);
        Tema.KoyuBaslik(this);
    }

    public TestAyarlari? Sonuc { get; private set; }

    private void Kur()
    {
        SuspendLayout();

        Text = "Ayarlar - ROV Motor Test";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Tema.ArkaPlan;
        ForeColor = Tema.Metin;
        Font = Tema.Govde;
        MinimumSize = new Size(720, 560);
        Tema.EkranaSigdir(this, 860, 760);
        Padding = new Padding(16, 12, 16, 12);

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        kok.Controls.Add(BaslikOlustur(), 0, 0);
        kok.Controls.Add(_kaydirma, 0, 1);
        kok.Controls.Add(AltSatirOlustur(), 0, 2);

        Controls.Add(kok);

        _kartlar.Add(Kart("BAĞLANTI (ETHERNET / SERİ)", 276, BaglantiIzgarasi()));
        _kartlar.Add(Kart("MOTOR EŞLEME", 172, MotorIzgarasi()));
        _kartlar.Add(Kart("GÜVENLİK VE LİMİTLER", 292, GuvenlikIzgarasi()));
        _kartlar.Add(Kart("OTOMATİK ROV TEST PROFİLİ", 318, OtomatikIzgarasi()));
        _kartlar.Add(Kart("SAĞLIK DEĞERLENDİRME", 160, SaglikIzgarasi()));

        foreach (var kart in _kartlar)
        {
            _icerik.Controls.Add(kart);
        }

        KartlariYerlestir();
        ResumeLayout(true);
    }

    private Control BaslikOlustur()
    {
        var basliklar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.ArkaPlan,
            Margin = new Padding(0, 0, 0, 8)
        };
        basliklar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var baslik = Tema.Etiket("AYARLAR", Tema.Metin, Tema.Baslik);
        var alt = Tema.Etiket(
            "Ethernet UDP/TCP, seri port, motor eşleme, güvenlik limitleri ve test profili",
            Tema.SolukMetin,
            Tema.Kucuk);
        baslik.Dock = DockStyle.Fill;
        alt.Dock = DockStyle.Fill;
        basliklar.Controls.Add(baslik, 0, 0);
        basliklar.Controls.Add(alt, 0, 1);
        return basliklar;
    }

    private Control AltSatirOlustur()
    {
        var alt = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _hataEtiketi.Dock = DockStyle.Fill;
        _hataEtiketi.AutoEllipsis = true;
        _hataEtiketi.Margin = new Padding(0, 8, 12, 8);
        alt.Controls.Add(_hataEtiketi, 0, 0);

        var kaydet = OzelButon.Birincil("KAYDET");
        kaydet.Dock = DockStyle.Fill;
        kaydet.Margin = new Padding(0, 8, 8, 8);
        kaydet.Click += (_, _) => KaydetTiklandi();
        alt.Controls.Add(kaydet, 1, 0);

        var iptal = OzelButon.Ikincil("İPTAL");
        iptal.Dock = DockStyle.Fill;
        iptal.Margin = new Padding(0, 8, 0, 8);
        iptal.Click += (_, _) => DialogResult = DialogResult.Cancel;
        alt.Controls.Add(iptal, 2, 0);

        CancelButton = iptal;
        return alt;
    }

    private static KartPaneli Kart(string baslik, int yukseklik, Control icerik)
    {
        var kart = new KartPaneli
        {
            Height = yukseklik,
            Width = 780,
            Padding = new Padding(16, 12, 16, 12),
            Margin = Padding.Empty,
            KoseYaricapi = 4
        };

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var bas = Tema.Etiket(baslik, Tema.Metin, Tema.KartBasligi);
        bas.Dock = DockStyle.Fill;
        kok.Controls.Add(bas, 0, 0);

        icerik.Dock = DockStyle.Fill;
        kok.Controls.Add(icerik, 0, 1);
        kart.Controls.Add(kok);
        return kart;
    }

    private Control BaglantiIzgarasi()
    {
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var izgara = CiftIzgara(5);
        Alan(izgara, 0, 0, "Bağlantı türü", _baglantiTuru);
        Alan(izgara, 0, 2, "Komut yöntemi", _komutYontemi);
        Alan(izgara, 1, 0, "IP / Alan adı", _ipAdresi);
        Alan(izgara, 1, 2, "UDP hedef portu", _udpPort);
        Alan(izgara, 2, 0, "UDP yerel portu", _udpYerelPort);
        Alan(izgara, 2, 2, "TCP portu", _tcpPort);
        Alan(izgara, 3, 0, "COM portu", _comPort);
        Alan(izgara, 3, 2, "Baud hızı", _baudRate);
        Alan(izgara, 4, 0, "Hedef sistem (0=Oto)", _hedefSistem);
        Alan(izgara, 4, 2, "Hedef bileşen (0=Oto)", _hedefBilesen);
        kok.Controls.Add(izgara, 0, 0);

        var agSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = new Padding(0, 6, 0, 0)
        };
        agSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        agSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152));
        agSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
        agSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _agBilgiEtiketi.Dock = DockStyle.Fill;
        _agBilgiEtiketi.AutoEllipsis = true;
        _agBilgiEtiketi.Margin = new Padding(0, 4, 10, 4);
        agSatiri.Controls.Add(_agBilgiEtiketi, 0, 0);

        _otomatikDinleButonu.Dock = DockStyle.Fill;
        _otomatikDinleButonu.Font = Tema.Mini;
        _otomatikDinleButonu.Margin = new Padding(0, 4, 8, 4);
        _otomatikDinleButonu.Click += (_, _) =>
        {
            _baglantiTuru.SelectedIndex = 0;
            _ipAdresi.Text = "0.0.0.0";
            _agBilgiEtiketi.ForeColor = Tema.Metin;
            _agBilgiEtiketi.Text = "UDP otomatik dinleme seçildi (0.0.0.0). ROV bağlandığında IP otomatik algılanır.";
        };
        agSatiri.Controls.Add(_otomatikDinleButonu, 1, 0);

        _agTestButonu.Dock = DockStyle.Fill;
        _agTestButonu.Font = Tema.Mini;
        _agTestButonu.Margin = new Padding(0, 4, 0, 4);
        _agTestButonu.Click += async (_, _) => await AgTestiTiklandiAsync();
        agSatiri.Controls.Add(_agTestButonu, 2, 0);

        kok.Controls.Add(agSatiri, 0, 1);
        return kok;
    }

    private Control MotorIzgarasi()
    {
        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 3,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var basliklar = new[] { string.Empty, "Ad", "MAVLink No", "RC Kanal", "ESC İnd.", "Akt. İnd." };
        for (var sutun = 0; sutun < basliklar.Length; sutun++)
        {
            var baslik = Tema.Etiket(
                basliklar[sutun],
                Tema.SolukMetin,
                Tema.Mini,
                sutun == 0 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter);
            baslik.Dock = DockStyle.Fill;
            baslik.Margin = new Padding(sutun == 0 ? 0 : 4, 0, sutun == 0 ? 8 : 4, 0);
            izgara.Controls.Add(baslik, sutun, 0);
        }

        for (var i = 0; i < 2; i++)
        {
            var motor = _ayarlar.Motorlar.First(m => m.MotorNo == i + 1);
            var etiket = Tema.Etiket($"Motor {i + 1}", Tema.Metin, Tema.Kucuk);
            etiket.Dock = DockStyle.Fill;
            izgara.Controls.Add(etiket, 0, i + 1);

            _motorAdlari[i] = MetinKutusu(motor.Ad);
            _mavlinkMotorNo[i] = Sayi(1, 255, motor.MavlinkMotorNo);
            _rcKanal[i] = Sayi(1, 8, motor.RcKanal);
            _escIndex[i] = Sayi(0, 60, motor.EscIndex);
            _aktuatorIndex[i] = Sayi(0, 31, motor.AktuatorIndex);

            var girdiler = new Control[]
            {
                _motorAdlari[i], _mavlinkMotorNo[i], _rcKanal[i], _escIndex[i], _aktuatorIndex[i]
            };
            for (var sutun = 0; sutun < girdiler.Length; sutun++)
            {
                girdiler[sutun].Margin = new Padding(sutun == 0 ? 0 : 4, 4, sutun == girdiler.Length - 1 ? 0 : 4, 4);
                izgara.Controls.Add(girdiler[sutun], sutun + 1, i + 1);
            }
        }

        return izgara;
    }

    private Control GuvenlikIzgarasi()
    {
        var izgara = CiftIzgara(7);
        Alan(izgara, 0, 0, "Rampa hızı (%/sn)", _rampa);
        Alan(izgara, 0, 2, "Komut gönderim (Hz)", _komutHz);
        Alan(izgara, 1, 0, "PWM nötr (µs)", _pwmNotr);
        Alan(izgara, 1, 2, "PWM aralığı (µs)", _pwmAralik);
        Alan(izgara, 2, 0, "Maks akım (A)", _maksAkim);
        Alan(izgara, 2, 2, "Min voltaj (V)", _minVoltaj);
        Alan(izgara, 3, 0, "Maks voltaj (V)", _maksVoltaj);
        Alan(izgara, 3, 2, "Failsafe komut (ms)", _failsafeMs);
        Alan(izgara, 4, 0, "Heartbeat aşımı (ms)", _heartbeatMs);
        Alan(izgara, 4, 2, "Aktif telemetri (ms)", _aktifTelemetriMs);
        Alan(izgara, 5, 0, "Acil durdurma kilidi (sn)", _kilitSaniye);
        Alan(izgara, 5, 2, "Limit aşım süresi (ms)", _limitAsimMs);
        Alan(izgara, 6, 0, "Yeniden bağlanma (ms)", _yenidenBaglanmaMs);
        Alan(izgara, 6, 2, "Kontrol döngüsü (ms)", _kontrolDongusuMs);
        return izgara;
    }

    private Control OtomatikIzgarasi()
    {
        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _adimlar.Margin = new Padding(0, 2, 0, 6);
        izgara.Controls.Add(_adimlar, 0, 0);

        var butonlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114));
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        butonlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var ekle = OzelButon.Ikincil("ADIM EKLE");
        ekle.Dock = DockStyle.Fill;
        ekle.Font = Tema.Kucuk;
        ekle.Margin = new Padding(0, 3, 8, 3);
        ekle.Click += (_, _) =>
        {
            _adimlar.Rows.Add(0.0, 2000);
            _adimlar.CurrentCell = _adimlar.Rows[^1].Cells[0];
            _adimlar.BeginEdit(true);
        };
        butonlar.Controls.Add(ekle, 0, 0);

        var sil = OzelButon.Ikincil("SEÇİLİYİ SİL");
        sil.Dock = DockStyle.Fill;
        sil.Font = Tema.Kucuk;
        sil.Margin = new Padding(0, 3, 8, 3);
        sil.Click += (_, _) => SeciliAdimiSil();
        butonlar.Controls.Add(sil, 1, 0);

        var bilgi = Tema.Etiket(
            "Pozitif ileri, negatif geri itiş (%). Yön değişiminde nötr (0%) bekleme önerilir.",
            Tema.SolukMetin,
            Tema.Mini);
        bilgi.Dock = DockStyle.Fill;
        bilgi.AutoEllipsis = true;
        bilgi.Margin = new Padding(6, 3, 0, 3);
        butonlar.Controls.Add(bilgi, 2, 0);
        izgara.Controls.Add(butonlar, 0, 1);

        var sablonSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        sablonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sablonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        sablonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));
        sablonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        sablonSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var sablonEtiket = Tema.Etiket("ROV Şablonları:", Tema.SolukMetin, Tema.Mini);
        sablonEtiket.AutoSize = true;
        sablonEtiket.Margin = new Padding(0, 10, 10, 0);
        sablonSatiri.Controls.Add(sablonEtiket, 0, 0);

        var kuruTezgah = OzelButon.Ikincil("KURU TEZGAH (%20)");
        kuruTezgah.Dock = DockStyle.Fill;
        kuruTezgah.Font = Tema.Mini;
        kuruTezgah.Margin = new Padding(0, 3, 6, 3);
        kuruTezgah.Click += (_, _) => SablonYukle(OtomatikTestAyari.KuruTezgahAdimlari());
        sablonSatiri.Controls.Add(kuruTezgah, 1, 0);

        var standart = OzelButon.Ikincil("STANDART ROV (%30)");
        standart.Dock = DockStyle.Fill;
        standart.Font = Tema.Mini;
        standart.Margin = new Padding(0, 3, 6, 3);
        standart.Click += (_, _) => SablonYukle(OtomatikTestAyari.VarsayilanAdimlar());
        sablonSatiri.Controls.Add(standart, 2, 0);

        var havuzYuk = OzelButon.Ikincil("HAVUZ YÜK (%75)");
        havuzYuk.Dock = DockStyle.Fill;
        havuzYuk.Font = Tema.Mini;
        havuzYuk.Margin = new Padding(0, 3, 0, 3);
        havuzYuk.Click += (_, _) => SablonYukle(OtomatikTestAyari.HavuzYukAdimlari());
        sablonSatiri.Controls.Add(havuzYuk, 3, 0);

        izgara.Controls.Add(sablonSatiri, 0, 2);
        return izgara;
    }

    private Control SaglikIzgarasi()
    {
        var izgara = CiftIzgara(3);
        Alan(izgara, 0, 0, "Uyuşma toleransı (%)", _uyusmaToleransi);
        Alan(izgara, 0, 2, "Uyuşma min komut (%)", _uyusmaMinKomut);
        Alan(izgara, 1, 0, "Uyumsuzluk oranı (0-1)", _uyusmaOrani);
        Alan(izgara, 1, 2, "Stall RPM eşiği", _stallRpm);
        Alan(izgara, 2, 0, "Stall süresi (ms)", _stallSuresi);
        return izgara;
    }

    private static TableLayoutPanel CiftIzgara(int satirSayisi)
    {
        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = satirSayisi,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 162));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 162));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var i = 0; i < satirSayisi; i++)
        {
            izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        }

        return izgara;
    }

    private static void Alan(TableLayoutPanel izgara, int satir, int sutun, string etiket, Control girdi)
    {
        var baslik = Tema.Etiket(etiket, Tema.SolukMetin, Tema.Kucuk);
        baslik.Dock = DockStyle.Fill;
        baslik.Margin = new Padding(sutun == 0 ? 0 : 12, 0, 8, 0);
        izgara.Controls.Add(baslik, sutun, satir);

        girdi.Dock = DockStyle.Fill;
        girdi.Margin = new Padding(0, 4, sutun == 0 ? 4 : 0, 4);
        izgara.Controls.Add(girdi, sutun + 1, satir);
    }

    private static ComboBox Secim(params string[] ogeler)
    {
        var kutu = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.Girdi,
            ForeColor = Tema.Metin,
            Font = Tema.Govde,
            IntegralHeight = false,
            Margin = new Padding(0, 4, 0, 4)
        };
        kutu.Items.AddRange(ogeler);
        kutu.SelectedIndex = 0;
        return kutu;
    }

    private static TextBox MetinKutusu(string metin)
    {
        return new TextBox
        {
            Text = metin,
            Dock = DockStyle.Fill,
            BackColor = Tema.Girdi,
            ForeColor = Tema.Metin,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Tema.Govde,
            Margin = new Padding(0, 4, 0, 4)
        };
    }

    private static NumericUpDown Sayi(
        decimal enAz,
        decimal enCok,
        decimal deger,
        int ondalik = 0,
        decimal adim = 1)
    {
        return new NumericUpDown
        {
            DecimalPlaces = ondalik,
            Minimum = enAz,
            Maximum = enCok,
            Increment = adim,
            Value = Math.Clamp(deger, enAz, enCok),
            Dock = DockStyle.Fill,
            BackColor = Tema.Girdi,
            ForeColor = Tema.Metin,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Tema.Govde,
            TextAlign = HorizontalAlignment.Right,
            Margin = new Padding(0, 4, 0, 4)
        };
    }

    private static DataGridView AdimTablosuOlustur()
    {
        var tablo = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Tema.Girdi,
            BorderStyle = BorderStyle.FixedSingle,
            GridColor = Tema.Kenarlik,
            Font = Tema.Govde,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 26,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        };
        tablo.DefaultCellStyle.BackColor = Tema.Girdi;
        tablo.DefaultCellStyle.ForeColor = Tema.Metin;
        tablo.DefaultCellStyle.SelectionBackColor = Tema.Metin;
        tablo.DefaultCellStyle.SelectionForeColor = Tema.ArkaPlan;
        tablo.ColumnHeadersDefaultCellStyle.BackColor = Tema.PanelAcik;
        tablo.ColumnHeadersDefaultCellStyle.ForeColor = Tema.SolukMetin;
        tablo.ColumnHeadersDefaultCellStyle.Font = Tema.Mini;
        tablo.RowTemplate.Height = 24;

        tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Hedef (%)",
            ValueType = typeof(double)
        });
        tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Süre (ms)",
            ValueType = typeof(int)
        });
        tablo.CellParsing += AdimHucreAyristir;
        return tablo;
    }

    private static void AdimHucreAyristir(object? sender, DataGridViewCellParsingEventArgs e)
    {
        if (e.Value is not string metin || string.IsNullOrWhiteSpace(metin))
        {
            return;
        }

        if (e.ColumnIndex == 0 && MetinDoubleCoz(metin, out var hedef))
        {
            e.Value = hedef;
            e.ParsingApplied = true;
        }
        else if (e.ColumnIndex == 1 && MetinTamSayiCoz(metin, out var sure))
        {
            e.Value = sure;
            e.ParsingApplied = true;
        }
    }

    private static bool HucreDoubleCoz(object? hucre, out double deger)
    {
        deger = 0;
        if (hucre is null)
        {
            return false;
        }

        if (hucre is string metin)
        {
            return MetinDoubleCoz(metin, out deger);
        }

        if (hucre is IConvertible && hucre is not bool && hucre is not char && hucre is not DateTime)
        {
            try
            {
                deger = Convert.ToDouble(hucre, CultureInfo.InvariantCulture);
                if (double.IsFinite(deger))
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
            {
            }

            deger = 0;
            return false;
        }

        return MetinDoubleCoz(Convert.ToString(hucre, CultureInfo.CurrentCulture), out deger);
    }

    private static bool HucreTamSayiCoz(object? hucre, out int deger)
    {
        deger = 0;
        if (hucre is int tamSayi)
        {
            deger = tamSayi;
            return true;
        }

        if (!HucreDoubleCoz(hucre, out var sayi) ||
            !double.IsFinite(sayi) ||
            sayi != Math.Truncate(sayi) ||
            sayi < int.MinValue ||
            sayi > int.MaxValue)
        {
            return false;
        }

        deger = (int)sayi;
        return true;
    }

    private static bool MetinDoubleCoz(string? metin, out double deger)
    {
        deger = 0;
        var temiz = metin?.Trim();
        if (string.IsNullOrEmpty(temiz))
        {
            return false;
        }

        bool basarili;
        if (temiz.Contains(','))
        {
            basarili =
                double.TryParse(temiz, NumberStyles.Float, Tr, out deger) ||
                double.TryParse(temiz, NumberStyles.Float, CultureInfo.CurrentCulture, out deger) ||
                double.TryParse(temiz, NumberStyles.Float, CultureInfo.InvariantCulture, out deger);
        }
        else
        {
            basarili =
                double.TryParse(temiz, NumberStyles.Float, CultureInfo.InvariantCulture, out deger) ||
                double.TryParse(temiz, NumberStyles.Float, CultureInfo.CurrentCulture, out deger) ||
                double.TryParse(temiz, NumberStyles.Float, Tr, out deger);
        }

        if (!basarili || !double.IsFinite(deger))
        {
            deger = 0;
            return false;
        }

        return true;
    }

    private static bool MetinTamSayiCoz(string? metin, out int deger)
    {
        deger = 0;
        if (!MetinDoubleCoz(metin, out var sayi) ||
            sayi != Math.Truncate(sayi) ||
            sayi < int.MinValue ||
            sayi > int.MaxValue)
        {
            return false;
        }

        deger = (int)sayi;
        return true;
    }

    private void AdimlariYukle()
    {
        _adimlar.Rows.Clear();
        foreach (var adim in _ayarlar.OtomatikTest.Adimlar)
        {
            _adimlar.Rows.Add(adim.HedefYuzde, adim.SureMs);
        }
    }

    private void SablonYukle(List<TestAdimi> adimlar)
    {
        _ayarlar.OtomatikTest.Adimlar = adimlar;
        AdimlariYukle();
    }

    private void SeciliAdimiSil()
    {
        if (_adimlar.SelectedRows.Count == 0)
        {
            return;
        }

        _adimlar.Rows.RemoveAt(_adimlar.SelectedRows[0].Index);
    }

    private void BaglantiAlanlariniGuncelle()
    {
        var tur = _baglantiTuru.SelectedIndex switch
        {
            1 => BaglantiTuru.Tcp,
            2 => BaglantiTuru.Seri,
            _ => BaglantiTuru.Udp
        };

        _ipAdresi.Enabled = tur is BaglantiTuru.Udp or BaglantiTuru.Tcp;
        _udpPort.Enabled = tur == BaglantiTuru.Udp;
        _udpYerelPort.Enabled = tur == BaglantiTuru.Udp;
        _tcpPort.Enabled = tur == BaglantiTuru.Tcp;
        _comPort.Enabled = tur == BaglantiTuru.Seri;
        _baudRate.Enabled = tur == BaglantiTuru.Seri;
        _otomatikDinleButonu.Enabled = tur == BaglantiTuru.Udp;
    }

    private async Task AgTestiTiklandiAsync()
    {
        _agTestButonu.Enabled = false;
        _agBilgiEtiketi.ForeColor = Tema.Uyari;
        _agBilgiEtiketi.Text = "Ağ bağlantısı kontrol ediliyor…";

        try
        {
            var tur = _baglantiTuru.SelectedIndex switch
            {
                1 => BaglantiTuru.Tcp,
                2 => BaglantiTuru.Seri,
                _ => BaglantiTuru.Udp
            };
            var port = tur == BaglantiTuru.Tcp ? (int)_tcpPort.Value : (int)_udpPort.Value;
            var sonuc = await AgYardimcisi.BaglantiTestiYapAsync(
                tur,
                _ipAdresi.Text.Trim(),
                port,
                (int)_udpYerelPort.Value);

            if (!IsDisposed)
            {
                _agBilgiEtiketi.ForeColor = sonuc.Basarili ? Tema.Metin : Tema.Uyari;
                _agBilgiEtiketi.Text = sonuc.Mesaj;
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                _agTestButonu.Enabled = true;
            }
        }
    }

    private static string YerelAgMetni()
    {
        var aglar = AgYardimcisi.YerelAgArayuzleri();
        if (aglar.Count == 0)
        {
            return "Etkin ağ arayüzü bulunamadı (Ethernet kablosunu kontrol edin).";
        }

        var ilk = aglar[0];
        return $"Yerel {ilk.Tur}: {ilk.IpAdresi} ({ilk.Ad})";
    }

    private void KartlariYerlestir()
    {
        var genislik = Math.Max(
            620,
            _kaydirma.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6);
        var y = 0;
        foreach (var kart in _kartlar)
        {
            kart.Width = genislik;
            kart.Location = new Point(0, y);
            y += kart.Height + 12;
        }

        _icerik.Size = new Size(genislik, y);
    }

    private void KaydetTiklandi()
    {
        if (!KontrollerdenOku())
        {
            return;
        }

        var hatalar = _ayarlar.Dogrula();
        if (hatalar.Count > 0)
        {
            _hataEtiketi.Text = $"Kaydedilemedi: {hatalar.Count} doğrulama hatası";
            MessageBox.Show(
                this,
                string.Join(Environment.NewLine, hatalar),
                "Ayarlar geçersiz",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _ayarlar.NormalizeEt();
        Sonuc = _ayarlar;
        DialogResult = DialogResult.OK;
        Close();
    }

    private bool KontrollerdenOku()
    {
        _ayarlar.BaglantiTuru = _baglantiTuru.SelectedIndex switch
        {
            1 => BaglantiTuru.Tcp,
            2 => BaglantiTuru.Seri,
            _ => BaglantiTuru.Udp
        };
        _ayarlar.KomutYontemi = _komutYontemi.SelectedIndex switch
        {
            1 => KomutYontemi.DoMotorTestPwm,
            2 => KomutYontemi.RcKanallari,
            _ => KomutYontemi.DoMotorTest
        };
        _ayarlar.IpAdresi = _ipAdresi.Text.Trim();
        _ayarlar.UdpPort = (int)_udpPort.Value;
        _ayarlar.UdpYerelPort = (int)_udpYerelPort.Value;
        _ayarlar.TcpPort = (int)_tcpPort.Value;
        _ayarlar.ComPort = _comPort.Text.Trim();
        _ayarlar.BaudRate = (int)_baudRate.Value;
        _ayarlar.HedefSistem = (int)_hedefSistem.Value;
        _ayarlar.HedefBilesen = (int)_hedefBilesen.Value;

        for (var i = 0; i < 2; i++)
        {
            var motor = _ayarlar.Motorlar.First(m => m.MotorNo == i + 1);
            motor.Ad = _motorAdlari[i].Text.Trim();
            motor.MavlinkMotorNo = (int)_mavlinkMotorNo[i].Value;
            motor.RcKanal = (int)_rcKanal[i].Value;
            motor.EscIndex = (int)_escIndex[i].Value;
            motor.AktuatorIndex = (int)_aktuatorIndex[i].Value;
        }

        _ayarlar.RampaHiziYuzdeSaniye = (double)_rampa.Value;
        _ayarlar.KomutGonderimHz = (int)_komutHz.Value;
        _ayarlar.PwmNotrUs = (int)_pwmNotr.Value;
        _ayarlar.PwmAralikUs = (int)_pwmAralik.Value;
        _ayarlar.MaksAkimA = (double)_maksAkim.Value;
        _ayarlar.MinVoltajV = (double)_minVoltaj.Value;
        _ayarlar.MaksVoltajV = (double)_maksVoltaj.Value;
        _ayarlar.FailsafeKomutMs = (int)_failsafeMs.Value;
        _ayarlar.HeartbeatZamanAsimiMs = (int)_heartbeatMs.Value;
        _ayarlar.AktifTelemetriZamanAsimiMs = (int)_aktifTelemetriMs.Value;
        _ayarlar.DurdurmaKilitSaniye = (int)_kilitSaniye.Value;
        _ayarlar.LimitAsimSuresiMs = (int)_limitAsimMs.Value;
        _ayarlar.YenidenBaglanmaAraligiMs = (int)_yenidenBaglanmaMs.Value;
        _ayarlar.KontrolDongusuZamanAsimiMs = (int)_kontrolDongusuMs.Value;

        _ayarlar.Saglik.UyusmaToleransiYuzde = (double)_uyusmaToleransi.Value;
        _ayarlar.Saglik.UyusmaMinKomutYuzde = (double)_uyusmaMinKomut.Value;
        _ayarlar.Saglik.UyusmaBasarisizlikOrani = (double)_uyusmaOrani.Value;
        _ayarlar.Saglik.StallRpmEsigi = (double)_stallRpm.Value;
        _ayarlar.Saglik.StallSuresiMs = (int)_stallSuresi.Value;

        var adimlar = new List<TestAdimi>();
        foreach (DataGridViewRow satir in _adimlar.Rows)
        {
            if (satir.IsNewRow)
            {
                continue;
            }

            var hedefHucre = satir.Cells[0].Value;
            var sureHucre = satir.Cells[1].Value;
            if (hedefHucre is null && sureHucre is null)
            {
                continue;
            }

            if (!HucreDoubleCoz(hedefHucre, out var hedef) ||
                !HucreTamSayiCoz(sureHucre, out var sure))
            {
                _hataEtiketi.Text = "Otomatik test tablosunda geçersiz sayı var.";
                MessageBox.Show(
                    this,
                    "Otomatik test adımlarındaki tüm hücreler sayısal olmalıdır.",
                    "Geçersiz adım",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            adimlar.Add(new TestAdimi { HedefYuzde = hedef, SureMs = sure });
        }

        if (adimlar.Count == 0)
        {
            _hataEtiketi.Text = "En az bir otomatik test adımı gerekli.";
            MessageBox.Show(
                this,
                "Otomatik test en az bir adım içermelidir.",
                "Eksik test profili",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        _ayarlar.OtomatikTest.Adimlar = adimlar;
        _hataEtiketi.Text = string.Empty;
        return true;
    }
}
