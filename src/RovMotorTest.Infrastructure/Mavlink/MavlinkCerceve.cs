namespace RovMotorTest.Infrastructure.Mavlink;

public sealed record MavlinkCerceve(
    uint MesajId,
    byte SistemId,
    byte BilesenId,
    byte Sira,
    byte[] Yuk);
