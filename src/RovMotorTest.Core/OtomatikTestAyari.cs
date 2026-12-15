using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class OtomatikTestAyari
{
    public List<TestAdimi> Adimlar { get; set; } = VarsayilanAdimlar();

    public static List<TestAdimi> VarsayilanAdimlar()
    {
        // Standart ROV tezgah/sığ tank testi: nötr kontrol -> düşük/orta ileri -> nötr bekleme -> düşük/orta geri -> nötr
        return
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 1500 },
            new TestAdimi { HedefYuzde = 15, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 30, SureMs = 2500 },
            new TestAdimi { HedefYuzde = 0, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -15, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -30, SureMs = 2500 },
            new TestAdimi { HedefYuzde = 0, SureMs = 1500 }
        ];
    }

    public static List<TestAdimi> KuruTezgahAdimlari()
    {
        // Su dışı kısa süreli yön ve kalkış testi (rulman/keçe ısınmasını önlemek için düşük güç ve kısa süre)
        return
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 1200 },
            new TestAdimi { HedefYuzde = 15, SureMs = 1500 },
            new TestAdimi { HedefYuzde = 20, SureMs = 1200 },
            new TestAdimi { HedefYuzde = 0, SureMs = 1800 },
            new TestAdimi { HedefYuzde = -15, SureMs = 1500 },
            new TestAdimi { HedefYuzde = -20, SureMs = 1200 },
            new TestAdimi { HedefYuzde = 0, SureMs = 1200 }
        ];
    }

    public static List<TestAdimi> HavuzYukAdimlari()
    {
        // Su içi yük testi: kavitasyon, voltaj çökmesi ve yüksek akım dayanım kontrolü
        return
        [
            new TestAdimi { HedefYuzde = 0, SureMs = 1500 },
            new TestAdimi { HedefYuzde = 25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 50, SureMs = 2500 },
            new TestAdimi { HedefYuzde = 75, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 2500 },
            new TestAdimi { HedefYuzde = -25, SureMs = 2000 },
            new TestAdimi { HedefYuzde = -50, SureMs = 2500 },
            new TestAdimi { HedefYuzde = -75, SureMs = 2000 },
            new TestAdimi { HedefYuzde = 0, SureMs = 1500 }
        ];
    }

    public OtomatikTestAyari Kopyala()
    {
        return new OtomatikTestAyari
        {
            Adimlar = Adimlar?
                .Where(a => a is not null)
                .Select(a => a.Kopyala())
                .ToList() ?? VarsayilanAdimlar()
        };
    }

    public void NormalizeEt()
    {
        Adimlar = (Adimlar ?? VarsayilanAdimlar())
            .Where(a => a is not null)
            .Select(a => a.Kopyala())
            .ToList();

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
