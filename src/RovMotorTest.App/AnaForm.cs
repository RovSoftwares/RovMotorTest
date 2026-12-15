using System.Globalization;
using RovMotorTest.App.Kontroller;
using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;
using RovMotorTest.Infrastructure;

namespace RovMotorTest.App;

public sealed partial class AnaForm : Form
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly AyarlarYoneticisi _ayarlarYoneticisi;
    private readonly CsvLoglayici _loglayici;
    private readonly System.Windows.Forms.Timer _zamanlayici = new();
    private TestAyarlari _ayarlar;
    private MotorTestServisi? _servis;
    private SimulasyonAraci? _simulasyon;
    private JetsonBaglantisi? _donanim;
    private MotorPanel? _seciliMotor;
    private SaglikRaporu? _sonRapor;
    private ToolTip _ipucu = null!;
    private bool _hareketOnayi;
    private bool _kapaniyor;
    private DateTime _mesajBitis;

    public AnaForm()
    {
        _ayarlarYoneticisi = new AyarlarYoneticisi();
        _ayarlar = _ayarlarYoneticisi.Yukle();
        _loglayici = new CsvLoglayici();

        ArayuzuKur();

        _loglayici.KayitEklendi += LogEklendi;
        _zamanlayici.Interval = 50;
        _zamanlayici.Tick += (_, _) => ZamanlayiciTik();
        _zamanlayici.Start();

        MotorAdlariniGuncelle();
        ProfilEtiketiniGuncelle();
        DurumuGuncelle();
        BaslangicKayitlari();
    }

    private void BaslangicKayitlari()
    {
        Olay(LogSeviyesi.Bilgi, "ROV Motor Test 1.1 başlatıldı.");

        if (!string.IsNullOrWhiteSpace(_ayarlarYoneticisi.SonUyari))
        {
            Olay(LogSeviyesi.Uyari, _ayarlarYoneticisi.SonUyari!);
        }

        if (_loglayici.DosyaYolu is null)
        {
            Olay(LogSeviyesi.Hata, "CSV log dosyası oluşturulamadı.");
        }
        else
        {
            Olay(LogSeviyesi.Bilgi, $"CSV log dosyası: {_loglayici.DosyaYolu}");
        }

        Olay(LogSeviyesi.Bilgi, "Gerçek araç için SİMÜLASYON'u kapatıp BAĞLAN'a basın; deneme için SİMÜLASYON açıkken BAĞLAN'a basın.");
        Mesaj("Hazır. Bağlantı kurulmasını bekliyor.", Tema.SolukMetin);
    }

    private void ZamanlayiciTik()
    {
        if (_kapaniyor)
        {
            return;
        }

        try
        {
            _servis?.Tick();
        }
        catch (Exception ex)
        {
            Olay(LogSeviyesi.Hata, $"Arayüz döngüsü hatası: {ex.Message}");
        }

        GrafigiBesle();
        DurumuGuncelle();
    }

    private void GrafigiBesle()
    {
        if (_servis is null || _servis.BaglantiDurumu != BaglantiDurumu.Bagli)
        {
            return;
        }

        var zaman = DateTimeOffset.UtcNow;
        foreach (var motor in _servis.MotorDurumlari)
        {
            _grafik.Ekle(zaman, motor.MotorNo, motor.HedefYuzde, motor.CikisYuzde);
        }
    }

    private void DurumuGuncelle()
    {
        if (_kapaniyor || !IsHandleCreated)
        {
            return;
        }

        var bagli = _servis is not null;
        var durum = _servis?.BaglantiDurumu ?? BaglantiDurumu.Kopuk;
        var aracBagli = bagli && durum == BaglantiDurumu.Bagli;

        var (durumMetni, durumSimgesi, durumRengi) = !bagli
            ? ("BAĞLI DEĞİL", "○", Tema.SolukMetin)
            : durum switch
            {
                BaglantiDurumu.Bagli => ("BAĞLI", "●", Tema.Metin),
                BaglantiDurumu.Baglaniyor => ("BEKLENİYOR", "◐", Tema.Uyari),
                _ => ("KOPUK", "×", Tema.SolukMetin)
            };

        Tema.MetinAyarla(_durumBasligi, $"{durumSimgesi}  {durumMetni}");
        _durumBasligi.ForeColor = durumRengi;

        var modMetni = _simulasyonKutusu.Checked
            ? "Simülasyon • donanımsız"
            : _ayarlar.BaglantiTuru switch
            {
                BaglantiTuru.Udp => $"Ethernet UDP {_ayarlar.IpAdresi}:{_ayarlar.UdpPort}",
                BaglantiTuru.Tcp => $"Ethernet TCP {_ayarlar.IpAdresi}:{_ayarlar.TcpPort}",
                _ => $"Seri {_ayarlar.ComPort} @ {_ayarlar.BaudRate}"
            };
        var ekBilgi = _donanim?.EtkinUcNoktaBilgisi is string uc && aracBagli
            ? uc
            : _servis?.AracAdi ?? "Hazır";
        Tema.MetinAyarla(_durumAltYazisi, $"{modMetni} • {ekBilgi}");

        _baglanButonu.Text = bagli ? "BAĞLANTIYI KES" : "BAĞLAN";
        _baglanButonu.NormalRenk = bagli ? Tema.PanelAcik : Tema.Metin;
        _baglanButonu.HoverRenk = bagli ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
        _baglanButonu.BasiliRenk = bagli ? Color.FromArgb(56, 56, 56) : Color.FromArgb(185, 185, 185);
        _baglanButonu.YaziRengi = bagli ? Tema.Metin : Tema.ArkaPlan;
        _baglanButonu.KenarRengi = bagli ? Tema.Kenarlik : Tema.Metin;
        _simulasyonKutusu.Enabled = !bagli;

        var d1 = _servis?.MotorDurumlari.FirstOrDefault(m => m.MotorNo == 1);
        var d2 = _servis?.MotorDurumlari.FirstOrDefault(m => m.MotorNo == 2);
        _motor1Paneli.Guncelle(d1, _servis?.SonTelemetri(1), aracBagli);
        _motor2Paneli.Guncelle(d2, _servis?.SonTelemetri(2), aracBagli);
        _motor1Paneli.KontrolleriEtkinlestir(aracBagli);
        _motor2Paneli.KontrolleriEtkinlestir(aracBagli);

        var otomatik = _servis?.OtomatikTestCalisiyor == true;
        var kilitli = _servis?.Kilitli == true;
        _testBaslat.Enabled = aracBagli && !otomatik && !kilitli;
        _testIptal.Enabled = otomatik;
        _kapsamM1.Enabled = !otomatik;
        _kapsamM2.Enabled = !otomatik;
        _kapsamIki.Enabled = !otomatik;

        var ilerleme = _servis?.OtomatikTestIlerleme ?? 0;
        _ilerleme.Deger = ilerleme;
        Tema.MetinAyarla(_ilerlemeYuzde, $"{(ilerleme * 100).ToString("0", Tr)}%");
        Tema.MetinAyarla(
            _adimEtiketi,
            _servis is null
                ? "Test için bağlantı bekleniyor."
                : _servis.OtomatikTestCalisiyor
                    ? _servis.OtomatikTestAdimEtiketi
                    : "Hazır");

        _kilitEtiketi.Visible = bagli && kilitli;
        if (_kilitEtiketi.Visible)
        {
            Tema.MetinAyarla(_kilitEtiketi, $"GÜVENLİK KİLİDİ • {_servis!.KilitKalanSaniye} sn");
        }

        _raporAc.Enabled = _sonRapor is not null;
        if (_sonRapor is not null)
        {
            Tema.MetinAyarla(_raporDurumu, _sonRapor.Gecti ? "SON TEST: PASS" : "SON TEST: FAIL");
            _raporDurumu.ForeColor = _sonRapor.Gecti ? Tema.Metin : Tema.Uyari;
        }
        else
        {
            Tema.MetinAyarla(_raporDurumu, "SON TEST: —");
            _raporDurumu.ForeColor = Tema.SolukMetin;
        }

        var simulasyonAktif = _simulasyon is not null;
        _simAriza.Enabled = simulasyonAktif || (!bagli && _simulasyonKutusu.Checked);
        _simMotor.Enabled = simulasyonAktif || (!bagli && _simulasyonKutusu.Checked);
        _simUygula.Enabled = simulasyonAktif && aracBagli;

        Tema.MetinAyarla(
            _logDosyaEtiketi,
            _loglayici.DosyaYolu is null
                ? "CSV dosyası açılamadı"
                : Path.GetFileName(_loglayici.DosyaYolu));

        if (_mesajEtiketi.Text.Length > 0 && DateTime.UtcNow > _mesajBitis)
        {
            _mesajEtiketi.Text = string.Empty;
        }
    }

    private void BaglanTiklandi()
    {
        if (_servis is not null)
        {
            BaglantiyiKes();
            return;
        }

        var hatalar = _ayarlar.Dogrula();
        if (hatalar.Count > 0)
        {
            MessageBox.Show(
                this,
                string.Join(Environment.NewLine, hatalar),
                "Bağlantı ayarları geçersiz",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        IAracBaglantisi? arac = null;
        try
        {
            if (_simulasyonKutusu.Checked)
            {
                _simulasyon = new SimulasyonAraci(_ayarlar);
                _donanim = null;
                arac = _simulasyon;
            }
            else
            {
                _donanim = new JetsonBaglantisi(_ayarlar);
                _donanim.BilgiGeldi += DonanimBilgiGeldi;
                _simulasyon = null;
                arac = _donanim;
            }

            var servis = new MotorTestServisi(arac, _loglayici, _ayarlar);
            servis.Uyari += ServisUyari;
            servis.RaporHazir += ServisRaporHazir;
            _servis = servis;

            _grafik.Temizle();
            _sonRapor = null;
            _hareketOnayi = false;

            servis.Baslat();
            ArizalariUygula();

            Olay(
                LogSeviyesi.Bilgi,
                _simulasyon is not null
                    ? "Simülasyon bağlantısı başlatıldı."
                    : $"{arac.Ad} bağlantısı başlatıldı ({_ayarlar.IpAdresi}).");
            Mesaj("Bağlantı başlatılıyor…", Tema.Metin);
        }
        catch (Exception ex)
        {
            if (_donanim is not null)
            {
                _donanim.BilgiGeldi -= DonanimBilgiGeldi;
            }

            _servis?.Dispose();
            _servis = null;
            _simulasyon = null;
            _donanim = null;
            arac?.Dispose();
            Olay(LogSeviyesi.Hata, $"Bağlantı kurulamadı: {ex.Message}");
            MessageBox.Show(
                this,
                $"Bağlantı kurulamadı:\n{ex.Message}",
                "Bağlantı hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        DurumuGuncelle();
    }

    private void BaglantiyiKes()
    {
        if (_servis is null)
        {
            Mesaj("Bağlantı zaten kapalı.", Tema.SolukMetin);
            return;
        }

        try
        {
            _servis.BaglantiyiKes();
        }
        catch (Exception ex)
        {
            Olay(LogSeviyesi.Hata, $"Bağlantı kapatılamadı: {ex.Message}");
        }
        finally
        {
            if (_donanim is not null)
            {
                _donanim.BilgiGeldi -= DonanimBilgiGeldi;
            }

            try
            {
                _servis.Dispose();
            }
            catch
            {
            }

            _servis = null;
            _simulasyon = null;
            _donanim = null;
            _hareketOnayi = false;
        }

        DurumuGuncelle();
        Mesaj("Bağlantı kapatıldı.", Tema.SolukMetin);
    }

    private void DonanimBilgiGeldi(object? sender, string mesaj)
    {
        Ui(() =>
        {
            Olay(LogSeviyesi.Bilgi, mesaj);
            Mesaj(mesaj, Tema.Metin);
        });
    }

    private void ServisUyari(object? sender, string mesaj)
    {
        Ui(() => Mesaj(mesaj, Tema.Uyari));
    }

    private void ServisRaporHazir(object? sender, SaglikRaporu rapor)
    {
        Ui(() =>
        {
            _sonRapor = rapor;
            Mesaj(rapor.Ozet, Tema.Metin);

            if (!_kapaniyor)
            {
                BeginInvoke(new Action(() =>
                {
                    if (!_kapaniyor)
                    {
                        RaporGoster(rapor);
                    }
                }));
            }
        });
    }

    private void RaporGoster(SaglikRaporu rapor)
    {
        using var form = new RaporFormu(rapor);
        form.ShowDialog(this);
    }

    private void HareketOnayiIsteVeCalistir(Action islem)
    {
        if (_servis is null)
        {
            Mesaj("Önce bir bağlantı kurun.", Tema.Uyari);
            return;
        }

        if (!_hareketOnayi)
        {
            var cevap = MessageBox.Show(
                this,
                "Pervanelerin çevresinin temiz olduğundan ve motorların güvenli biçimde sabitlendiğinden emin misiniz?\n\nBu onay oturum boyunca bir kez sorulur.",
                "Güvenlik onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (cevap != DialogResult.Yes)
            {
                Olay(LogSeviyesi.Uyari, "Kullanıcı hareket güvenlik onayını reddetti.");
                Mesaj("Güvenlik onayı verilmedi; komut uygulanmadı.", Tema.Uyari);
                return;
            }

            _hareketOnayi = true;
            Olay(LogSeviyesi.Bilgi, "Kullanıcı hareket güvenlik onayı verdi.");
        }

        islem();
    }

    private void MotorHedefDegistir(int motorNo, double degisim)
    {
        if (_servis is null)
        {
            Mesaj("Önce bir bağlantı kurun.", Tema.Uyari);
            return;
        }

        var mevcut = _servis.MotorDurumlari.FirstOrDefault(m => m.MotorNo == motorNo)?.HedefYuzde ?? 0;
        var yeni = Math.Clamp(mevcut + degisim, -100, 100);
        if (Math.Abs(yeni - mevcut) < 0.01)
        {
            return;
        }

        HareketOnayiIsteVeCalistir(() =>
        {
            if (_servis.MotorHedefAyarla(motorNo, yeni))
            {
                MotorSec(motorNo == 1 ? _motor1Paneli : _motor2Paneli);
                Mesaj($"Motor {motorNo}: hedef %{(yeni > 0 ? "+" : string.Empty)}{yeni.ToString("0", Tr)}", Tema.Metin);
            }
            else
            {
                Mesaj("Komut reddedildi: bağlantı, güvenlik kilidi veya otomatik test engeli.", Tema.Uyari);
            }
        });
    }

    private void MotorlariNotrle()
    {
        if (_servis is null)
        {
            Mesaj("Önce bir bağlantı kurun.", Tema.Uyari);
            return;
        }

        _servis.MotorlariNotrle();
        Mesaj("Motorlar rampalı olarak nötre alınıyor.", Tema.Metin);
    }

    private void MotorSec(MotorPanel panel)
    {
        _seciliMotor = panel;
        _motor1Paneli.Secili = ReferenceEquals(panel, _motor1Paneli);
        _motor2Paneli.Secili = ReferenceEquals(panel, _motor2Paneli);
    }

    private void TestBaslatTiklandi()
    {
        if (_servis is null)
        {
            Mesaj("Önce bir bağlantı kurun.", Tema.Uyari);
            return;
        }

        HareketOnayiIsteVeCalistir(() =>
        {
            var kapsam = _kapsamM1.Checked
                ? TestKapsami.Motor1
                : _kapsamM2.Checked
                    ? TestKapsami.Motor2
                    : TestKapsami.IkiMotor;

            if (_servis!.OtomatikTestiBaslat(kapsam))
            {
                _sonRapor = null;
                Mesaj("Otomatik ROV testi başladı.", Tema.Metin);
            }
            else
            {
                Mesaj("Test başlatılamadı: motorlar nötr değil veya bağlantı hazır değil.", Tema.Uyari);
            }
        });
    }

    private void TestIptalTiklandi()
    {
        if (_servis is null)
        {
            return;
        }

        _servis.AcilDurdur("Otomatik test kullanıcı tarafından durduruldu");
        _hareketOnayi = false;
        Mesaj("Otomatik test durduruldu.", Tema.Uyari);
    }

    private void AcilDurdurTiklandi()
    {
        if (_servis is null)
        {
            Mesaj("Bağlantı yok; acil durdurma gönderilemedi.", Tema.SolukMetin);
            return;
        }

        _servis.AcilDurdur("Kullanıcı acil durdurma");
        _hareketOnayi = false;
        Mesaj("ACİL DURDURMA uygulandı. Motorlar nötre alındı.", Tema.Metin);
    }

    private void RaporAcTiklandi()
    {
        if (_sonRapor is null)
        {
            return;
        }

        RaporGoster(_sonRapor);
    }

    private void AyarlariAc()
    {
        using var form = new AyarlarFormu(_ayarlar);
        if (form.ShowDialog(this) != DialogResult.OK || form.Sonuc is null)
        {
            return;
        }

        var yeni = form.Sonuc;
        _ayarlar = yeni;

        try
        {
            _ayarlarYoneticisi.Kaydet(_ayarlar);
            Olay(LogSeviyesi.Bilgi, "Ayarlar kaydedildi.");
        }
        catch (Exception ex)
        {
            Olay(LogSeviyesi.Hata, $"Ayarlar kaydedilemedi: {ex.Message}");
            MessageBox.Show(
                this,
                $"Ayarlar dosyaya yazılamadı:\n{ex.Message}",
                "Ayar kaydı hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        if (_servis is not null && !_servis.AyarlariGuncelle(yeni))
        {
            Mesaj("Ayarlar bağlantıya uygulanamadı; test bitince yeniden deneyin.", Tema.Uyari);
        }

        MotorAdlariniGuncelle();
        ProfilEtiketiniGuncelle();
        DurumuGuncelle();
    }

    private void MotorAdlariniGuncelle()
    {
        _motor1Paneli.MotorAdi = MotorAdi(1);
        _motor2Paneli.MotorAdi = MotorAdi(2);
    }

    private string MotorAdi(int motorNo)
    {
        return _ayarlar.Motorlar.FirstOrDefault(m => m.MotorNo == motorNo)?.Ad ?? $"Motor {motorNo}";
    }

    private void ProfilEtiketiniGuncelle()
    {
        var adimlar = _ayarlar.OtomatikTest.Adimlar;
        var sure = adimlar.Sum(a => a.SureMs) / 1000.0;
        Tema.MetinAyarla(_profilEtiketi, $"{adimlar.Count} adım • {sure.ToString("0.#", Tr)} sn");
    }

    private void LogDisaAktarTiklandi()
    {
        if (_loglayici.DosyaYolu is null)
        {
            MessageBox.Show(
                this,
                "CSV log dosyası oluşturulamadığı için dışa aktarma yapılamıyor.",
                "Log dışa aktarma",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "CSV log dosyasını kaydet",
            Filter = "CSV dosyası (*.csv)|*.csv|Tüm dosyalar (*.*)|*.*",
            FileName = Path.GetFileName(_loglayici.DosyaYolu),
            InitialDirectory = Path.GetDirectoryName(_loglayici.DosyaYolu)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _loglayici.DisaAktar(dialog.FileName);
            Mesaj($"Log dışa aktarıldı: {dialog.FileName}", Tema.Metin);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Log dışa aktarılamadı:\n{ex.Message}",
                "Log dışa aktarma hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void SimulasyonDegisti()
    {
        _simulasyonKutusu.BackColor = _simulasyonKutusu.Checked ? Tema.Metin : Tema.PanelAcik;
        _simulasyonKutusu.ForeColor = _simulasyonKutusu.Checked ? Tema.ArkaPlan : Tema.SolukMetin;
        _simulasyonKutusu.FlatAppearance.BorderColor = _simulasyonKutusu.Checked ? Tema.Metin : Tema.Kenarlik;
        DurumuGuncelle();
    }

    private void SimArizaUygulaTiklandi()
    {
        if (_simulasyon is null)
        {
            Mesaj("Simülasyon bağlantısı aktif değil.", Tema.Uyari);
            return;
        }

        ArizalariUygula();
    }

    private void ArizalariUygula()
    {
        if (_simulasyon is null)
        {
            return;
        }

        var ariza = (SimulasyonAriza)Math.Max(0, _simAriza.SelectedIndex);
        var motor = _simMotor.SelectedIndex switch
        {
            1 => 1,
            2 => 2,
            _ => 0
        };

        _simulasyon.ArizaAyarla(motor, ariza);
        if (ariza == SimulasyonAriza.Yok)
        {
            Olay(LogSeviyesi.Bilgi, $"Simülasyon arızaları temizlendi ({_simMotor.Text}).");
            Mesaj($"Simülasyon arızaları temizlendi ({_simMotor.Text}).", Tema.Metin);
            return;
        }

        Olay(LogSeviyesi.Uyari, $"Simülasyon arızası: {_simAriza.Text} / {_simMotor.Text}");
        Mesaj($"Simülasyon arızası uygulandı: {_simAriza.Text} ({_simMotor.Text})", Tema.Uyari);
    }

    private void LogEklendi(object? sender, LogKaydi kayit)
    {
        if (kayit.Seviye is LogSeviyesi.Telemetri or LogSeviyesi.Komut)
        {
            return;
        }

        Ui(() => EkleLog(kayit));
    }

    private void EkleLog(LogKaydi kayit)
    {
        if (_kapaniyor)
        {
            return;
        }

        while (_logListesi.Items.Count > 1500)
        {
            _logListesi.Items.RemoveAt(0);
        }

        var oge = new ListViewItem(kayit.Zaman.ToLocalTime().ToString("HH:mm:ss"));
        oge.SubItems.Add(SeviyeAdi(kayit.Seviye));
        oge.SubItems.Add(kayit.Seviye == LogSeviyesi.Hata ? $"[!] {kayit.Mesaj}" : kayit.Mesaj);
        oge.ForeColor = kayit.Seviye switch
        {
            LogSeviyesi.Hata => Tema.Metin,
            LogSeviyesi.Uyari => Tema.Uyari,
            _ => Tema.SolukMetin
        };
        _logListesi.Items.Add(oge);
        oge.EnsureVisible();
    }

    private static string SeviyeAdi(LogSeviyesi seviye)
    {
        return seviye switch
        {
            LogSeviyesi.Bilgi => "BİLGİ",
            LogSeviyesi.Uyari => "UYARI",
            LogSeviyesi.Hata => "HATA",
            LogSeviyesi.Komut => "KOMUT",
            _ => "TELEM"
        };
    }

    private void Olay(LogSeviyesi seviye, string mesaj)
    {
        _loglayici.Olay(seviye, mesaj);
    }

    private void Mesaj(string metin, Color renk)
    {
        _mesajEtiketi.Text = metin;
        _mesajEtiketi.ForeColor = renk;
        _mesajBitis = DateTime.UtcNow.AddSeconds(7);
    }

    private void Ui(Action islem)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(islem);
            }
            catch (InvalidOperationException)
            {
            }

            return;
        }

        islem();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_kapaniyor && _servis is not null)
        {
            switch (keyData)
            {
                case Keys.Space:
                    AcilDurdurTiklandi();
                    return true;
                case Keys.D1:
                case Keys.NumPad1:
                    MotorSec(_motor1Paneli);
                    return true;
                case Keys.D2:
                case Keys.NumPad2:
                    MotorSec(_motor2Paneli);
                    return true;
                case Keys.W:
                    MotorHedefDegistir(_seciliMotor?.MotorNo ?? 1, 10);
                    return true;
                case Keys.S:
                    MotorHedefDegistir(_seciliMotor?.MotorNo ?? 1, -10);
                    return true;
                case Keys.N:
                    MotorlariNotrle();
                    return true;
                case Keys.Up when ActiveControl is not ComboBox && ActiveControl is not ListView:
                    MotorHedefDegistir(_seciliMotor?.MotorNo ?? 1, 10);
                    return true;
                case Keys.Down when ActiveControl is not ComboBox && ActiveControl is not ListView:
                    MotorHedefDegistir(_seciliMotor?.MotorNo ?? 1, -10);
                    return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_servis is not null && (_servis.MotorlarAktif || _servis.OtomatikTestCalisiyor))
        {
            var cevap = MessageBox.Show(
                this,
                "Motorlar hâlâ aktif. Çıkışta acil durdurma uygulanacak.\n\nÇıkmak istiyor musunuz?",
                "Çıkış onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (cevap != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
        }

        _kapaniyor = true;
        _zamanlayici.Stop();

        if (_donanim is not null)
        {
            _donanim.BilgiGeldi -= DonanimBilgiGeldi;
        }

        try
        {
            _servis?.Dispose();
        }
        catch
        {
        }

        _servis = null;
        _donanim = null;
        _simulasyon = null;
        _loglayici.KayitEklendi -= LogEklendi;
        _loglayici.Dispose();

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }
}
