using System.Globalization;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.App.Kontroller;

public sealed class MotorPanel : KartPaneli
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly int _motorNo;
    private readonly Color _renk;
    private readonly Label _adEtiketi;
    private readonly Label _durumEtiketi;
    private readonly Label _yuzdeEtiketi;
    private readonly Label _hedefEtiketi;
    private readonly Label _yonEtiketi;
    private readonly CubukGostergesi _cubuk;
    private readonly OzelButon _geriButonu;
    private readonly OzelButon _notrButonu;
    private readonly OzelButon _ileriButonu;
    private readonly Label _pwmDegeri;
    private readonly Label _rpmDegeri;
    private readonly Label _akimDegeri;
    private readonly Label _voltajDegeri;
    private bool _secili;

    public MotorPanel(int motorNo, string motorAdi)
    {
        _motorNo = motorNo;
        _renk = motorNo == 1 ? Tema.Motor1 : Tema.Motor2;

        KoseYaricapi = 4;
        Padding = new Padding(14, 10, 14, 10);

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Panel,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _adEtiketi = new Label
        {
            AutoSize = true,
            Font = Tema.KartBasligi,
            ForeColor = Tema.Metin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(5, 0, 0, 0)
        };
        _durumEtiketi = new Label
        {
            AutoSize = true,
            Font = Tema.Mini,
            ForeColor = Tema.SolukMetin,
            BackColor = Tema.PanelAcik,
            Padding = new Padding(8, 3, 8, 3),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = Padding.Empty
        };

        var nokta = new Label
        {
            Text = motorNo == 1 ? "●" : "○",
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = _renk,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 1, 0, 0)
        };

        var ust = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.Controls.Add(nokta, 0, 0);
        ust.Controls.Add(_adEtiketi, 1, 0);
        ust.Controls.Add(_durumEtiketi, 2, 0);
        kok.Controls.Add(ust, 0, 0);

        _yuzdeEtiketi = new Label
        {
            Dock = DockStyle.Fill,
            Text = "0%",
            Font = Tema.Yuzde,
            ForeColor = _renk,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        _hedefEtiketi = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Hedef 0%",
            Font = Tema.Kucuk,
            ForeColor = Tema.SolukMetin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(2, 0, 0, 0)
        };

        var yuzdeKutusu = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        yuzdeKutusu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        yuzdeKutusu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yuzdeKutusu.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        yuzdeKutusu.Controls.Add(_yuzdeEtiketi, 0, 0);
        yuzdeKutusu.Controls.Add(_hedefEtiketi, 0, 1);

        _yonEtiketi = new Label
        {
            Dock = DockStyle.Fill,
            Text = "■",
            Font = new Font("Segoe UI", 18f),
            ForeColor = Tema.SolukMetin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = Padding.Empty
        };

        var buyukSatir = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        buyukSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buyukSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38));
        buyukSatir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        buyukSatir.Controls.Add(yuzdeKutusu, 0, 0);
        buyukSatir.Controls.Add(_yonEtiketi, 1, 0);
        kok.Controls.Add(buyukSatir, 0, 1);

        _cubuk = new CubukGostergesi
        {
            Dock = DockStyle.Fill,
            Renk = _renk,
            Margin = Padding.Empty
        };
        kok.Controls.Add(_cubuk, 0, 2);

        _geriButonu = Buton("GERİ −25");
        _notrButonu = Buton("NÖTR");
        _ileriButonu = Buton("İLERİ +25");

        var butonlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = new Padding(0, 3, 0, 3)
        };
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        butonlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        butonlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _geriButonu.Dock = DockStyle.Fill;
        _geriButonu.Margin = new Padding(0, 0, 5, 0);
        _notrButonu.Dock = DockStyle.Fill;
        _notrButonu.Margin = new Padding(2, 0, 3, 0);
        _ileriButonu.Dock = DockStyle.Fill;
        _ileriButonu.Margin = new Padding(5, 0, 0, 0);
        butonlar.Controls.Add(_geriButonu, 0, 0);
        butonlar.Controls.Add(_notrButonu, 1, 0);
        butonlar.Controls.Add(_ileriButonu, 2, 0);
        kok.Controls.Add(butonlar, 0, 3);

        var telemetri = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = new Padding(0, 4, 0, 0)
        };
        for (var i = 0; i < 4; i++)
        {
            telemetri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }
        telemetri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        telemetri.Controls.Add(Hucre("PWM (µs)", out _pwmDegeri, 0), 0, 0);
        telemetri.Controls.Add(Hucre("RPM", out _rpmDegeri, 1), 1, 0);
        telemetri.Controls.Add(Hucre("AKIM (A)", out _akimDegeri, 2), 2, 0);
        telemetri.Controls.Add(Hucre("VOLTAJ (V)", out _voltajDegeri, 3), 3, 0);
        kok.Controls.Add(telemetri, 0, 4);

        Controls.Add(kok);
        MotorAdi = motorAdi;

        MouseDown += (_, _) => SecimiBildir();
        foreach (Control kontrol in new Control[]
                 {
                     kok, ust, nokta, _adEtiketi, _yuzdeEtiketi, _hedefEtiketi, _yonEtiketi, _cubuk,
                     yuzdeKutusu, buyukSatir, telemetri
                 })
        {
            kontrol.MouseDown += (_, _) => SecimiBildir();
        }

        _geriButonu.Click += (_, _) =>
        {
            SecimiBildir();
            GeriTiklandi?.Invoke(this, EventArgs.Empty);
        };
        _notrButonu.Click += (_, _) =>
        {
            SecimiBildir();
            NotrTiklandi?.Invoke(this, EventArgs.Empty);
        };
        _ileriButonu.Click += (_, _) =>
        {
            SecimiBildir();
            IleriTiklandi?.Invoke(this, EventArgs.Empty);
        };

        KontrolleriEtkinlestir(false);
        Guncelle(null, null, false);
    }

    public int MotorNo => _motorNo;

    public Color Renk => _renk;

    public string MotorAdi
    {
        set => _adEtiketi.Text = $"MOTOR {_motorNo} • {value.ToUpper(Tr)}";
    }

    public bool Secili
    {
        get => _secili;
        set
        {
            if (_secili == value)
            {
                return;
            }

            _secili = value;
            KenarRengi = value ? Tema.Metin : Tema.Kenarlik;
            KenarKalinligi = value ? 1.8f : 1f;
            Invalidate();
        }
    }

    public event EventHandler? IleriTiklandi;

    public event EventHandler? NotrTiklandi;

    public event EventHandler? GeriTiklandi;

    public event EventHandler? Secildi;

    public void KontrolleriEtkinlestir(bool etkin)
    {
        _geriButonu.Enabled = etkin;
        _notrButonu.Enabled = etkin;
        _ileriButonu.Enabled = etkin;
    }

    public void Guncelle(MotorDurum? durum, MotorTelemetri? telemetri, bool bagli)
    {
        var cikis = durum?.CikisYuzde ?? 0;
        var hedef = durum?.HedefYuzde ?? 0;

        _yuzdeEtiketi.Text = $"{(cikis > 0.05 ? "+" : string.Empty)}{cikis.ToString("0", Tr)}%";
        _hedefEtiketi.Text = $"Hedef {(hedef > 0.05 ? "+" : string.Empty)}{hedef.ToString("0", Tr)}%";
        _cubuk.Hedef = hedef;
        _cubuk.Cikis = cikis;

        if (!bagli)
        {
            _yonEtiketi.Text = "■";
            _yonEtiketi.ForeColor = Tema.SolukMetin;
        }
        else if (cikis > 0.5)
        {
            _yonEtiketi.Text = "▲";
            _yonEtiketi.ForeColor = Tema.Metin;
        }
        else if (cikis < -0.5)
        {
            _yonEtiketi.Text = "▼";
            _yonEtiketi.ForeColor = Tema.Metin;
        }
        else
        {
            _yonEtiketi.Text = "■";
            _yonEtiketi.ForeColor = Tema.SolukMetin;
        }

        var durumMetni = !bagli
            ? "KAPALI"
            : durum?.Aktif == true
                ? "AKTİF"
                : "HAZIR";
        if (_durumEtiketi.Text != durumMetni)
        {
            _durumEtiketi.Text = durumMetni;
            if (!bagli)
            {
                _durumEtiketi.ForeColor = Tema.SolukMetin;
                _durumEtiketi.BackColor = Tema.PanelAcik;
            }
            else if (durum?.Aktif == true)
            {
                _durumEtiketi.ForeColor = Tema.ArkaPlan;
                _durumEtiketi.BackColor = Tema.Metin;
            }
            else
            {
                _durumEtiketi.ForeColor = Tema.Metin;
                _durumEtiketi.BackColor = Tema.PanelAcik;
            }
        }

        TelemetriAyarla(_pwmDegeri, telemetri?.PwmUs, "0");
        TelemetriAyarla(_rpmDegeri, telemetri?.Rpm, "+0;-0;0");
        TelemetriAyarla(_akimDegeri, telemetri?.AkimA, "0.00");
        TelemetriAyarla(_voltajDegeri, telemetri?.VoltajV, "0.0");
    }

    private void SecimiBildir()
    {
        Secildi?.Invoke(this, EventArgs.Empty);
    }

    private static void TelemetriAyarla(Label etiket, double? deger, string bicim)
    {
        var metin = deger?.ToString(bicim, Tr) ?? "—";
        if (etiket.Text == metin)
        {
            return;
        }

        etiket.Text = metin;
        etiket.ForeColor = deger.HasValue ? Tema.Metin : Tema.SolukMetin;
    }

    private static OzelButon Buton(string metin)
    {
        return new OzelButon
        {
            Text = metin,
            Dock = DockStyle.Fill,
            NormalRenk = Tema.PanelAcik,
            HoverRenk = Color.FromArgb(40, 40, 40),
            BasiliRenk = Color.FromArgb(60, 60, 60),
            KenarRengi = Tema.Kenarlik,
            YaziRengi = Tema.Metin,
            Font = Tema.Buton,
            KoseYaricapi = 3
        };
    }

    private static KartPaneli Hucre(string baslik, out Label degerEtiketi, int sutun)
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Girdi,
            KenarRengi = Color.FromArgb(42, 42, 42),
            KoseYaricapi = 2,
            Padding = new Padding(8, 4, 6, 4),
            Margin = new Padding(sutun == 0 ? 0 : 4, 0, sutun == 3 ? 0 : 4, 0)
        };

        var icerik = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Girdi,
            Margin = Padding.Empty
        };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));

        degerEtiketi = new Label
        {
            Dock = DockStyle.Fill,
            Text = "—",
            Font = Tema.Deger,
            ForeColor = Tema.Metin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        var baslikEtiketi = new Label
        {
            Dock = DockStyle.Fill,
            Text = baslik,
            Font = Tema.Mini,
            ForeColor = Tema.SolukMetin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        icerik.Controls.Add(degerEtiketi, 0, 0);
        icerik.Controls.Add(baslikEtiketi, 0, 1);
        kart.Controls.Add(icerik);
        return kart;
    }
}
