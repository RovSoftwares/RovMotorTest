using System.Globalization;
using System.Text;

namespace RovMotorTest.Core.Modeller;

public sealed record MotorSaglikSonucu(
    int MotorNo,
    string MotorAdi,
    bool Gecti,
    IReadOnlyList<string> Nedenler,
    int OrnekSayisi,
    double UyusmaOrani,
    bool UyusmaDegerlendirildi,
    double MaksAkimA,
    bool AkimVerisiVar,
    double MinVoltajV,
    bool VoltajVerisiVar,
    double MaksRpm,
    bool RpmVerisiVar,
    bool StallTespitEdildi,
    bool TelemetriAlindi,
    double VoltajDususuV = 0,
    double NotrAkimA = 0,
    bool NotrAkimVerisiVar = false,
    int TelemetriOrnekSayisi = 0,
    bool PwmVerisiVar = false,
    double PwmMinUs = 0,
    double PwmOrtalamaUs = 0,
    double PwmMaksUs = 0,
    double BeklenenAktifPwmOrtalamaUs = 0,
    double OlcumlenenAktifPwmOrtalamaUs = 0,
    int UyusmaOrnekSayisi = 0,
    int UyusmaHatasi = 0,
    bool TersYonTespitEdildi = false,
    int TersYonOrnekSayisi = 0,
    double OrtalamaRpm = 0,
    double StallRpmEsigi = 0,
    int StallSuresiMs = 0,
    int StallOrnekSayisi = 0,
    int StallMaksArdisikMs = 0,
    double OrtalamaAkimA = 0,
    double MaksAkimLimitiA = 0,
    double MaksVoltajV = 0,
    double OrtalamaVoltajV = 0,
    double MinVoltajLimitiV = 0,
    double MaksVoltajLimitiV = 0,
    IReadOnlyList<string>? OlasiNedenler = null);

public sealed record SaglikRaporu(
    DateTimeOffset Zaman,
    bool Gecti,
    bool Tamamlandi,
    IReadOnlyList<MotorSaglikSonucu> Motorlar)
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public string Ozet => Gecti ? "PASS - Tüm motorlar sağlıklı" : "FAIL - Sorun tespit edildi";

    public string RaporMetni
    {
        get
        {
            var sb = new StringBuilder();
            sb.AppendLine("ROV MOTOR SAĞLIK RAPORU");
            sb.AppendLine("======================");
            sb.AppendLine($"Zaman      : {Zaman.ToLocalTime():yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Sonuç      : {Ozet}");
            sb.AppendLine($"Test       : {(Tamamlandi ? "Tamamlandı" : "Yarıda kesildi / tamamlanmadı")}");
            sb.AppendLine();

            foreach (var motor in Motorlar)
            {
                sb.AppendLine($"--- Motor {motor.MotorNo} ({motor.MotorAdi}) : {(motor.Gecti ? "PASS" : "FAIL")} ---");
                if (motor.Nedenler.Count == 0)
                {
                    sb.AppendLine("Neden      : Sorun yok");
                }
                else
                {
                    sb.AppendLine("Nedenler   :");
                    foreach (var neden in motor.Nedenler)
                    {
                        sb.AppendLine($"  - {neden}");
                    }
                }

                sb.AppendLine("Ölçüm özeti:");
                sb.AppendLine(
                    $"  Örnek      : {motor.OrnekSayisi} değerlendirme"
                    + (motor.TelemetriOrnekSayisi > 0
                        ? $", {motor.TelemetriOrnekSayisi} telemetri örneği"
                        : string.Empty));

                sb.AppendLine(motor.PwmVerisiVar
                    ? $"  PWM        : min {motor.PwmMinUs.ToString("0.#", Tr)} µs / ort {motor.PwmOrtalamaUs.ToString("0.#", Tr)} µs / maks {motor.PwmMaksUs.ToString("0.#", Tr)} µs"
                    : "  PWM        : Veri yok");

                if (motor.UyusmaDegerlendirildi)
                {
                    sb.AppendLine(
                        $"  Aktif PWM  : beklenen ort {motor.BeklenenAktifPwmOrtalamaUs.ToString("0.#", Tr)} µs / ölçülen ort {motor.OlcumlenenAktifPwmOrtalamaUs.ToString("0.#", Tr)} µs"
                        + (motor.UyusmaOrnekSayisi > 0 ? $" ({motor.UyusmaOrnekSayisi} örnek)" : string.Empty));
                    sb.AppendLine(
                        $"  Uyuşma     : %{(motor.UyusmaOrani * 100).ToString("0.0", Tr)}"
                        + (motor.UyusmaOrnekSayisi > 0
                            ? $" (hatalı {motor.UyusmaHatasi}/{motor.UyusmaOrnekSayisi} örnek)"
                            : string.Empty));
                }
                else
                {
                    sb.AppendLine("  Aktif PWM  : Değerlendirilemedi (aktif komut/PWM verisi yok)");
                    sb.AppendLine("  Uyuşma     : Değerlendirilemedi (PWM verisi yok)");
                }

                sb.AppendLine(motor.RpmVerisiVar
                    ? $"  RPM        : ort {motor.OrtalamaRpm.ToString("0", Tr)} / maks {motor.MaksRpm.ToString("0", Tr)}"
                    : "  RPM        : Veri yok (dönüşü fiziksel doğrulayın)");

                sb.AppendLine(motor.TersYonTespitEdildi
                    ? $"  Ters yön   : Evet ({motor.TersYonOrnekSayisi} örnek)"
                    : motor.RpmVerisiVar
                        ? "  Ters yön   : Hayır"
                        : "  Ters yön   : Veri yok");

                var stallEsigi = motor.StallRpmEsigi > 0
                    ? $" (eşik <{motor.StallRpmEsigi.ToString("0", Tr)} RPM, {motor.StallSuresiMs} ms; düşük RPM örneği {motor.StallOrnekSayisi}, en uzun {motor.StallMaksArdisikMs} ms)"
                    : string.Empty;
                sb.AppendLine($"  Stall      : {(motor.StallTespitEdildi ? "Evet" : "Hayır")}{stallEsigi}");

                if (motor.AkimVerisiVar)
                {
                    var limit = motor.MaksAkimLimitiA > 0
                        ? $" / limit {motor.MaksAkimLimitiA.ToString("0.00", Tr)} A"
                        : string.Empty;
                    sb.AppendLine(
                        $"  Akım       : ort {motor.OrtalamaAkimA.ToString("0.00", Tr)} A / maks {motor.MaksAkimA.ToString("0.00", Tr)} A{limit}");
                }
                else
                {
                    sb.AppendLine("  Akım       : Veri yok");
                }

                sb.AppendLine(motor.NotrAkimVerisiVar
                    ? $"  Nötr akım  : {motor.NotrAkimA.ToString("0.00", Tr)} A"
                    : "  Nötr akım  : Veri yok");

                if (motor.VoltajVerisiVar)
                {
                    var izin = motor.MaksVoltajLimitiV > 0
                        ? $" (izin {motor.MinVoltajLimitiV.ToString("0.00", Tr)}-{motor.MaksVoltajLimitiV.ToString("0.00", Tr)} V)"
                        : string.Empty;
                    sb.AppendLine(
                        $"  Voltaj     : min {motor.MinVoltajV.ToString("0.00", Tr)} V / ort {motor.OrtalamaVoltajV.ToString("0.00", Tr)} V / maks {motor.MaksVoltajV.ToString("0.00", Tr)} V / düşüş {motor.VoltajDususuV.ToString("0.00", Tr)} V{izin}");
                }
                else
                {
                    sb.AppendLine("  Voltaj     : Veri yok");
                }

                sb.AppendLine(motor.TelemetriAlindi
                    ? $"  Telemetri  : Alındı{(motor.TelemetriOrnekSayisi > 0 ? $" ({motor.TelemetriOrnekSayisi} örnek)" : string.Empty)}"
                    : "  Telemetri  : Alınamadı");

                if (motor.OlasiNedenler is { Count: > 0 })
                {
                    sb.AppendLine("Olası arıza nedenleri:");
                    foreach (var neden in motor.OlasiNedenler)
                    {
                        sb.AppendLine($"  - {neden}");
                    }
                }
                else if (motor.Gecti)
                {
                    sb.AppendLine("Olası arıza nedenleri: Belirgin arıza bulgusu yok.");
                }
                else
                {
                    sb.AppendLine("Olası arıza nedenleri: Yukarıdaki bulguları ve motor mekaniğini kontrol edin.");
                }

                sb.AppendLine();
            }

            if (Motorlar.Any(m => !m.RpmVerisiVar))
            {
                sb.AppendLine("Not: Bazı motorlarda RPM telemetrisi alınamadı. Pervanelerin doğru yönde");
                sb.AppendLine("ve mekanik sürtünme olmadan döndüğünü su/tezgah üzerinde doğrulayın.");
            }

            return sb.ToString().TrimEnd();
        }
    }
}
