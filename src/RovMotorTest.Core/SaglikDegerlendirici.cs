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

            if (telemetri.AkimA is double akim)
            {
                veri.AkimVerisiVar = true;
                veri.MaksAkimA = Math.Max(veri.MaksAkimA, akim);
                if (akim > _testAyarlari.MaksAkimA)
                {
                    veri.AkimAsildi = true;
                }
            }

            if (telemetri.VoltajV is double voltaj)
            {
                veri.VoltajVerisiVar = true;
                veri.MinVoltajV = Math.Min(veri.MinVoltajV, voltaj);
                if (voltaj < _testAyarlari.MinVoltajV || voltaj > _testAyarlari.MaksVoltajV)
                {
                    veri.VoltajAsildi = true;
                }
            }
        }

        if (Math.Abs(komutYuzde) < _saglikAyarlari.UyusmaMinKomutYuzde)
        {
            veri.StallArdisikMs = 0;
            return;
        }

        if (telemetri is not null)
        {
            if (telemetri.PwmUs is double pwm)
            {
                veri.PwmVerisiVar = true;
                veri.UyusmaOrnekSayisi++;

                var beklenen = _testAyarlari.PwmNotrUs + (komutYuzde / 100.0) * _testAyarlari.PwmAralikUs;
                var tolerans = _testAyarlari.PwmAralikUs * (_saglikAyarlari.UyusmaToleransiYuzde / 100.0);
                if (Math.Abs(pwm - beklenen) > tolerans)
                {
                    veri.UyusmaHatasi++;
                }
            }

            if (telemetri.Rpm is double rpm)
            {
                var mutlakRpm = Math.Abs(rpm);
                veri.RpmVerisiVar = true;
                veri.MaksRpm = Math.Max(veri.MaksRpm, mutlakRpm);

                if (mutlakRpm < _saglikAyarlari.StallRpmEsigi)
                {
                    veri.StallArdisikMs += Math.Clamp(gecenMs, 0, 1000);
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
                $"Komut-telemetri uyuşmazlığı (uyuşma %{(uyusmaOrani * 100).ToString("0.0", Tr)})");
        }

        if (veri.StallTespitEdildi)
        {
            nedenler.Add(
                $"Stall (tıkanma) tespit edildi (RPM {_saglikAyarlari.StallRpmEsigi.ToString("0", Tr)} altında)");
        }

        if (veri.AkimAsildi)
        {
            nedenler.Add(
                $"Akım limiti aşıldı (maks {veri.MaksAkimA.ToString("0.00", Tr)} A > {_testAyarlari.MaksAkimA.ToString("0.00", Tr)} A)");
        }

        if (veri.VoltajAsildi)
        {
            nedenler.Add(
                $"Voltaj limiti aşıldı (min {veri.MinVoltajV.ToString("0.00", Tr)} V, izin {_testAyarlari.MinVoltajV.ToString("0.00", Tr)}-{_testAyarlari.MaksVoltajV.ToString("0.00", Tr)} V)");
        }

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
            veri.VoltajVerisiVar ? veri.MinVoltajV : 0,
            veri.VoltajVerisiVar,
            veri.MaksRpm,
            veri.RpmVerisiVar,
            veri.StallTespitEdildi,
            veri.TelemetriAlindi);
    }

    private sealed class MotorVerisi
    {
        public int OrnekSayisi;
        public int UyusmaOrnekSayisi;
        public int UyusmaHatasi;
        public bool TelemetriAlindi;
        public bool PwmVerisiVar;
        public bool RpmVerisiVar;
        public bool AkimVerisiVar;
        public bool VoltajVerisiVar;
        public double MaksAkimA;
        public double MinVoltajV = double.MaxValue;
        public double MaksRpm;
        public int StallArdisikMs;
        public bool StallTespitEdildi;
        public bool AkimAsildi;
        public bool VoltajAsildi;
    }
}
