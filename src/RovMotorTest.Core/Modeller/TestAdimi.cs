namespace RovMotorTest.Core.Modeller;

public sealed class TestAdimi
{
    public double HedefYuzde { get; set; }

    public int SureMs { get; set; } = 2000;

    public TestAdimi Kopyala()
    {
        return new TestAdimi
        {
            HedefYuzde = HedefYuzde,
            SureMs = SureMs
        };
    }
}
