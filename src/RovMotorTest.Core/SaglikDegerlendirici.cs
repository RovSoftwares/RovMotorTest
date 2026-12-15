using System.Globalization;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class SaglikDegerlendirici
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly TestAyarlari _testAyarlari;
    private readonly SaglikAyarlari _saglikAyarlari;
    private readonly Dictionary<int, MotorVerisi> _veriler = new();

    public SaglikDegerlendirici(TestAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _testAyarlari = ayarlar.Kopyala();
        _testAyarlari.NormalizeEt();
        _saglikAyarlari = _testAyarlari.Saglik;
    }

    public void Sifirla(IEnumerable<int> motorlar)
    {
        _veriler.Clear();
        foreach (var motorNo in motorlar)
        {
            _veriler[motorNo] = new MotorVerisi();
        }
    }

    public void OrnekEkle(int motorNo, double komutYuzde, MotorTelemetri? telemetri, int gecenMs)
    {
        if (!_veriler.TryGetValue(motorNo, out var veri))
        {
            veri = new MotorVerisi();
            _veriler[motorNo] = veri;
        }

        veri.OrnekSayisi++;

        if (telemetri is not null)
        {
            veri.TelemetriAlindi = true;
            veri.TelemetriOrnekSayisi++;

            if (telemetri.PwmUs is double pwm)
            {
                veri.PwmVerisiVar = true;
                veri.PwmOrnekSayisi++;
                veri.PwmToplam += pwm;
                veri.PwmMin = Math.Min(veri.PwmMin, pwm);
                veri.PwmMaks = Math.Max(veri.PwmMaks, pwm);
            }

            if (telemetri.Rpm is double rpm)
            {
                veri.RpmVerisiVar = true;
                veri.RpmOrnekSayisi++;
                var mutlakRpm = Math.Abs(rpm);
                veri.RpmToplam += mutlakRpm;
                veri.MaksRpm = Math.Max(veri.MaksRpm, mutlakRpm);
            }

            if (telemetri.AkimA is double akim)
            {
                veri.AkimVerisiVar = true;
                veri.AkimOrnekSayisi++;
                veri.AkimToplam += akim;
                veri.MaksAkimA = Math.Max(veri.MaksAkimA, akim);
                if (akim > _testAyarlari.MaksAkimA)
                {
                    veri.AkimAsildi = true;
                }

                if (Math.Abs(komutYuzde) < 1.0)
                {
                    veri.NotrAkimVerisiVar = true;
                    veri.MaksNotrAkimA = Math.Max(veri.MaksNotrAkimA, akim);
                }
            }

            if (telemetri.VoltajV is double voltaj)
            {
                veri.VoltajVerisiVar = true;
                veri.VoltajOrnekSayisi++;
                veri.VoltajToplam += voltaj;
                veri.MinVoltaj = Math.Min(veri.MinVoltaj, voltaj);
                veri.MaksVoltaj = Math.Max(veri.MaksVoltaj, voltaj);
                if (voltaj < _testAyarlari.MinVoltajV || voltaj > _testAyarlari.MaksVoltajV)
                {
                    veri.VoltajAsildi = true;
                }
            }
        }

        if (Math.Abs(komutYuzde) < _saglikAyarlari.UyusmaMinKomutYuzde ||
            Math.Abs(komutYuzde) < 0.0001)
        {
            veri.StallArdisikMs = 0;
            return;
        }

        if (telemetri is null)
        {
            veri.StallArdisikMs = 0;
            return;
        }

        if (telemetri.PwmUs is double aktifPwm)
        {
            veri.UyusmaOrnekSayisi++;

            var beklenen = _testAyarlari.PwmNotrUs + (komutYuzde / 100.0) * _testAyarlari.PwmAralikUs;
            veri.BeklenenPwmToplam += beklenen;
            veri.AktifPwmToplam += aktifPwm;

            var tolerans = _testAyarlari.PwmAralikUs * (_saglikAyarlari.UyusmaToleransiYuzde / 100.0);
            if (Math.Abs(aktifPwm - beklenen) > tolerans)
            {
                veri.UyusmaHatasi++;
            }
        }

        if (telemetri.Rpm is double aktifRpm)
        {
            var mutlakRpm = Math.Abs(aktifRpm);
            if (mutlakRpm > _saglikAyarlari.StallRpmEsigi &&
                Math.Sign(komutYuzde) != Math.Sign(aktifRpm))
            {
                veri.TersYonOrnekSayisi++;
                veri.TersYonTespitEdildi = true;
            }

            if (mutlakRpm < _saglikAyarlari.StallRpmEsigi)
            {
                veri.StallOrnekSayisi++;
                veri.StallArdisikMs += Math.Clamp(gecenMs, 0, 1000);
                veri.StallMaksArdisikMs = Math.Max(veri.StallMaksArdisikMs, veri.StallArdisikMs);
                if (veri.StallArdisikMs >= _saglikAyarlari.StallSuresiMs)
                {
                    veri.StallTespitEdildi = true;
                }
            }
            else
            {
                veri.StallArdisikMs = 0;
            }
        }
        else
        {
            veri.StallArdisikMs = 0;
        }
    }

    public MotorSaglikSonucu Degerlendir(int motorNo, string motorAdi, bool tamamlandi, string? iptalNedeni)
    {
        if (!_veriler.TryGetValue(motorNo, out var veri))
        {
            veri = new MotorVerisi();
        }

        var nedenler = new List<string>();

        if (!tamamlandi)
        {
            nedenler.Add($"Test tamamlanmadı: {iptalNedeni ?? "bilinmeyen neden"}");
        }

        if (!veri.TelemetriAlindi)
        {
            nedenler.Add("Telemetri yanıtı yok");
        }
        else if (!veri.PwmVerisiVar && !veri.RpmVerisiVar)
        {
            nedenler.Add("Kullanılabilir motor telemetrisi yok (PWM/RPM)");
        }

        var uyusmaDegerlendirildi = veri.UyusmaOrnekSayisi > 0;
        var uyusmaOrani = uyusmaDegerlendirildi
            ? 1.0 - (double)veri.UyusmaHatasi / veri.UyusmaOrnekSayisi
            : 0.0;

        if (uyusmaDegerlendirildi && uyusmaOrani < 1.0 - _saglikAyarlari.UyusmaBasarisizlikOrani)
        {
            nedenler.Add(
                $"Komut-telemetri uyuşmazlığı (uyuşma %{(uyusmaOrani * 100).ToString("0.0", Tr)}; hatalı {veri.UyusmaHatasi}/{veri.UyusmaOrnekSayisi} örnek)");
        }

        if (veri.StallTespitEdildi)
        {
            nedenler.Add(
                $"Stall (tıkanma) tespit edildi (RPM {_saglikAyarlari.StallRpmEsigi.ToString("0", Tr)} altında)");
        }

        if (veri.TersYonTespitEdildi)
        {
            nedenler.Add(
                $"Ters dönüş yönü tespit edildi ({veri.TersYonOrnekSayisi} örnek; ESC faz sırası, pervane yönü veya kanal ters olabilir)");
        }

        if (veri.AkimAsildi)
        {
            nedenler.Add(
                $"Akım limiti aşıldı (maks {veri.MaksAkimA.ToString("0.00", Tr)} A > {_testAyarlari.MaksAkimA.ToString("0.00", Tr)} A)");
        }

        if (veri.VoltajAsildi)
        {
            nedenler.Add(
                $"Voltaj limiti aşıldı (min {veri.MinVoltaj.ToString("0.00", Tr)} V, izin {_testAyarlari.MinVoltajV.ToString("0.00", Tr)}-{_testAyarlari.MaksVoltajV.ToString("0.00", Tr)} V)");
        }

        var voltajDususu = veri.VoltajVerisiVar && veri.MaksVoltaj > veri.MinVoltaj
            ? veri.MaksVoltaj - veri.MinVoltaj
            : 0;

        return new MotorSaglikSonucu(
            motorNo,
            motorAdi,
            nedenler.Count == 0,
            nedenler,
            veri.OrnekSayisi,
            uyusmaOrani,
            uyusmaDegerlendirildi,
            veri.MaksAkimA,
            veri.AkimVerisiVar,
            veri.VoltajVerisiVar ? veri.MinVoltaj : 0,
            veri.VoltajVerisiVar,
            veri.MaksRpm,
            veri.RpmVerisiVar,
            veri.StallTespitEdildi,
            veri.TelemetriAlindi,
            voltajDususu,
            veri.NotrAkimVerisiVar ? veri.MaksNotrAkimA : 0,
            veri.NotrAkimVerisiVar,
            veri.TelemetriOrnekSayisi,
            veri.PwmVerisiVar,
            veri.PwmVerisiVar ? veri.PwmMin : 0,
            veri.PwmOrnekSayisi > 0 ? veri.PwmToplam / veri.PwmOrnekSayisi : 0,
            veri.PwmMaks,
            uyusmaDegerlendirildi ? veri.BeklenenPwmToplam / veri.UyusmaOrnekSayisi : 0,
            uyusmaDegerlendirildi ? veri.AktifPwmToplam / veri.UyusmaOrnekSayisi : 0,
            veri.UyusmaOrnekSayisi,
            veri.UyusmaHatasi,
            veri.TersYonTespitEdildi,
            veri.TersYonOrnekSayisi,
            veri.RpmOrnekSayisi > 0 ? veri.RpmToplam / veri.RpmOrnekSayisi : 0,
            _saglikAyarlari.StallRpmEsigi,
            _saglikAyarlari.StallSuresiMs,
            veri.StallOrnekSayisi,
            veri.StallMaksArdisikMs,
            veri.AkimOrnekSayisi > 0 ? veri.AkimToplam / veri.AkimOrnekSayisi : 0,
            _testAyarlari.MaksAkimA,
            veri.VoltajVerisiVar ? veri.MaksVoltaj : 0,
            veri.VoltajOrnekSayisi > 0 ? veri.VoltajToplam / veri.VoltajOrnekSayisi : 0,
            _testAyarlari.MinVoltajV,
            _testAyarlari.MaksVoltajV,
            OlasiNedenleriOlustur(veri, tamamlandi, uyusmaDegerlendirildi, uyusmaOrani));
    }

    private List<string> OlasiNedenleriOlustur(
        MotorVerisi veri,
        bool tamamlandi,
        bool uyusmaDegerlendirildi,
        double uyusmaOrani)
    {
        var nedenler = new List<string>();

        if (!tamamlandi)
        {
            nedenler.Add("Test tamamlanmadan kesildi; sonuçlar yalnızca alınan kısmi örnekleri yansıtır.");
        }

        if (!veri.TelemetriAlindi)
        {
            nedenler.Add(
                "Araçtan motor telemetrisi hiç gelmedi; MAVLink mesaj aralıklarını, ağ/port bağlantısını ve motor eşlemesini kontrol edin.");
        }
        else if (!veri.PwmVerisiVar && !veri.RpmVerisiVar)
        {
            nedenler.Add(
                "Aktüatör/ESC indeksleri hatalı olabilir veya otopilot SERVO_OUTPUT_RAW, ACTUATOR_OUTPUT_STATUS ya da ESC telemetrisi yayınlamıyor olabilir.");
        }

        if (uyusmaDegerlendirildi &&
            uyusmaOrani < 1.0 - _saglikAyarlari.UyusmaBasarisizlikOrani)
        {
            nedenler.Add(
                "PWM nötr/aralık ayarları, komut yöntemi (yüzde/PWM/RC) veya motor-aktüatör eşlemesi beklenen çıkışla uyuşmuyor olabilir.");
        }

        if (veri.TersYonTespitEdildi)
        {
            nedenler.Add(
                "ESC faz sırası, pervane yönü veya RC/aktüatör kanal yönü ters olabilir.");
        }

        if (veri.StallTespitEdildi)
        {
            nedenler.Add(
                "Pervane engellenmiş, mekanik sürtünme/ısınma, ESC kalibrasyonu, motor bağlantısı veya yetersiz güç/gerilim olabilir.");
        }

        if (veri.AkimAsildi)
        {
            nedenler.Add(
                "Mekanik sıkışma, su dışında aşırı yük, ESC/motor arızası veya Maks akım limitinin düşük ayarlanması akımı yükseltmiş olabilir.");
        }

        if (veri.VoltajAsildi)
        {
            nedenler.Add(
                "Batarya şarjı/kablo/güç kaynağı voltajı düşürmüş veya hatalı batarya/telemetri voltajı ölçülmüş olabilir.");
        }

        return nedenler;
    }

    private sealed class MotorVerisi
    {
        public int OrnekSayisi;
        public int TelemetriOrnekSayisi;
        public int UyusmaOrnekSayisi;
        public int UyusmaHatasi;
        public bool TelemetriAlindi;
        public bool PwmVerisiVar;
        public bool RpmVerisiVar;
        public bool AkimVerisiVar;
        public bool VoltajVerisiVar;
        public bool NotrAkimVerisiVar;
        public int PwmOrnekSayisi;
        public double PwmToplam;
        public double PwmMin = double.MaxValue;
        public double PwmMaks;
        public double BeklenenPwmToplam;
        public double AktifPwmToplam;
        public int RpmOrnekSayisi;
        public double RpmToplam;
        public double MaksAkimA;
        public double MaksNotrAkimA;
        public int AkimOrnekSayisi;
        public double AkimToplam;
        public int VoltajOrnekSayisi;
        public double VoltajToplam;
        public double MinVoltaj = double.MaxValue;
        public double MaksVoltaj;
        public double MaksRpm;
        public int StallArdisikMs;
        public int StallMaksArdisikMs;
        public int StallOrnekSayisi;
        public bool StallTespitEdildi;
        public int TersYonOrnekSayisi;
        public bool TersYonTespitEdildi;
        public bool AkimAsildi;
        public bool VoltajAsildi;
    }
}
