namespace RovMotorTest.Infrastructure.Mavlink;

public static class MavlinkSabitleri
{
    public const byte BaslangicBaytV1 = 0xFE;

    public const byte BaslangicBayt = 0xFD;

    public const byte GcsSistemId = 255;

    public const byte GcsBilesenId = 190;

    public const uint MesajHeartbeat = 0;

    public const uint MesajSysStatus = 1;

    public const uint MesajServoOutputRaw = 36;

    public const uint MesajRequestDataStream = 66;

    public const uint MesajRcChannelsOverride = 70;

    public const uint MesajCommandLong = 76;

    public const uint MesajCommandAck = 77;

    public const uint MesajBatteryStatus = 147;

    public const uint MesajStatustext = 253;

    public const uint MesajEscStatus = 291;

    public const uint MesajActuatorOutputStatus = 375;

    public const uint MesajEscTelemetry1To4 = 11030;

    public const ushort KomutDoMotorTest = 209;

    public const ushort KomutComponentArmDisarm = 400;

    public const ushort KomutSetMessageInterval = 511;

    public const byte MavTypeGcs = 6;

    public const byte MavAutopilotInvalid = 8;

    public const byte MavStateActive = 4;

    public const byte MavSonucKabulEdildi = 0;

    public const byte MavSonucGeciciRed = 1;

    public const byte MavSonucReddedildi = 2;

    public const byte MavSonucDesteklenmiyor = 3;

    public const byte MavSonucBasarisiz = 4;

    public const byte MavSonucDevamEdiyor = 5;

    public const byte MavSonucIptalEdildi = 6;
}
