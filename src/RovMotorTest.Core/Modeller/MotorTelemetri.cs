namespace RovMotorTest.Core.Modeller;

public sealed record MotorTelemetri(
    int MotorNo,
    double? PwmUs,
    double? Rpm,
    double? AkimA,
    double? VoltajV,
    DateTimeOffset Zaman);
