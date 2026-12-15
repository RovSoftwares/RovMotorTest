using System.Net;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class TestAyarlari
{
    public BaglantiTuru BaglantiTuru { get; set; } = BaglantiTuru.Udp;

    public string IpAdresi { get; set; } = "192.168.2.2";

    public int UdpPort { get; set; } = 14550;

    public int UdpYerelPort { get; set; } = 14550;

    public int TcpPort { get; set; } = 5760;

    public string ComPort { get; set; } = "COM3";

    public int BaudRate { get; set; } = 57600;

    public KomutYontemi KomutYontemi { get; set; } = KomutYontemi.DoMotorTest;

    public int HedefSistem { get; set; } = 1;

    public int HedefBilesen { get; set; } = 1;

    public List<MotorAyar> Motorlar { get; set; } = VarsayilanMotorlar();

    public double RampaHiziYuzdeSaniye { get; set; } = 25;

    public int KomutGonderimHz { get; set; } = 10;

    public int PwmNotrUs { get; set; } = 1500;

    public int PwmAralikUs { get; set; } = 400;

    public double MaksAkimA { get; set; } = 30;

    public double MinVoltajV { get; set; } = 10;

    public double MaksVoltajV { get; set; } = 30;

    public int LimitAsimSuresiMs { get; set; } = 300;

    public int FailsafeKomutMs { get; set; } = 500;

    public int HeartbeatZamanAsimiMs { get; set; } = 3000;

    public int AktifTelemetriZamanAsimiMs { get; set; } = 1000;

    public int YenidenBaglanmaAraligiMs { get; set; } = 2000;

    public int DurdurmaKilitSaniye { get; set; } = 10;

    public int KontrolDongusuZamanAsimiMs { get; set; } = 1500;

    public OtomatikTestAyari OtomatikTest { get; set; } = new();

    public SaglikAyarlari Saglik { get; set; } = new();

    public static List<MotorAyar> VarsayilanMotorlar()
    {
        return
        [
            new MotorAyar
            {
                MotorNo = 1,
                Ad = "Sol",
                MavlinkMotorNo = 1,
                RcKanal = 1,
                EscIndex = 0,
                AktuatorIndex = 0
            },
            new MotorAyar
            {
                MotorNo = 2,
                Ad = "Sağ",
                MavlinkMotorNo = 2,
                RcKanal = 2,
                EscIndex = 1,
                AktuatorIndex = 1
            }
        ];
    }

    public TestAyarlari Kopyala()
    {
        return new TestAyarlari
        {
            BaglantiTuru = BaglantiTuru,
            IpAdresi = IpAdresi,
            UdpPort = UdpPort,
            UdpYerelPort = UdpYerelPort,
            TcpPort = TcpPort,
            ComPort = ComPort,
            BaudRate = BaudRate,
            KomutYontemi = KomutYontemi,
            HedefSistem = HedefSistem,
            HedefBilesen = HedefBilesen,
            Motorlar = Motorlar?
                .Where(m => m is not null)
                .Select(m => m.Kopyala())
                .ToList() ?? VarsayilanMotorlar(),
            RampaHiziYuzdeSaniye = RampaHiziYuzdeSaniye,
            KomutGonderimHz = KomutGonderimHz,
            PwmNotrUs = PwmNotrUs,
            PwmAralikUs = PwmAralikUs,
            MaksAkimA = MaksAkimA,
            MinVoltajV = MinVoltajV,
            MaksVoltajV = MaksVoltajV,
            LimitAsimSuresiMs = LimitAsimSuresiMs,
            FailsafeKomutMs = FailsafeKomutMs,
            HeartbeatZamanAsimiMs = HeartbeatZamanAsimiMs,
            AktifTelemetriZamanAsimiMs = AktifTelemetriZamanAsimiMs,
            YenidenBaglanmaAraligiMs = YenidenBaglanmaAraligiMs,
            DurdurmaKilitSaniye = DurdurmaKilitSaniye,
            KontrolDongusuZamanAsimiMs = KontrolDongusuZamanAsimiMs,
            OtomatikTest = OtomatikTest?.Kopyala() ?? new OtomatikTestAyari(),
            Saglik = Saglik?.Kopyala() ?? new SaglikAyarlari()
        };
    }

    public List<string> Dogrula()
    {
        var hatalar = new List<string>();

        if (BaglantiTuru is BaglantiTuru.Udp or BaglantiTuru.Tcp)
        {
            if (!GecerliAgAdresiMi(IpAdresi, BaglantiTuru == BaglantiTuru.Tcp))
            {
                hatalar.Add("Geçerli bir IP adresi veya yerel alan adı (ör. 192.168.2.2 veya jetson.local) girin.");
            }

            if (BaglantiTuru == BaglantiTuru.Udp)
            {
                if (UdpPort is < 1 or > 65535)
                {
                    hatalar.Add("UDP hedef portu 1-65535 arasında olmalıdır.");
                }

                if (UdpYerelPort is < 1 or > 65535)
                {
                    hatalar.Add("UDP yerel portu 1-65535 arasında olmalıdır.");
                }
            }
            else if (TcpPort is < 1 or > 65535)
            {
                hatalar.Add("TCP portu 1-65535 arasında olmalıdır.");
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(ComPort))
            {
                hatalar.Add("Seri port adı boş olamaz.");
            }

            if (BaudRate is < 1200 or > 921600)
            {
                hatalar.Add("Baud hızı 1200-921600 arasında olmalıdır.");
            }
        }

        if (Motorlar is null || Motorlar.Count != 2 || Motorlar.Any(m => m is null))
        {
            hatalar.Add("Tam olarak 2 motor tanımlı olmalıdır.");
        }
        else
        {
            if (Motorlar.Select(m => m.MotorNo).Distinct().Count() != 2)
            {
                hatalar.Add("Motor numaraları 1 ve 2 olmalıdır.");
            }

            if (Motorlar.Select(m => m.MavlinkMotorNo).Distinct().Count() != 2)
            {
                hatalar.Add("MAVLink motor numaraları birbirinden farklı olmalıdır.");
            }

            if (Motorlar.Select(m => m.RcKanal).Distinct().Count() != 2)
            {
                hatalar.Add("RC kanalları birbirinden farklı olmalıdır.");
            }

            foreach (var motor in Motorlar)
            {
                if (motor.MotorNo is < 1 or > 2)
                {
                    hatalar.Add("Motor numarası 1 veya 2 olmalıdır.");
                }

                if (string.IsNullOrWhiteSpace(motor.Ad))
                {
                    hatalar.Add($"Motor {motor.MotorNo} adı boş olamaz.");
                }

                if (motor.MavlinkMotorNo is < 1 or > 255)
                {
                    hatalar.Add($"Motor {motor.MotorNo} MAVLink motor numarası 1-255 arasında olmalıdır.");
                }

                if (motor.RcKanal is < 1 or > 8)
                {
                    hatalar.Add($"Motor {motor.MotorNo} RC kanalı 1-8 arasında olmalıdır.");
                }

                if (motor.EscIndex is < 0 or > 60)
                {
                    hatalar.Add($"Motor {motor.MotorNo} ESC indeksi 0-60 arasında olmalıdır.");
                }

                if (motor.AktuatorIndex is < 0 or > 31)
                {
                    hatalar.Add($"Motor {motor.MotorNo} aktüatör indeksi 0-31 arasında olmalıdır.");
                }
            }
        }

        if (RampaHiziYuzdeSaniye is < 1 or > 200)
        {
            hatalar.Add("Rampa hızı %1-%200/s arasında olmalıdır.");
        }

        if (KomutGonderimHz is < 1 or > 50)
        {
            hatalar.Add("Komut gönderim hızı 1-50 Hz arasında olmalıdır.");
        }

        if (PwmNotrUs is < 800 or > 2200)
        {
            hatalar.Add("PWM nötr değeri 800-2200 µs arasında olmalıdır.");
        }

        if (PwmAralikUs is < 50 or > 600)
        {
            hatalar.Add("PWM aralığı 50-600 µs arasında olmalıdır.");
        }

        if (MaksAkimA is < 1 or > 500)
        {
            hatalar.Add("Maksimum akım 1-500 A arasında olmalıdır.");
        }

        if (MinVoltajV is < 0 or > 200)
        {
            hatalar.Add("Minimum voltaj 0-200 V arasında olmalıdır.");
        }

        if (MaksVoltajV <= MinVoltajV || MaksVoltajV > 200)
        {
            hatalar.Add("Maksimum voltaj, minimum voltajdan büyük ve 200 V'tan küçük olmalıdır.");
        }

        if (OtomatikTest?.Adimlar is null ||
            OtomatikTest.Adimlar.Count == 0 ||
            OtomatikTest.Adimlar.Any(a => a is null))
        {
            hatalar.Add("Otomatik test en az bir adım içermelidir.");
        }

        if (Saglik is null)
        {
            hatalar.Add("Sağlık ayarları boş olamaz.");
        }

        return hatalar;
    }

    public void NormalizeEt()
    {
        BaglantiTuru = Enum.IsDefined(BaglantiTuru) ? BaglantiTuru : BaglantiTuru.Udp;
        KomutYontemi = Enum.IsDefined(KomutYontemi) ? KomutYontemi : KomutYontemi.DoMotorTest;
        IpAdresi = string.IsNullOrWhiteSpace(IpAdresi) ? "192.168.2.2" : IpAdresi.Trim();
        UdpPort = Math.Clamp(UdpPort, 1, 65535);
        UdpYerelPort = Math.Clamp(UdpYerelPort, 1, 65535);
        TcpPort = Math.Clamp(TcpPort, 1, 65535);
        ComPort = string.IsNullOrWhiteSpace(ComPort) ? "COM3" : ComPort.Trim();
        BaudRate = Math.Clamp(BaudRate, 1200, 921600);
        HedefSistem = Math.Clamp(HedefSistem, 0, 255);
        HedefBilesen = Math.Clamp(HedefBilesen, 0, 255);

        Motorlar ??= VarsayilanMotorlar();
        var temizMotorlar = new List<MotorAyar>();
        foreach (var numara in new[] { 1, 2 })
        {
            var mevcut = Motorlar.FirstOrDefault(m => m is not null && m.MotorNo == numara);
            if (mevcut is null)
            {
                mevcut = VarsayilanMotorlar().First(m => m.MotorNo == numara);
            }

            mevcut.MotorNo = numara;
            mevcut.Ad = string.IsNullOrWhiteSpace(mevcut.Ad)
                ? (numara == 1 ? "Sol" : "Sağ")
                : mevcut.Ad.Trim();
            mevcut.MavlinkMotorNo = Math.Clamp(mevcut.MavlinkMotorNo, 1, 255);
            mevcut.RcKanal = Math.Clamp(mevcut.RcKanal, 1, 8);
            mevcut.EscIndex = Math.Clamp(mevcut.EscIndex, 0, 60);
            mevcut.AktuatorIndex = Math.Clamp(mevcut.AktuatorIndex, 0, 31);
            temizMotorlar.Add(mevcut);
        }

        if (temizMotorlar[0].MavlinkMotorNo == temizMotorlar[1].MavlinkMotorNo)
        {
            temizMotorlar[1].MavlinkMotorNo = temizMotorlar[0].MavlinkMotorNo == 255
                ? 254
                : temizMotorlar[0].MavlinkMotorNo + 1;
        }

        if (temizMotorlar[0].RcKanal == temizMotorlar[1].RcKanal)
        {
            temizMotorlar[1].RcKanal = temizMotorlar[0].RcKanal == 8
                ? 7
                : temizMotorlar[0].RcKanal + 1;
        }

        Motorlar = temizMotorlar;

        RampaHiziYuzdeSaniye = Math.Clamp(RampaHiziYuzdeSaniye, 1, 200);
        KomutGonderimHz = Math.Clamp(KomutGonderimHz, 1, 50);
        PwmNotrUs = Math.Clamp(PwmNotrUs, 800, 2200);
        PwmAralikUs = Math.Clamp(PwmAralikUs, 50, 600);
        MaksAkimA = Math.Clamp(MaksAkimA, 1, 500);
        MinVoltajV = Math.Clamp(MinVoltajV, 0, 200);
        MaksVoltajV = Math.Clamp(MaksVoltajV, MinVoltajV + 1, 200);
        LimitAsimSuresiMs = Math.Clamp(LimitAsimSuresiMs, 0, 5000);
        FailsafeKomutMs = Math.Clamp(FailsafeKomutMs, 100, 5000);
        HeartbeatZamanAsimiMs = Math.Clamp(HeartbeatZamanAsimiMs, 500, 30000);
        AktifTelemetriZamanAsimiMs = Math.Clamp(AktifTelemetriZamanAsimiMs, 200, 10000);
        YenidenBaglanmaAraligiMs = Math.Clamp(YenidenBaglanmaAraligiMs, 200, 30000);
        DurdurmaKilitSaniye = Math.Clamp(DurdurmaKilitSaniye, 0, 300);
        KontrolDongusuZamanAsimiMs = Math.Clamp(KontrolDongusuZamanAsimiMs, 500, 10000);

        OtomatikTest ??= new OtomatikTestAyari();
        OtomatikTest.NormalizeEt();
        Saglik ??= new SaglikAyarlari();
        Saglik.NormalizeEt();
    }

    private static bool GecerliAgAdresiMi(string? adres, bool tcp)
    {
        if (string.IsNullOrWhiteSpace(adres))
        {
            return false;
        }

        var temiz = adres.Trim();
        if (IPAddress.TryParse(temiz, out var ip))
        {
            if (tcp && (IPAddress.Any.Equals(ip) || IPAddress.Broadcast.Equals(ip)))
            {
                return false;
            }

            return true;
        }

        if (string.Equals(temiz, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return temiz.Contains('.') && Uri.CheckHostName(temiz) == UriHostNameType.Dns;
    }
}
