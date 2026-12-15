using System.Buffers.Binary;
using RovMotorTest.Infrastructure.Mavlink;

namespace RovMotorTest.Tests;

public sealed class MavlinkTestleri
{
    [Fact]
    public void HeartbeatCercevesi_BilinenCrcIleUretilir()
    {
        byte sira = 0;

        var cerceve = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajHeartbeat,
            MavlinkYuku.Heartbeat(),
            ref sira);

        Assert.Equal(21, cerceve.Length);
        Assert.Equal(0xFD, cerceve[0]);
        Assert.Equal(9, cerceve[1]);
        Assert.Equal(0, cerceve[4]);
        Assert.Equal(MavlinkSabitleri.GcsSistemId, cerceve[5]);
        Assert.Equal(MavlinkSabitleri.GcsBilesenId, cerceve[6]);
        Assert.Equal(61, cerceve[^2]);
        Assert.Equal(72, cerceve[^1]);
        Assert.Equal(1, sira);
    }

    [Fact]
    public void DoMotorTestCercevesi_BilinenCrcVeAlanlarlaUretilir()
    {
        var yuk = MavlinkYuku.DoMotorTest(1, 1, 2, 50);
        byte sira = 0;

        var cerceve = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajCommandLong,
            yuk,
            ref sira);

        Assert.Equal(45, cerceve.Length);
        Assert.Equal(2f, BitConverter.ToSingle(yuk, 0));
        Assert.Equal(50f, BitConverter.ToSingle(yuk, 8));
        Assert.Equal(1f, BitConverter.ToSingle(yuk, 12));
        Assert.Equal(MavlinkSabitleri.KomutDoMotorTest, BinaryPrimitives.ReadUInt16LittleEndian(yuk.AsSpan(28)));
        Assert.Equal(1, yuk[30]);
        Assert.Equal(1, yuk[31]);
        Assert.Equal(135, cerceve[^2]);
        Assert.Equal(218, cerceve[^1]);
    }

    [Fact]
    public void Ayristirici_UretilenCerceveyi_GeriOkur()
    {
        var yuk = MavlinkYuku.Heartbeat();
        byte sira = 7;
        var cerceve = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajHeartbeat,
            yuk,
            ref sira);
        var ayristirici = new MavlinkAyristirici();

        var sonuc = ayristirici.Besle(cerceve);

        var okunan = Assert.Single(sonuc);
        Assert.Equal(MavlinkSabitleri.MesajHeartbeat, okunan.MesajId);
        Assert.Equal(MavlinkSabitleri.GcsSistemId, okunan.SistemId);
        Assert.Equal(MavlinkSabitleri.GcsBilesenId, okunan.BilesenId);
        Assert.Equal(7, okunan.Sira);
        Assert.Equal(yuk, okunan.Yuk);
    }

    [Fact]
    public void Ayristirici_CopVeridenSonra_CerceveyiBulur()
    {
        var yuk = MavlinkYuku.Heartbeat();
        byte sira = 0;
        var cerceve = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajHeartbeat,
            yuk,
            ref sira);
        var ayristirici = new MavlinkAyristirici();
        var cop = new byte[] { 1, 2, 3, 0xFE, 0xFD, 9, 8 };

        var ilk = ayristirici.Besle(cop);
        var ikinci = ayristirici.Besle(cerceve.AsSpan(0, 10).ToArray());
        var ucuncu = ayristirici.Besle(cerceve.AsSpan(10).ToArray());

        Assert.Empty(ilk);
        Assert.Empty(ikinci);
        var okunan = Assert.Single(ucuncu);
        Assert.Equal(MavlinkSabitleri.MesajHeartbeat, okunan.MesajId);
    }

    [Fact]
    public void Ayristirici_BozukCrcIleCerceveyiReddeder()
    {
        var yuk = MavlinkYuku.Heartbeat();
        byte sira = 0;
        var cerceve = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajHeartbeat,
            yuk,
            ref sira);
        cerceve[10] ^= 0xFF;
        var ayristirici = new MavlinkAyristirici();

        var sonuc = ayristirici.Besle(cerceve);

        Assert.Empty(sonuc);
    }

    [Fact]
    public void BitisikIkiCerceve_Ayristirilir()
    {
        byte sira = 0;
        var birinci = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajHeartbeat,
            MavlinkYuku.Heartbeat(),
            ref sira);
        var ikinci = MavlinkCodec.CerceveOlustur(
            MavlinkSabitleri.MesajCommandLong,
            MavlinkYuku.SetMessageInterval(1, 1, MavlinkSabitleri.MesajServoOutputRaw, 100_000),
            ref sira);
        var birlesik = birinci.Concat(ikinci).ToArray();
        var ayristirici = new MavlinkAyristirici();

        var sonuc = ayristirici.Besle(birlesik);

        Assert.Equal(2, sonuc.Count);
        Assert.Equal(MavlinkSabitleri.MesajHeartbeat, sonuc[0].MesajId);
        Assert.Equal(MavlinkSabitleri.MesajCommandLong, sonuc[1].MesajId);
    }

    [Fact]
    public void ServoOutputRaw_OnAltıKanal_Ayristirilir()
    {
        var yuk = new byte[37];
        BinaryPrimitives.WriteUInt32LittleEndian(yuk.AsSpan(0), 123);
        yuk[4] = 2;
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(5), 1500);
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(7), 1600);
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(21), 1700);

        var servo = MavlinkYuku.ServoOutputRawAyristir(yuk);

        Assert.NotNull(servo);
        Assert.Equal(1500, servo.Pwm[0]);
        Assert.Equal(1600, servo.Pwm[1]);
        Assert.Equal(1700, servo.Pwm[8]);
        Assert.Equal(123u, servo.ZamanUs);
        Assert.Equal(2, servo.Port);
    }

    [Fact]
    public void ServoOutputRaw_KisaYukte_KalanKanallarSifirKabulEdilir()
    {
        var yuk = new byte[7];
        BinaryPrimitives.WriteUInt32LittleEndian(yuk.AsSpan(0), 456);
        yuk[4] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(5), 1550);

        var servo = MavlinkYuku.ServoOutputRawAyristir(yuk);

        Assert.NotNull(servo);
        Assert.Equal(456u, servo.ZamanUs);
        Assert.Equal(1, servo.Port);
        Assert.Equal(1550, servo.Pwm[0]);
        Assert.Equal(0, servo.Pwm[1]);
        Assert.Equal(0, servo.Pwm[15]);
    }

    [Fact]
    public void RcChannelsOverride_KullanilmayanKanallariYoksayar()
    {
        var yuk = MavlinkYuku.RcChannelsOverride(1, 2, [1600, 1700]);

        Assert.Equal(18, yuk.Length);
        Assert.Equal(1600, BinaryPrimitives.ReadUInt16LittleEndian(yuk.AsSpan(0)));
        Assert.Equal(1700, BinaryPrimitives.ReadUInt16LittleEndian(yuk.AsSpan(2)));
        for (var i = 2; i < 8; i++)
        {
            Assert.Equal(
                ushort.MaxValue,
                BinaryPrimitives.ReadUInt16LittleEndian(yuk.AsSpan(i * 2)));
        }

        Assert.Equal(1, yuk[16]);
        Assert.Equal(2, yuk[17]);
    }

    [Fact]
    public void SysStatus_VoltajVeAkimAyristirilir()
    {
        var yuk = new byte[31];
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(14), 16800);
        BinaryPrimitives.WriteInt16LittleEndian(yuk.AsSpan(16), 1234);

        var durum = MavlinkYuku.SysStatusAyristir(yuk);

        Assert.NotNull(durum);
        Assert.Equal(16.8, durum.VoltajV!.Value, 3);
        Assert.Equal(12.34, durum.AkimA!.Value, 3);
    }

    [Fact]
    public void SysStatus_KisaYukte_YalnizcaMevcutAlanlarOkunur()
    {
        var voltajli = new byte[16];
        BinaryPrimitives.WriteUInt16LittleEndian(voltajli.AsSpan(14), 15000);

        var durum = MavlinkYuku.SysStatusAyristir(voltajli);

        Assert.NotNull(durum);
        Assert.Equal(15.0, durum.VoltajV!.Value, 3);
        Assert.Null(durum.AkimA);
        Assert.Null(MavlinkYuku.SysStatusAyristir(new byte[12]));
    }

    [Fact]
    public void BatteryStatus_HucreVeAkimAyristirilir()
    {
        var yuk = new byte[36];
        for (var i = 0; i < 4; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(10 + i * 2), 4000);
        }

        BinaryPrimitives.WriteInt16LittleEndian(yuk.AsSpan(30), 1050);

        var durum = MavlinkYuku.BatteryStatusAyristir(yuk);

        Assert.NotNull(durum);
        Assert.Equal(16.0, durum.VoltajV!.Value, 3);
        Assert.Equal(10.5, durum.AkimA!.Value, 3);
    }

    [Fact]
    public void BatteryStatus_KisaYukte_MevcutHucrelerOkunur()
    {
        var yuk = new byte[12];
        BinaryPrimitives.WriteUInt16LittleEndian(yuk.AsSpan(10), 3700);

        var durum = MavlinkYuku.BatteryStatusAyristir(yuk);

        Assert.NotNull(durum);
        Assert.Equal(3.7, durum.VoltajV!.Value, 3);
        Assert.Null(durum.AkimA);
    }

    [Fact]
    public void AckAciklamasi_TurkceSonucDondurur()
    {
        Assert.Contains("desteklenmiyor", MavlinkYuku.AckAciklamasi(MavlinkSabitleri.MavSonucDesteklenmiyor));
        Assert.Contains("reddedildi", MavlinkYuku.AckAciklamasi(MavlinkSabitleri.MavSonucReddedildi));
    }

    [Fact]
    public void ActuatorOutputStatus_Ayristirilir()
    {
        var yuk = new byte[140];
        BinaryPrimitives.WriteUInt64LittleEndian(yuk.AsSpan(0), 999);
        BinaryPrimitives.WriteUInt32LittleEndian(yuk.AsSpan(8), 3);
        BinaryPrimitives.WriteInt32LittleEndian(
            yuk.AsSpan(12),
            BitConverter.SingleToInt32Bits(0.5f));

        var actuator = MavlinkYuku.ActuatorOutputStatusAyristir(yuk);

        Assert.NotNull(actuator);
        Assert.Equal(999ul, actuator.ZamanUs);
        Assert.Equal(3u, actuator.Aktif);
        Assert.Equal(0.5f, actuator.Aktuatorler[0]);
        Assert.Equal(32, actuator.Aktuatorler.Length);
    }

    [Fact]
    public void EscStatus_Ayristirilir()
    {
        var yuk = new byte[57];
        BinaryPrimitives.WriteInt32LittleEndian(yuk.AsSpan(8), 4200);
        BinaryPrimitives.WriteInt32LittleEndian(
            yuk.AsSpan(24),
            BitConverter.SingleToInt32Bits(16.5f));
        BinaryPrimitives.WriteInt32LittleEndian(
            yuk.AsSpan(40),
            BitConverter.SingleToInt32Bits(12.25f));
        yuk[56] = 4;

        var esc = MavlinkYuku.EscStatusAyristir(yuk);

        Assert.NotNull(esc);
        Assert.Equal(4, esc.Index);
        Assert.Equal(4200, esc.Rpm[0]);
        Assert.Equal(16.5f, esc.Voltaj[0]);
        Assert.Equal(12.25f, esc.Akim[0]);
    }
}
