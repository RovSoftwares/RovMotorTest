using System.Globalization;
using System.Text;
using RovMotorTest.App.Kontroller;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.App;

public sealed class RaporFormu : Form
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly SaglikRaporu _rapor;
    private Label _bilgiEtiketi = null!;

    public RaporFormu(SaglikRaporu rapor)
    {
        _rapor = rapor;
        Kur();
        Tema.IkonUygula(this);
        Tema.KoyuBaslik(this);
    }

    private void Kur()
    {
        SuspendLayout();

        Text = $"Test Raporu - {(_rapor.Gecti ? "PASS" : "FAIL")}";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Tema.ArkaPlan;
        ForeColor = Tema.Metin;
        Font = Tema.Govde;
        MinimumSize = new Size(640, 500);
        Tema.EkranaSigdir(this, 780, 680);
        Padding = new Padding(16, 12, 16, 12);

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        kok.Controls.Add(BaslikOlustur(), 0, 0);
        kok.Controls.Add(BannerOlustur(), 0, 1);
        kok.Controls.Add(RaporMetniOlustur(), 0, 2);
        kok.Controls.Add(AltSatirOlustur(), 0, 3);

        Controls.Add(kok);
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

        var baslik = Tema.Etiket("TEST RAPORU", Tema.Metin, Tema.Baslik);
        var alt = Tema.Etiket(
            _rapor.Zaman.ToLocalTime().ToString("dd MMM yyyy HH:mm:ss", Tr),
            Tema.SolukMetin,
            Tema.Kucuk);
        baslik.Dock = DockStyle.Fill;
        alt.Dock = DockStyle.Fill;
        basliklar.Controls.Add(baslik, 0, 0);
        basliklar.Controls.Add(alt, 0, 1);
        return basliklar;
    }

    private Control BannerOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Panel,
            KenarRengi = Tema.Metin,
            KenarKalinligi = _rapor.Gecti ? 1.2f : 2.0f,
            KoseYaricapi = 4,
            Padding = new Padding(16, 10, 16, 10),
            Margin = new Padding(0, 0, 0, 10)
        };

        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var rozet = new KartPaneli
        {
            Dock = DockStyle.Fill,
            BackColor = _rapor.Gecti ? Tema.Metin : Tema.ArkaPlan,
            KenarRengi = Tema.Metin,
            KenarKalinligi = 1.6f,
            KoseYaricapi = 3,
            Margin = new Padding(0, 4, 16, 4)
        };
        var durum = new Label
        {
            Text = _rapor.Gecti ? "PASS" : "▲ FAIL",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 20f),
            ForeColor = _rapor.Gecti ? Tema.ArkaPlan : Tema.Metin,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Margin = Padding.Empty
        };
        rozet.Controls.Add(durum);
        izgara.Controls.Add(rozet, 0, 0);

        var yazilar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Panel,
            Margin = Padding.Empty
        };
        yazilar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        yazilar.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        yazilar.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
        yazilar.RowStyles.Add(new RowStyle(SizeType.Percent, 26));

        var ozet = Tema.Etiket(_rapor.Ozet, Tema.Metin, Tema.Deger);
        var motorlar = Tema.Etiket(
            $"Motor sonuçları: {_rapor.Motorlar.Count(m => m.Gecti)}/{_rapor.Motorlar.Count} başarılı"
            + (_rapor.Tamamlandi ? string.Empty : " • test tamamlanmadı"),
            Tema.SolukMetin,
            Tema.Kucuk);
        var ayrinti = Tema.Etiket(
            "Ayrıntılı ölçümler ve nedenler aşağıdaki raporda listelenir.",
            Tema.SolukMetin,
            Tema.Mini);
        ozet.Dock = DockStyle.Fill;
        motorlar.Dock = DockStyle.Fill;
        ayrinti.Dock = DockStyle.Fill;
        yazilar.Controls.Add(ozet, 0, 0);
        yazilar.Controls.Add(motorlar, 0, 1);
        yazilar.Controls.Add(ayrinti, 0, 2);
        izgara.Controls.Add(yazilar, 1, 0);

        kart.Controls.Add(izgara);
        return kart;
    }

    private Control RaporMetniOlustur()
    {
        var kart = new KartPaneli
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 12, 10),
            Margin = new Padding(0, 0, 0, 10),
            KoseYaricapi = 4
        };

        var metin = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Text = _rapor.RaporMetni,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Tema.Girdi,
            ForeColor = Tema.Metin,
            Font = Tema.Mono,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both,
            DetectUrls = false,
            ShortcutsEnabled = true,
            Margin = Padding.Empty
        };
        kart.Controls.Add(metin);
        return kart;
    }

    private Control AltSatirOlustur()
    {
        var alt = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Tema.ArkaPlan,
            Margin = Padding.Empty
        };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _bilgiEtiketi = Tema.Etiket(string.Empty, Tema.SolukMetin, Tema.Kucuk);
        _bilgiEtiketi.Dock = DockStyle.Fill;
        _bilgiEtiketi.AutoEllipsis = true;
        _bilgiEtiketi.Margin = new Padding(0, 8, 12, 8);
        alt.Controls.Add(_bilgiEtiketi, 0, 0);

        var kopyala = OzelButon.Ikincil("KOPYALA");
        kopyala.Dock = DockStyle.Fill;
        kopyala.Margin = new Padding(0, 8, 8, 8);
        kopyala.Click += (_, _) => KopyalaTiklandi();
        alt.Controls.Add(kopyala, 1, 0);

        var kaydet = OzelButon.Birincil("TXT KAYDET");
        kaydet.Dock = DockStyle.Fill;
        kaydet.Margin = new Padding(0, 8, 8, 8);
        kaydet.Click += (_, _) => KaydetTiklandi();
        alt.Controls.Add(kaydet, 2, 0);

        var kapat = OzelButon.Ikincil("KAPAT");
        kapat.Dock = DockStyle.Fill;
        kapat.Margin = new Padding(0, 8, 0, 8);
        kapat.Click += (_, _) => DialogResult = DialogResult.Cancel;
        alt.Controls.Add(kapat, 3, 0);

        CancelButton = kapat;
        return alt;
    }

    private void KopyalaTiklandi()
    {
        try
        {
            Clipboard.SetText(_rapor.RaporMetni);
            _bilgiEtiketi.ForeColor = Tema.Metin;
            _bilgiEtiketi.Text = "Rapor panoya kopyalandı.";
        }
        catch (Exception ex)
        {
            _bilgiEtiketi.ForeColor = Tema.Uyari;
            _bilgiEtiketi.Text = "Kopyalanamadı.";
            MessageBox.Show(
                this,
                $"Rapor panoya kopyalanamadı:\n{ex.Message}",
                "Pano hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void KaydetTiklandi()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Test raporunu kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt|Tüm dosyalar (*.*)|*.*",
            FileName = $"rov_motor_raporu_{_rapor.Zaman.ToLocalTime():yyyyMMdd_HHmmss}.txt",
            DefaultExt = "txt",
            AddExtension = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, _rapor.RaporMetni, new UTF8Encoding(true));
            _bilgiEtiketi.ForeColor = Tema.Metin;
            _bilgiEtiketi.Text = $"Kaydedildi: {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            _bilgiEtiketi.ForeColor = Tema.Uyari;
            _bilgiEtiketi.Text = "Rapor kaydedilemedi.";
            MessageBox.Show(
                this,
                $"Rapor kaydedilemedi:\n{ex.Message}",
                "Kayıt hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
