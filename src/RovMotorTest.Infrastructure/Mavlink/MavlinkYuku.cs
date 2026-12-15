using System.Buffers.Binary;
using System.Text;

namespace RovMotorTest.Infrastructure.Mavlink;

public sealed record ActuatorOutputStatus(ulong ZamanUs, uint Aktif, float[] Aktuatorler);

public sealed record EscStatus(byte Index, int[] Rpm, float[] Voltaj, float[] Akim);

public sealed record ServoOutputRaw(uint ZamanUs, byte Port, ushort[] Pwm);

public sealed record HeartbeatBilgisi(byte AracTuru, byte Otopilot, byte TemelMod, byte SistemDurumu)
{
    public bool Armli => (TemelMod & 0x80) != 0;
}

public sealed record BataryaDurumu(double? VoltajV, double? AkimA);

public sealed record EscTelemetri1To4(double?[] VoltajV, double?[] AkimA, int?[] Rpm);

public sealed record StatusTextMesaji(byte Seviye, string Metin);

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

    public static byte[] RequestDataStream(
        int hedefSistem,
        int hedefBilesen,
        byte streamId,
        ushort hizHz,
        byte baslatDurdur)
    {
        var yuk = new byte[6];
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(0), hizHz);
        yuk[2] = (byte)Math.Clamp(hedefSistem, 0, 255);
        yuk[3] = (byte)Math.Clamp(hedefBilesen, 0, 255);
        yuk[4] = streamId;
        yuk[5] = baslatDurdur;
        return yuk;
    }

    public static byte[] RcChannelsOverride(int hedefSistem, int hedefBilesen, IReadOnlyList<ushort> pwm)
    {
        if (pwm.Count > 8)
        {
            throw new ArgumentException("En fazla 8 RC kanalı destekleniyor.", nameof(pwm));
        }

        var yuk = new byte[18];
        for (var i = 0; i < 8; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(
                yuk.AsSpan(i * 2),
                i < pwm.Count ? pwm[i] : ushort.MaxValue);
        }

        yuk[16] = (byte)Math.Clamp(hedefSistem, 0, 255);
        yuk[17] = (byte)Math.Clamp(hedefBilesen, 0, 255);
        return yuk;
    }

    public static byte[] RcChannelsRelease(int hedefSistem, int hedefBilesen)
    {
        var serbest = new ushort[8];
        Array.Fill(serbest, ushort.MaxValue);
        return RcChannelsOverride(hedefSistem, hedefBilesen, serbest);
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

    public static byte[] DoMotorTestPwm(
        int hedefSistem,
        int hedefBilesen,
        int mavlinkMotorNo,
        double pwmUs,
        float zamanAsimiSn = 1.0f)
    {
        return CommandLong(
            hedefSistem,
            hedefBilesen,
            MavlinkSabitleri.KomutDoMotorTest,
            mavlinkMotorNo,
            1,
            (float)pwmUs,
            zamanAsimiSn,
            1,
            0,
            0);
    }

    public static HeartbeatBilgisi? HeartbeatAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 5)
        {
            return null;
        }

        Span<byte> t = stackalloc byte[9];
        KopyalaTampon(yuk, t);
        return new HeartbeatBilgisi(t[4], t[5], t[6], t[7]);
    }

    public static (ushort Komut, byte Sonuc) CommandAckAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 2)
        {
            return (0, 0);
        }

        Span<byte> t = stackalloc byte[10];
        KopyalaTampon(yuk, t);
        return (BinaryPrimitives.ReadUInt16LittleEndian(t), t[2]);
    }

    public static BataryaDurumu? SysStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        double? voltaj = null;
        double? akim = null;

        if (yuk.Length >= 16)
        {
            var mv = BinaryPrimitives.ReadUInt16LittleEndian(yuk.Slice(14));
            if (mv is > 0 and < ushort.MaxValue)
            {
                voltaj = mv / 1000.0;
            }
        }

        if (yuk.Length >= 18)
        {
            var ca = BinaryPrimitives.ReadInt16LittleEndian(yuk.Slice(16));
            if (ca >= 0)
            {
                akim = ca / 100.0;
            }
        }

        return voltaj is null && akim is null ? null : new BataryaDurumu(voltaj, akim);
    }

    public static BataryaDurumu? BatteryStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        double? voltaj = null;

        var hucreSayisi = Math.Clamp((Math.Min(yuk.Length, 30) - 10) / 2, 0, 10);
        var toplamMv = 0L;
        var gecerliHucre = 0;
        for (var i = 0; i < hucreSayisi; i++)
        {
            var hucreMv = BinaryPrimitives.ReadUInt16LittleEndian(yuk.Slice(10 + i * 2));
            if (hucreMv is > 0 and < ushort.MaxValue)
            {
                toplamMv += hucreMv;
                gecerliHucre++;
            }
        }

        if (gecerliHucre > 0)
        {
            voltaj = toplamMv / 1000.0;
        }

        double? akim = null;
        if (yuk.Length >= 32)
        {
            var ca = BinaryPrimitives.ReadInt16LittleEndian(yuk.Slice(30));
            if (ca >= 0)
            {
                akim = ca / 100.0;
            }
        }

        return voltaj is null && akim is null ? null : new BataryaDurumu(voltaj, akim);
    }

    public static StatusTextMesaji? StatustextAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 2)
        {
            return null;
        }

        var uzunluk = Math.Min(50, yuk.Length - 1);
        var ham = yuk.Slice(1, uzunluk);
        var sifir = ham.IndexOf((byte)0);
        if (sifir >= 0)
        {
            ham = ham.Slice(0, sifir);
        }

        var metin = Encoding.ASCII.GetString(ham).Trim();
        return string.IsNullOrWhiteSpace(metin)
            ? null
            : new StatusTextMesaji(yuk[0], metin);
    }

    public static ActuatorOutputStatus? ActuatorOutputStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 12)
        {
            return null;
        }

        Span<byte> t = stackalloc byte[140];
        KopyalaTampon(yuk, t);

        var zaman = BinaryPrimitives.ReadUInt64LittleEndian(t);
        var aktif = BinaryPrimitives.ReadUInt32LittleEndian(t.Slice(8));
        var aktuatorler = new float[32];
        for (var i = 0; i < 32; i++)
        {
            aktuatorler[i] = OkuSingle(t.Slice(12 + i * 4));
        }

        return new ActuatorOutputStatus(zaman, aktif, aktuatorler);
    }

    public static EscStatus? EscStatusAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 12)
        {
            return null;
        }

        Span<byte> t = stackalloc byte[57];
        KopyalaTampon(yuk, t);

        var rpm = new int[4];
        var voltaj = new float[4];
        var akim = new float[4];
        for (var i = 0; i < 4; i++)
        {
            rpm[i] = BinaryPrimitives.ReadInt32LittleEndian(t.Slice(8 + i * 4));
            voltaj[i] = OkuSingle(t.Slice(24 + i * 4));
            akim[i] = OkuSingle(t.Slice(40 + i * 4));
        }

        return new EscStatus(t[56], rpm, voltaj, akim);
    }

    public static EscTelemetri1To4? EscTelemetry1To4Ayristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 8)
        {
            return null;
        }

        Span<byte> t = stackalloc byte[44];
        KopyalaTampon(yuk, t);

        var voltaj = new double?[4];
        var akim = new double?[4];
        var rpm = new int?[4];

        for (var i = 0; i < 4; i++)
        {
            var cv = BinaryPrimitives.ReadUInt16LittleEndian(t.Slice(i * 2));
            var ca = BinaryPrimitives.ReadUInt16LittleEndian(t.Slice(8 + i * 2));
            var rawRpm = BinaryPrimitives.ReadUInt16LittleEndian(t.Slice(24 + i * 2));
            var sayac = BinaryPrimitives.ReadUInt16LittleEndian(t.Slice(32 + i * 2));

            if (sayac > 0 || cv > 0 || ca > 0 || rawRpm > 0)
            {
                voltaj[i] = cv > 0 ? cv / 100.0 : null;
                akim[i] = ca / 100.0;
                rpm[i] = rawRpm;
            }
        }

        return new EscTelemetri1To4(voltaj, akim, rpm);
    }

    public static string AckAciklamasi(byte sonuc)
    {
        return sonuc switch
        {
            MavlinkSabitleri.MavSonucKabulEdildi => "kabul edildi",
            MavlinkSabitleri.MavSonucGeciciRed => "geçici olarak reddedildi; araç meşgul veya hazır değil",
            MavlinkSabitleri.MavSonucReddedildi => "reddedildi; komut bu durumda kabul edilmiyor",
            MavlinkSabitleri.MavSonucDesteklenmiyor => "desteklenmiyor; otopilot yazılımı bu komutu desteklemiyor",
            MavlinkSabitleri.MavSonucBasarisiz => "başarısız oldu; araç komutu uygulayamadı",
            MavlinkSabitleri.MavSonucDevamEdiyor => "devam ediyor",
            MavlinkSabitleri.MavSonucIptalEdildi => "iptal edildi",
            7 => "komut yalnızca COMMAND_LONG ile gönderilebilir",
            8 => "komut yalnızca COMMAND_INT ile gönderilebilir",
            9 => "komut çerçeve türü desteklenmiyor",
            _ => "bilinmeyen sonuç"
        };
    }

    public static ServoOutputRaw? ServoOutputRawAyristir(ReadOnlySpan<byte> yuk)
    {
        if (yuk.Length < 4)
        {
            return null;
        }

        Span<byte> t = stackalloc byte[37];
        KopyalaTampon(yuk, t);

        var zaman = BinaryPrimitives.ReadUInt32LittleEndian(t);
        var port = t[4];

        var pwm = new ushort[16];
        for (var i = 0; i < 16; i++)
        {
            pwm[i] = BinaryPrimitives.ReadUInt16LittleEndian(t.Slice(5 + i * 2));
        }

        return new ServoOutputRaw(zaman, port, pwm);
    }

    private static void KopyalaTampon(ReadOnlySpan<byte> kaynak, Span<byte> hedef)
    {
        hedef.Clear();
        var kopyalanacak = Math.Min(kaynak.Length, hedef.Length);
        kaynak.Slice(0, kopyalanacak).CopyTo(hedef);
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
