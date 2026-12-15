using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class OtomatikTestAyari
{
    public List<TestAdimi> Adimlar { get; set; } = VarsayilanAdimlar();

    public static List<TestAdimi> VarsayilanAdimlar()
    {
        return
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 50, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -50, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 2000 }
        ];
    }

    public OtomatikTestAyari Kopyala()
    {
        return new OtomatikTestAyari
        {
            Adimlar = Adimlar?.Select(a => a.Kopyala()).ToList() ?? VarsayilanAdimlar()
        };
    }

    public void NormalizeEt()
    {
        Adimlar ??= VarsayilanAdimlar();
        if (Adimlar.Count == 0)
        {
            Adimlar = VarsayilanAdimlar();
        }

        if (Adimlar.Count > 50)
        {
            Adimlar = Adimlar.Take(50).ToList();
        }

        foreach (var adim in Adimlar)
        {
            adim.HedefYuzde = Math.Clamp(adim.HedefYuzde, -100, 100);
            adim.SureMs = Math.Clamp(adim.SureMs, 200, 60000);
        }
    }
}
