namespace RovMotorTest.Core.Modeller;

public enum BaglantiTuru
{
    Udp,
    Tcp,
    Seri
}

public enum KomutYontemi
{
    DoMotorTest,
    DoMotorTestPwm,
    RcKanallari
}

public enum BaglantiDurumu
{
    Kopuk,
    Baglaniyor,
    Bagli
}

public enum TestKapsami
{
    Motor1,
    Motor2,
    IkiMotor
}

public enum LogSeviyesi
{
    Bilgi,
    Uyari,
    Hata,
    Komut,
    Telemetri
}
