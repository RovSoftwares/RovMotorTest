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
    bool TelemetriAlindi);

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

                sb.AppendLine($"Örnek      : {motor.OrnekSayisi}");
                sb.AppendLine(motor.UyusmaDegerlendirildi
                    ? $"Uyuşma     : %{(motor.UyusmaOrani * 100).ToString("0.0", Tr)}"
                    : "Uyuşma     : Değerlendirilemedi (PWM verisi yok)");
                sb.AppendLine(motor.AkimVerisiVar
                    ? $"Maks akım  : {motor.MaksAkimA.ToString("0.00", Tr)} A"
                    : "Maks akım  : Veri yok");
                sb.AppendLine(motor.VoltajVerisiVar
                    ? $"Min voltaj : {motor.MinVoltajV.ToString("0.00", Tr)} V"
                    : "Min voltaj : Veri yok");
                sb.AppendLine(motor.RpmVerisiVar
                    ? $"Maks RPM   : {motor.MaksRpm.ToString("0", Tr)}"
                    : "Maks RPM   : Veri yok");
                sb.AppendLine($"Stall      : {(motor.StallTespitEdildi ? "Evet" : "Hayır")}");
                sb.AppendLine($"Telemetri  : {(motor.TelemetriAlindi ? "Alındı" : "Alınamadı")}");
                sb.AppendLine();
            }

            return sb.ToString().TrimEnd();
        }
    }
}
