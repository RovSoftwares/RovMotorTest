using System.Buffers.Binary;

namespace RovMotorTest.Infrastructure.Mavlink;

public static class MavlinkCodec
{
    private static readonly Dictionary<uint, byte> CrcEkleri = new()
    {
        [MavlinkSabitleri.MesajHeartbeat] = 50,
        [MavlinkSabitleri.MesajSysStatus] = 124,
        [MavlinkSabitleri.MesajServoOutputRaw] = 222,
        [MavlinkSabitleri.MesajRequestDataStream] = 148,
        [MavlinkSabitleri.MesajRcChannelsOverride] = 124,
        [MavlinkSabitleri.MesajCommandLong] = 152,
        [MavlinkSabitleri.MesajCommandAck] = 143,
        [MavlinkSabitleri.MesajBatteryStatus] = 154,
        [MavlinkSabitleri.MesajStatustext] = 83,
        [MavlinkSabitleri.MesajEscStatus] = 10,
        [MavlinkSabitleri.MesajActuatorOutputStatus] = 251,
        [MavlinkSabitleri.MesajEscTelemetry1To4] = 144
    };

    public static byte[] CerceveOlustur(uint mesajId, ReadOnlySpan<byte> yuk, ref byte sira)
    {
        if (!CrcEkleri.TryGetValue(mesajId, out var crcEk))
        {
            throw new ArgumentException($"Desteklenmeyen MAVLink mesajı: {mesajId}", nameof(mesajId));
        }

        if (yuk.Length > 255)
        {
            throw new ArgumentException("MAVLink yükü 255 baytı aşamaz.", nameof(yuk));
        }

        var cerceve = new byte[10 + yuk.Length + 2];
        cerceve[0] = MavlinkSabitleri.BaslangicBayt;
        cerceve[1] = (byte)yuk.Length;
        cerceve[2] = 0;
        cerceve[3] = 0;
        cerceve[4] = sira;
        cerceve[5] = MavlinkSabitleri.GcsSistemId;
        cerceve[6] = MavlinkSabitleri.GcsBilesenId;
        cerceve[7] = (byte)(mesajId & 0xFF);
        cerceve[8] = (byte)((mesajId >> 8) & 0xFF);
        cerceve[9] = (byte)((mesajId >> 16) & 0xFF);
        yuk.CopyTo(cerceve.AsSpan(10));

        var crc = CrcHesapla(cerceve.AsSpan(1, 9 + yuk.Length), crcEk);
        BinaryPrimitives.WriteUInt16LittleEndian(cerceve.AsSpan(10 + yuk.Length), crc);

        sira = (byte)(sira + 1);
        return cerceve;
    }

    public static ushort CrcHesapla(ReadOnlySpan<byte> veri, byte crcEk)
    {
        var crc = (ushort)0xFFFF;
        foreach (var b in veri)
        {
            crc = CrcGuncelle(crc, b);
        }

        crc = CrcGuncelle(crc, crcEk);
        return crc;
    }

    public static ushort CrcGuncelle(ushort crc, byte deger)
    {
        var tmp = (byte)(deger ^ (crc & 0xFF));
        tmp = (byte)((tmp ^ (tmp << 4)) & 0xFF);
        return (ushort)((crc >> 8) ^ (tmp << 8) ^ (tmp << 3) ^ (tmp >> 4));
    }

    public static bool CrcEkiniDene(uint mesajId, out byte crcEk)
    {
        return CrcEkleri.TryGetValue(mesajId, out crcEk);
    }

    public static byte[] CerceveOlusturV1(uint mesajId, ReadOnlySpan<byte> yuk, ref byte sira, byte sistemId = MavlinkSabitleri.GcsSistemId, byte bilesenId = MavlinkSabitleri.GcsBilesenId)
    {
        if (mesajId > 255)
        {
            throw new ArgumentException("MAVLink v1 yalnızca 0-255 arası mesaj kimliklerini destekler.", nameof(mesajId));
        }

        if (!CrcEkleri.TryGetValue(mesajId, out var crcEk))
        {
            throw new ArgumentException($"Desteklenmeyen MAVLink mesajı: {mesajId}", nameof(mesajId));
        }

        if (yuk.Length > 255)
        {
            throw new ArgumentException("MAVLink yükü 255 baytı aşamaz.", nameof(yuk));
        }

        var cerceve = new byte[6 + yuk.Length + 2];
        cerceve[0] = MavlinkSabitleri.BaslangicBaytV1;
        cerceve[1] = (byte)yuk.Length;
        cerceve[2] = sira;
        cerceve[3] = sistemId;
        cerceve[4] = bilesenId;
        cerceve[5] = (byte)mesajId;
        yuk.CopyTo(cerceve.AsSpan(6));

        var crc = CrcHesapla(cerceve.AsSpan(1, 5 + yuk.Length), crcEk);
        BinaryPrimitives.WriteUInt16LittleEndian(cerceve.AsSpan(6 + yuk.Length), crc);

        sira = (byte)(sira + 1);
        return cerceve;
    }
}
