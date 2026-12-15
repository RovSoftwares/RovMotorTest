namespace RovMotorTest.Core;

public sealed class SaglikAyarlari
{
    public double UyusmaToleransiYuzde { get; set; } = 15;

    public double UyusmaMinKomutYuzde { get; set; } = 10;

    public double UyusmaBasarisizlikOrani { get; set; } = 0.25;

    public double StallRpmEsigi { get; set; } = 100;

    public int StallSuresiMs { get; set; } = 1500;

    public SaglikAyarlari Kopyala()
    {
        return new SaglikAyarlari
        {
            UyusmaToleransiYuzde = UyusmaToleransiYuzde,
            UyusmaMinKomutYuzde = UyusmaMinKomutYuzde,
            UyusmaBasarisizlikOrani = UyusmaBasarisizlikOrani,
            StallRpmEsigi = StallRpmEsigi,
            StallSuresiMs = StallSuresiMs
        };
    }

    public void NormalizeEt()
    {
        UyusmaToleransiYuzde = Math.Clamp(UyusmaToleransiYuzde, 1, 100);
        UyusmaMinKomutYuzde = Math.Clamp(UyusmaMinKomutYuzde, 0, 100);
        UyusmaBasarisizlikOrani = Math.Clamp(UyusmaBasarisizlikOrani, 0.01, 1);
        StallRpmEsigi = Math.Clamp(StallRpmEsigi, 0, 100000);
        StallSuresiMs = Math.Clamp(StallSuresiMs, 200, 60000);
    }
}
