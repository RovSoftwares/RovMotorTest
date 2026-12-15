namespace RovMotorTest.Core.Modeller;

public sealed class MotorAyar
{
    public int MotorNo { get; set; } = 1;

    public string Ad { get; set; } = "Sol";

    public int MavlinkMotorNo { get; set; } = 1;

    public int RcKanal { get; set; } = 1;

    public int EscIndex { get; set; }

    public int AktuatorIndex { get; set; }

    public MotorAyar Kopyala()
    {
        return new MotorAyar
        {
            MotorNo = MotorNo,
            Ad = Ad,
            MavlinkMotorNo = MavlinkMotorNo,
            RcKanal = RcKanal,
            EscIndex = EscIndex,
            AktuatorIndex = AktuatorIndex
        };
    }
}
