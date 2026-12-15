using System.Buffers.Binary;

namespace RovMotorTest.Infrastructure.Mavlink;

public sealed record ActuatorOutputStatus(ulong ZamanUs, uint Aktif, float[] Aktuatorler);

public sealed record EscStatus(byte Index, int[] Rpm, float[] Voltaj, float[] Akim);

public sealed record ServoOutputRaw(uint ZamanUs, byte Port, ushort[] Pwm);

public static class MavlinkYuku
{
    public static byte[] Heartbeat()
    {
        var yuk = new byte[9];
        BinaryPrimitives.WriteUInt32LittleEndian(yuk.AsSpan(0), 0);
        yuk[4] = MavlinkSabitleri.MavTypeGcs;
        yuk[5] = MavlinkSabitleri.MavAutopilotInvalid;
        yuk[6] = 0;
        yuk[7] = MavlinkSabitleri.MavStateActive;
        yuk[8] = 3;
        return yuk;
    }

    public static byte[] CommandLong(
        int hedefSistem,
        int hedefBilesen,
        ushort komut,
        float p1 = 0,
        float p2 = 0,
        float p3 = 0,
        float p4 = 0,
        float p5 = 0,
        float p6 = 0,
        float p7 = 0)
    {
        var yuk = new byte[33];
        YazSingle(yuk.AsSpan(0), p1);
        YazSingle(yuk.AsSpan(4), p2);
        YazSingle(yuk.AsSpan(8), p3);
        YazSingle(yuk.AsSpan(12), p4);
        YazSingle(yuk.AsSpan(16), p5);
        YazSingle(yuk.AsSpan(20), p6);
        YazSingle(yuk.AsSpan(24), p7);
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(28), komut);
        yuk[30] = (byte)Math.Clamp(hedefSistem, 0, 255);
        yuk[31] = (byte)Math.Clamp(hedefBilesen, 0, 255);
        yuk[32] = 0;
        return yuk;
    }

    public static byte[] RcChannelsOverride(int hedefSistem, int hedefBilesen, IReadOnlyList<ushort> pwm)
    {
        if (pwm.Count > 8)
        {
            throw new ArgumentException("En fazla 8 RC kanalı destekleniyor.", nameof(pwm));
        }

        var yuk = new byte[18];
        for (var i = 0; i < pwm.Count; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(i * 2), pwm[i]);
        }

        yuk[16] = (byte)Math.Clamp(hedefSistem, 0, 255);
        yuk[17] = (byte)Math.Clamp(hedefBilesen, 0, 255);
        return yuk;
    }

    public static byte[] SetMessageInterval(int hedefSistem, int hedefBilesen, uint mesajId, float aralikUs)
    {
        return CommandLong(
            hedefSistem,
            hedefBilesen,
            MavlinkSabitleri.KomutSetMessageInterval,
            mesajId,
            aralikUs);
    }

    public static byte[] Disarm(int hedefSistem, int hedefBilesen)
    {
        return CommandLong(
            hedefSistem,
            hedefBilesen,
            MavlinkSabitleri.KomutComponentArmDisarm,
            0);
    }

    public static byte[] DoMotorTest(
        int hedefSistem,
        int hedefBilesen,
        int mavlinkMotorNo,
        double yuzde,
        float zamanAsimiSn = 1.0f)
    {
        return CommandLong(
            hedefSistem,
            hedefBilesen,
            MavlinkSabitleri.KomutDoMotorTest,
            mavlinkMotorNo,
            0,
            (float)yuzde,
            zamanAsimiSn,
            1,
            0,
            0);
    }

    public static (ushort Komut, byte Sonuc) CommandAckAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 3)
        {
            return (0, 0);
        }

        return (BinaryPrimitives.ReadUInt16LittleEndian(yuk), yuk[2]);
    }

    public static ActuatorOutputStatus? ActuatorOutputStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 140)
        {
            return null;
        }

        var zaman = BinaryPrimitives.ReadUInt64LittleEndian(yuk);
        var aktif = BinaryPrimitives.ReadUInt32LittleEndian(yuk.Slice(8));
        var aktuatorler = new float[32];
        for (var i = 0; i < 32; i++)
        {
            aktuatorler[i] = OkuSingle(yuk.Slice(12 + i * 4));
        }

        return new ActuatorOutputStatus(zaman, aktif, aktuatorler);
    }

    public static EscStatus? EscStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 57)
        {
            return null;
        }

        var rpm = new int[4];
        var voltaj = new float[4];
        var akim = new float[4];
        for (var i = 0; i < 4; i++)
        {
            rpm[i] = BinaryPrimitives.ReadInt32LittleEndian(yuk.Slice(8 + i * 4));
            voltaj[i] = OkuSingle(yuk.Slice(24 + i * 4));
            akim[i] = OkuSingle(yuk.Slice(40 + i * 4));
        }

        return new EscStatus(yuk[56], rpm, voltaj, akim);
    }

    public static ServoOutputRaw? ServoOutputRawAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 21)
        {
            return null;
        }

        var pwm = new ushort[16];
        for (var i = 0; i < 8; i++)
        {
            pwm[i] = BinaryPrimitives.ReadUInt16LittleEndian(yuk.Slice(i * 2));
        }

        var zaman = BinaryPrimitives.ReadUInt32LittleEndian(yuk.Slice(16));
        var port = yuk[20];

        if (yuk.Length >= 37)
        {
            for (var i = 0; i < 8; i++)
            {
                pwm[8 + i] = BinaryPrimitives.ReadUInt16LittleEndian(yuk.Slice(21 + i * 2));
            }
        }

        return new ServoOutputRaw(zaman, port, pwm);
    }

    private static void YazSingle(Span<byte> hedef, float deger)
    {
        BinaryPrimitives.WriteInt32LittleEndian(hedef, BitConverter.SingleToInt32Bits(deger));
    }

    private static float OkuSingle(ReadOnlySpan<byte> kaynak)
    {
        return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(kaynak));
    }
}
