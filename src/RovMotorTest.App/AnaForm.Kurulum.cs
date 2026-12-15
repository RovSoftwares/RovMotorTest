using RovMotorTest.App.Kontroller;

namespace RovMotorTest.App;

public sealed partial class AnaForm
{
    private Label _durumBasligi = null!;
    private Label _durumAltYazisi = null!;
    private CheckBox _simulasyonKutusu = null!;
    private OzelButon _ayarlarButonu = null!;
    private OzelButon _baglanButonu = null!;
    private OzelButon _acilButonu = null!;
    private MotorPanel _motor1Paneli = null!;
    private MotorPanel _motor2Paneli = null!;
    private ComboBox _simAriza = null!;
    private ComboBox _simMotor = null!;
    private OzelButon _simUygula = null!;
    private YorungeGrafik _grafik = null!;
    private RadioButton _kapsamM1 = null!;
    private RadioButton _kapsamM2 = null!;
    private RadioButton _kapsamIki = null!;
    private OzelButon _testBaslat = null!;
    private OzelButon _testIptal = null!;
    private IlerlemeCubugu _ilerleme = null!;
    private Label _ilerlemeYuzde = null!;
    private Label _adimEtiketi = null!;
    private Label _raporDurumu = null!;
    private Label _profilEtiketi = null!;
    private OzelButon _raporAc = null!;
    private ListView _logListesi = null!;
    private OzelButon _logDisaAktar = null!;
    private Label _logDosyaEtiketi = null!;
    private Label _mesajEtiketi = null!;
    private Label _kilitEtiketi = null!;
    private Label _surumEtiketi = null!;

    private void ArayuzuKur()
    {
        SuspendLayout();

        Text = "ROV Motor Test";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(980, 640);
        Tema.EkranaSigdir(this, 1380, 860);
        BackColor = Tema.ArkaPlan;
        ForeColor = Tema.Metin;
        Font = Tema.Govde;
        DoubleBuffered = true;
        KeyPreview = true;

        _ipucu = new ToolTip
        {
            BackColor = Tema.PanelAcik,
            ForeColor = Tema.Metin,
            AutoPopDelay = 8000
        };

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.ArkaPlan,
            Padding = new Padding(14, 12, 14, 4),
            Margin = Padding.Empty
        };
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

        kok.Controls.Add(UstBilgiOlustur(), 0, 0);
        kok.Controls.Add(IcerikOlustur(), 0, 1);
        kok.Controls.Add(AltBilgiOlustur(), 0, 2);
        Controls.Add(kok);

        _logListesi.Resize += (_, _) => LogKolonlariniAyarla();
        LogKolonlariniAyarla();

        _simulasyonKutusu.Checked = true;
        SimulasyonDegisti();

        Tema.IkonUygula(this);
        Tema.KoyuBaslik(this);
        ResumeLayout(true);
    }

    private Control UstBilgiOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(14, 8, 14, 8),
            KoseYaricapi = 4
        };

        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var basliklar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        basliklar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        var baslik = Tema.Etiket("ROV MOTOR TEST", Tema.Metin, Tema.Baslik);
        var altBaslik = Tema.Etiket(
            "Ethernet / Seri itici sağlık ve yön testi",
            Tema.SolukMetin,
            Tema.AltBaslik);
        baslik.Dock = DockStyle.Fill;
        altBaslik.Dock = DockStyle.Fill;
        basliklar.Controls.Add(baslik, 0, 0);
        basliklar.Controls.Add(altBaslik, 0, 1);
        izgara.Controls.Add(basliklar, 0, 0);

        _durumBasligi = Tema.Etiket(
            "○  BAĞLI DEĞİL",
            Tema.SolukMetin,
            Tema.KartBasligi,
            ContentAlignment.MiddleCenter);
        _durumAltYazisi = Tema.Etiket(
            string.Empty,
            Tema.SolukMetin,
            Tema.Mini,
            ContentAlignment.MiddleCenter);
        _durumBasligi.Dock = DockStyle.Fill;
        _durumAltYazisi.Dock = DockStyle.Fill;
        _durumAltYazisi.AutoEllipsis = true;

        var durumYazilari = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Girdi,
            Margin = Padding.Empty
        };
        durumYazilari.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        durumYazilari.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        durumYazilari.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        durumYazilari.Controls.Add(_durumBasligi, 0, 0);
        durumYazilari.Controls.Add(_durumAltYazisi, 0, 1);

        var durumKarti = new KartPaneli
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Girdi,
            KoseYaricapi = 3,
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(0, 2, 10, 2)
        };
        durumKarti.Controls.Add(durumYazilari);
        izgara.Controls.Add(durumKarti, 1, 0);

        _simulasyonKutusu = new CheckBox
        {
            Text = "SİMÜLASYON",
            Appearance = Appearance.Button,
            TextAlign = ContentAlignment.MiddleCenter,
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.PanelAcik,
            ForeColor = Tema.SolukMetin,
            Font = Tema.Mini,
            Cursor = Cursors.Hand,
            AutoSize = false,
            Size = new Size(112, 36),
            Margin = new Padding(0, 5, 8, 5)
        };
        _simulasyonKutusu.FlatAppearance.BorderSize = 1;
        _simulasyonKutusu.FlatAppearance.BorderColor = Tema.Kenarlik;
        _simulasyonKutusu.FlatAppearance.CheckedBackColor = Tema.Metin;
        _simulasyonKutusu.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 40, 40);
        _simulasyonKutusu.CheckedChanged += (_, _) => SimulasyonDegisti();
        _ipucu.SetToolTip(_simulasyonKutusu, "Donanım olmadan simülasyon aracına bağlan");
        izgara.Controls.Add(_simulasyonKutusu, 2, 0);

        _ayarlarButonu = OzelButon.Ikincil("AYARLAR");
        _ayarlarButonu.AutoSize = false;
        _ayarlarButonu.Size = new Size(92, 36);
        _ayarlarButonu.Margin = new Padding(0, 5, 8, 5);
        _ayarlarButonu.Click += (_, _) => AyarlariAc();
        _ipucu.SetToolTip(_ayarlarButonu, "Ethernet / seri bağlantı, güvenlik ve test profili ayarları");
        izgara.Controls.Add(_ayarlarButonu, 3, 0);

        _baglanButonu = OzelButon.Birincil("BAĞLAN");
        _baglanButonu.AutoSize = false;
        _baglanButonu.Size = new Size(128, 36);
        _baglanButonu.Margin = new Padding(0, 5, 8, 5);
        _baglanButonu.Click += (_, _) => BaglanTiklandi();
        _ipucu.SetToolTip(_baglanButonu, "Seçili bağlantıyı aç veya kapat");
        izgara.Controls.Add(_baglanButonu, 4, 0);

        _acilButonu = OzelButon.Tehlike("■ ACİL DURDUR");
        _acilButonu.AutoSize = false;
        _acilButonu.Size = new Size(156, 36);
        _acilButonu.Margin = new Padding(0, 5, 0, 5);
        _acilButonu.Click += (_, _) => AcilDurdurTiklandi();
        _ipucu.SetToolTip(_acilButonu, "Tüm motorları nötre al ve aracı disarm et (Space)");
        izgara.Controls.Add(_acilButonu, 5, 0);

        kart.Controls.Add(izgara);
        return kart;
    }

    private Control IcerikOlustur()
    {
        var icerik = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.ArkaPlan,
            Padding = new Padding(0, 0, 0, 6),
            Margin = Padding.Empty
        };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var sol = SolKolonOlustur();
        sol.Margin = new Padding(0, 0, 10, 0);
        var orta = OrtaKolonOlustur();
        orta.Margin = new Padding(0, 0, 10, 0);
        var sag = SagKolonOlustur();
        sag.Margin = Padding.Empty;

        icerik.Controls.Add(sol, 0, 0);
        icerik.Controls.Add(orta, 1, 0);
        icerik.Controls.Add(sag, 2, 0);
        return icerik;
    }

    private Control SolKolonOlustur()
    {
        var sol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 37.5f));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 37.5f));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

        _motor1Paneli = new MotorPanel(1, MotorAdi(1))
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10)
        };
        _motor2Paneli = new MotorPanel(2, MotorAdi(2))
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10)
        };

        _motor1Paneli.Secildi += (_, _) => MotorSec(_motor1Paneli);
        _motor2Paneli.Secildi += (_, _) => MotorSec(_motor2Paneli);
        _motor1Paneli.IleriTiklandi += (_, _) => MotorHedefDegistir(1, 25);
        _motor2Paneli.IleriTiklandi += (_, _) => MotorHedefDegistir(2, 25);
        _motor1Paneli.GeriTiklandi += (_, _) => MotorHedefDegistir(1, -25);
        _motor2Paneli.GeriTiklandi += (_, _) => MotorHedefDegistir(2, -25);
        _motor1Paneli.NotrTiklandi += (_, _) => MotorlariNotrle();
        _motor2Paneli.NotrTiklandi += (_, _) => MotorlariNotrle();

        sol.Controls.Add(_motor1Paneli, 0, 0);
        sol.Controls.Add(_motor2Paneli, 0, 1);
        sol.Controls.Add(SimulasyonKartiOlustur(), 0, 2);
        return sol;
    }

    private Control SimulasyonKartiOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 10),
            Margin = Padding.Empty,
            KoseYaricapi = 4
        };

        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var baslik = Tema.Etiket("SİMÜLASYON ARIZA TESTİ", Tema.Metin, Tema.KartBasligi);
        baslik.Dock = DockStyle.Fill;
        izgara.Controls.Add(baslik, 0, 0);
        izgara.SetColumnSpan(baslik, 2);

        var arizaEtiket = Tema.Etiket("Arıza", Tema.SolukMetin, Tema.Kucuk);
        arizaEtiket.Dock = DockStyle.Fill;
        izgara.Controls.Add(arizaEtiket, 0, 1);

        _simAriza = Kombobox(
            "Yok",
            "Stall (tıkanma)",
            "Akım aşımı",
            "Telemetri yok",
            "Düşük voltaj",
            "Ters dönüş yönü");
        izgara.Controls.Add(_simAriza, 1, 1);

        var motorEtiket = Tema.Etiket("Motor", Tema.SolukMetin, Tema.Kucuk);
        motorEtiket.Dock = DockStyle.Fill;
        izgara.Controls.Add(motorEtiket, 0, 2);

        _simMotor = Kombobox("Her iki motor", "Motor 1", "Motor 2");
        izgara.Controls.Add(_simMotor, 1, 2);

        _simUygula = OzelButon.Ikincil("ARIZAYI UYGULA");
        _simUygula.Dock = DockStyle.Fill;
        _simUygula.Height = 28;
        _simUygula.Font = Tema.Kucuk;
        _simUygula.Margin = new Padding(0, 3, 0, 0);
        _simUygula.Click += (_, _) => SimArizaUygulaTiklandi();
        izgara.Controls.Add(_simUygula, 0, 3);
        izgara.SetColumnSpan(_simUygula, 2);

        kart.Controls.Add(izgara);
        return kart;
    }

    private Control OrtaKolonOlustur()
    {
        var orta = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        orta.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        orta.RowStyles.Add(new RowStyle(SizeType.Absolute, 214));

        var grafikKarti = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(4),
            Margin = new Padding(0, 0, 0, 10),
            KoseYaricapi = 4
        };
        _grafik = new YorungeGrafik
        {
            Dock = DockStyle.Fill
        };
        grafikKarti.Controls.Add(_grafik);

        orta.Controls.Add(grafikKarti, 0, 0);
        orta.Controls.Add(OtomatikKartOlustur(), 0, 1);
        return orta;
    }

    private Control OtomatikKartOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 10),
            Margin = Padding.Empty,
            KoseYaricapi = 4
        };

        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var baslikSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        baslikSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var baslik = Tema.Etiket("OTOMATİK ROV TESTİ", Tema.Metin, Tema.KartBasligi);
        baslik.Dock = DockStyle.Fill;
        _profilEtiketi = Tema.Etiket("—", Tema.SolukMetin, Tema.Mini, ContentAlignment.MiddleRight);
        _profilEtiketi.Dock = DockStyle.Fill;
        baslikSatiri.Controls.Add(baslik, 0, 0);
        baslikSatiri.Controls.Add(_profilEtiketi, 1, 0);
        izgara.Controls.Add(baslikSatiri, 0, 0);

        var kapsamSatiri = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Tema.Panel,
            Margin = Padding.Empty,
            Padding = new Padding(0, 2, 0, 0)
        };
        var kapsamEtiketi = Tema.Etiket("Kapsam:", Tema.SolukMetin, Tema.Kucuk);
        kapsamEtiketi.AutoSize = true;
        kapsamEtiketi.Margin = new Padding(0, 7, 10, 0);
        kapsamSatiri.Controls.Add(kapsamEtiketi);

        _kapsamM1 = KapsamSecenegi("Motor 1");
        _kapsamM2 = KapsamSecenegi("Motor 2");
        _kapsamIki = KapsamSecenegi("İki motor");
        _kapsamIki.Checked = true;
        kapsamSatiri.Controls.Add(_kapsamM1);
        kapsamSatiri.Controls.Add(_kapsamM2);
        kapsamSatiri.Controls.Add(_kapsamIki);
        izgara.Controls.Add(kapsamSatiri, 0, 1);

        var butonSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        butonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        butonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        butonSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        butonSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _testBaslat = OzelButon.Birincil("TESTİ BAŞLAT");
        _testBaslat.Dock = DockStyle.Fill;
        _testBaslat.Margin = new Padding(0, 3, 6, 3);
        _testBaslat.Click += (_, _) => TestBaslatTiklandi();
        _ipucu.SetToolTip(_testBaslat, "Seçili kapsam için otomatik testi başlat");
        butonSatiri.Controls.Add(_testBaslat, 0, 0);

        _testIptal = OzelButon.Ikincil("TESTİ DURDUR");
        _testIptal.Dock = DockStyle.Fill;
        _testIptal.Margin = new Padding(0, 3, 6, 3);
        _testIptal.Click += (_, _) => TestIptalTiklandi();
        butonSatiri.Controls.Add(_testIptal, 1, 0);

        _raporAc = OzelButon.Ikincil("RAPORU AÇ");
        _raporAc.Dock = DockStyle.Fill;
        _raporAc.Margin = new Padding(0, 3, 0, 3);
        _raporAc.Click += (_, _) => RaporAcTiklandi();
        butonSatiri.Controls.Add(_raporAc, 2, 0);

        izgara.Controls.Add(butonSatiri, 0, 2);

        var ilerlemeSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        ilerlemeSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ilerlemeSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ilerlemeSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        ilerlemeSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var ilerlemeEtiketi = Tema.Etiket("İlerleme", Tema.SolukMetin, Tema.Kucuk);
        ilerlemeEtiketi.AutoSize = true;
        ilerlemeEtiketi.Margin = new Padding(0, 7, 10, 0);
        ilerlemeSatiri.Controls.Add(ilerlemeEtiketi, 0, 0);

        _ilerleme = new IlerlemeCubugu
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 9, 10, 9)
        };
        ilerlemeSatiri.Controls.Add(_ilerleme, 1, 0);

        _ilerlemeYuzde = Tema.Etiket("0%", Tema.Metin, Tema.MonoKucuk, ContentAlignment.MiddleRight);
        _ilerlemeYuzde.Dock = DockStyle.Fill;
        ilerlemeSatiri.Controls.Add(_ilerlemeYuzde, 2, 0);
        izgara.Controls.Add(ilerlemeSatiri, 0, 3);

        var durumSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        durumSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        durumSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        durumSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _adimEtiketi = Tema.Etiket("Test için bağlantı bekleniyor.", Tema.SolukMetin, Tema.Kucuk);
        _adimEtiketi.Dock = DockStyle.Fill;
        _adimEtiketi.AutoEllipsis = true;
        durumSatiri.Controls.Add(_adimEtiketi, 0, 0);

        _raporDurumu = Tema.Etiket("SON TEST: —", Tema.SolukMetin, Tema.Mini, ContentAlignment.MiddleRight);
        _raporDurumu.Dock = DockStyle.Fill;
        durumSatiri.Controls.Add(_raporDurumu, 1, 0);
        izgara.Controls.Add(durumSatiri, 0, 4);

        kart.Controls.Add(izgara);
        return kart;
    }

    private Control SagKolonOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 10),
            Margin = Padding.Empty,
            KoseYaricapi = 4
        };

        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var basliklar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        basliklar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        basliklar.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        var baslik = Tema.Etiket("OLAY GÜNLÜĞÜ", Tema.Metin, Tema.KartBasligi);
        var alt = Tema.Etiket(
            "Komut ve telemetri kayıtları CSV dosyasına yazılır.",
            Tema.SolukMetin,
            Tema.Mini);
        baslik.Dock = DockStyle.Fill;
        alt.Dock = DockStyle.Fill;
        basliklar.Controls.Add(baslik, 0, 0);
        basliklar.Controls.Add(alt, 0, 1);
        izgara.Controls.Add(basliklar, 0, 0);

        var logCercrevesi = new KartPaneli
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Girdi,
            KenarRengi = Tema.Kenarlik,
            KoseYaricapi = 2,
            Padding = new Padding(1),
            Margin = new Padding(0, 4, 0, 4)
        };

        _logListesi = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            GridLines = false,
            BorderStyle = BorderStyle.None,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BackColor = Tema.Girdi,
            ForeColor = Tema.Metin,
            Font = Tema.MonoKucuk,
            UseCompatibleStateImageBehavior = false,
            Margin = Padding.Empty
        };
        _logListesi.Columns.Add("SAAT", 68);
        _logListesi.Columns.Add("SEVİYE", 62);
        _logListesi.Columns.Add("MESAJ", 240);
        _logListesi.OwnerDraw = true;
        _logListesi.DrawColumnHeader += LogKolonBasligiCiz;
        _logListesi.DrawItem += LogSatirArkaPlanCiz;
        _logListesi.DrawSubItem += LogHucreCiz;
        logCercrevesi.Controls.Add(_logListesi);
        izgara.Controls.Add(logCercrevesi, 0, 1);

        var altSatir = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        altSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altSatir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        altSatir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _logDosyaEtiketi = Tema.Etiket("—", Tema.SolukMetin, Tema.Mini);
        _logDosyaEtiketi.Dock = DockStyle.Fill;
        _logDosyaEtiketi.AutoEllipsis = true;
        _logDosyaEtiketi.Margin = new Padding(0, 2, 8, 2);
        altSatir.Controls.Add(_logDosyaEtiketi, 0, 0);

        _logDisaAktar = OzelButon.Ikincil("DIŞA AKTAR");
        _logDisaAktar.AutoSize = false;
        _logDisaAktar.Size = new Size(104, 28);
        _logDisaAktar.Font = Tema.Kucuk;
        _logDisaAktar.Margin = new Padding(0, 3, 0, 3);
        _logDisaAktar.Click += (_, _) => LogDisaAktarTiklandi();
        _ipucu.SetToolTip(_logDisaAktar, "Geçerli CSV log dosyasını başka bir konuma kopyala");
        altSatir.Controls.Add(_logDisaAktar, 1, 0);

        izgara.Controls.Add(altSatir, 0, 2);
        kart.Controls.Add(izgara);
        return kart;
    }

    private Control AltBilgiOlustur()
    {
        var alt = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var kisayollar = Tema.Etiket(
            "SPACE: Acil Durdur  •  1/2: Motor  •  W/S: ±%10  •  N: Nötr",
            Tema.SolukMetin,
            Tema.Mini);
        kisayollar.AutoSize = true;
        kisayollar.Margin = new Padding(0, 3, 16, 0);
        alt.Controls.Add(kisayollar, 0, 0);

        _mesajEtiketi = Tema.Etiket(string.Empty, Tema.Metin, Tema.Kucuk);
        _mesajEtiketi.Dock = DockStyle.Fill;
        _mesajEtiketi.AutoEllipsis = true;
        _mesajEtiketi.Margin = new Padding(0, 1, 12, 0);
        alt.Controls.Add(_mesajEtiketi, 1, 0);

        _kilitEtiketi = Tema.Etiket(string.Empty, Tema.Metin, Tema.Mini, ContentAlignment.MiddleRight);
        _kilitEtiketi.AutoSize = true;
        _kilitEtiketi.Visible = false;
        _kilitEtiketi.Margin = new Padding(0, 3, 14, 0);
        alt.Controls.Add(_kilitEtiketi, 2, 0);

        _surumEtiketi = Tema.Etiket("v1.1", Tema.SolukMetin, Tema.Mini, ContentAlignment.MiddleRight);
        _surumEtiketi.AutoSize = true;
        _surumEtiketi.Margin = new Padding(0, 3, 0, 0);
        alt.Controls.Add(_surumEtiketi, 3, 0);

        return alt;
    }

    private static RadioButton KapsamSecenegi(string metin)
    {
        return new RadioButton
        {
            Text = metin,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Font = Tema.Govde,
            ForeColor = Tema.Metin,
            BackColor = Tema.Panel,
            Margin = new Padding(0, 4, 14, 0),
            Cursor = Cursors.Hand
        };
    }

    private static ComboBox Kombobox(params string[] ogeler)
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
            Margin = new Padding(0, 2, 0, 2)
        };
        kutu.Items.AddRange(ogeler);
        kutu.SelectedIndex = 0;
        return kutu;
    }

    private static void LogKolonBasligiCiz(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        var baslik = e.Bounds;
        if (sender is ListView liste && e.ColumnIndex == liste.Columns.Count - 1)
        {
            baslik.Width = Math.Max(0, liste.ClientSize.Width - e.Bounds.X);
        }

        using var firca = new SolidBrush(Tema.PanelAcik);
        e.Graphics.FillRectangle(firca, baslik);
        using var kalem = new Pen(Tema.Kenarlik);
        e.Graphics.DrawLine(
            kalem,
            e.Bounds.Left,
            e.Bounds.Bottom - 1,
            baslik.Right,
            e.Bounds.Bottom - 1);

        var alan = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            e.Header?.Text ?? string.Empty,
            Tema.Mini,
            alan,
            Tema.SolukMetin,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static void LogSatirArkaPlanCiz(object? sender, DrawListViewItemEventArgs e)
    {
        var secili = e.Item?.Selected == true;
        using var firca = new SolidBrush(secili ? Tema.Metin : Tema.Girdi);
        e.Graphics.FillRectangle(firca, e.Bounds);
    }

    private static void LogHucreCiz(object? sender, DrawListViewSubItemEventArgs e)
    {
        var renk = e.Item?.Selected == true
            ? Tema.ArkaPlan
            : e.Item?.ForeColor ?? Tema.Metin;
        var alan = new Rectangle(
            e.Bounds.X + 6,
            e.Bounds.Y,
            Math.Max(0, e.Bounds.Width - 10),
            e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            e.SubItem?.Text ?? string.Empty,
            Tema.MonoKucuk,
            alan,
            renk,
            TextFormatFlags.Left |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix);
    }

    private void LogKolonlariniAyarla()
    {
        if (_logListesi is null || _logListesi.Columns.Count < 3)
        {
            return;
        }

        var genislik = _logListesi.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4;
        _logListesi.Columns[0].Width = 68;
        _logListesi.Columns[1].Width = 62;
        _logListesi.Columns[2].Width = Math.Max(140, genislik - 134);
    }
}
