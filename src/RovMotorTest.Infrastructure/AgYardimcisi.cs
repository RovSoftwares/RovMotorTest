using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Infrastructure;

public sealed record AgArayuzBilgisi(string Ad, string Tur, string IpAdresi, string AltAgMaskesi, bool EthernetMi);

public sealed record BaglantiTestSonucu(bool Basarili, string Mesaj);

public static class AgYardimcisi
{
    public static IReadOnlyList<AgArayuzBilgisi> YerelAgArayuzleri()
    {
        var sonuc = new List<AgArayuzBilgisi>();
        try
        {
            foreach (var ag in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ag.OperationalStatus != OperationalStatus.Up ||
                    ag.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                var ozellikler = ag.GetIPProperties();
                foreach (var adres in ozellikler.UnicastAddresses)
                {
                    if (adres.Address.AddressFamily != AddressFamily.InterNetwork)
                    {
                        continue;
                    }

                    var ethernetMi = ag.NetworkInterfaceType is
                        NetworkInterfaceType.Ethernet or
                        NetworkInterfaceType.GigabitEthernet or
                        NetworkInterfaceType.FastEthernetT or
                        NetworkInterfaceType.FastEthernetFx or
                        NetworkInterfaceType.Ethernet3Megabit;

                    sonuc.Add(new AgArayuzBilgisi(
                        ag.Name,
                        ethernetMi ? "Ethernet" : ag.NetworkInterfaceType.ToString(),
                        adres.Address.ToString(),
                        adres.IPv4Mask?.ToString() ?? "255.255.255.0",
                        ethernetMi));
                }
            }
        }
        catch
        {
        }

        return sonuc
            .OrderByDescending(x => x.EthernetMi)
            .ThenBy(x => x.Ad, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static async Task<IPAddress?> AdresCozumleAsync(string ipVeyaAlanAdi, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(ipVeyaAlanAdi))
        {
            return null;
        }

        var temiz = ipVeyaAlanAdi.Trim();
        if (IPAddress.TryParse(temiz, out var dogrudan))
        {
            return dogrudan;
        }

        try
        {
            var adresler = await Dns.GetHostAddressesAsync(temiz, token).ConfigureAwait(false);
            return adresler.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
                   ?? adresler.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    public static async Task<BaglantiTestSonucu> BaglantiTestiYapAsync(
        BaglantiTuru tur,
        string ipVeyaAlanAdi,
        int port,
        int yerelUdpPort,
        CancellationToken token = default)
    {
        if (tur == BaglantiTuru.Seri)
        {
            return new BaglantiTestSonucu(true, "Seri port seçili; bağlantı açıldığında doğrudan denenir.");
        }

        if (tur == BaglantiTuru.Udp &&
            (string.Equals(ipVeyaAlanAdi?.Trim(), "0.0.0.0", StringComparison.Ordinal) ||
             string.Equals(ipVeyaAlanAdi?.Trim(), "255.255.255.255", StringComparison.Ordinal)))
        {
            try
            {
                using var soket = new UdpClient();
                soket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                soket.Client.Bind(new IPEndPoint(IPAddress.Any, yerelUdpPort));
                return new BaglantiTestSonucu(true, $"Yerel UDP {yerelUdpPort} portu dinlemeye hazır (otomatik araç bulma).");
            }
            catch (Exception ex)
            {
                return new BaglantiTestSonucu(false, $"Yerel UDP {yerelUdpPort} portu açılamadı: {ex.Message}");
            }
        }

        var adres = await AdresCozumleAsync(ipVeyaAlanAdi ?? string.Empty, token).ConfigureAwait(false);
        if (adres is null)
        {
            return new BaglantiTestSonucu(false, $"Adres çözümlenemedi: {ipVeyaAlanAdi}");
        }

        if (tur == BaglantiTuru.Tcp)
        {
            try
            {
                using var tcp = new TcpClient();
                using var zamanAsimi = CancellationTokenSource.CreateLinkedTokenSource(token);
                zamanAsimi.CancelAfter(2000);
                await tcp.ConnectAsync(adres, port, zamanAsimi.Token).ConfigureAwait(false);
                return new BaglantiTestSonucu(true, $"TCP bağlantısı başarılı: {adres}:{port}");
            }
            catch (Exception ex)
            {
                return new BaglantiTestSonucu(false, $"TCP bağlantı hatası ({adres}:{port}): {ex.Message}");
            }
        }

        try
        {
            using var ping = new Ping();
            var yanit = await ping.SendPingAsync(adres, 1500).ConfigureAwait(false);
            if (yanit.Status == IPStatus.Success)
            {
                return new BaglantiTestSonucu(true, $"Cihaz erişilebilir ({adres}, {yanit.RoundtripTime} ms).");
            }

            return new BaglantiTestSonucu(
                false,
                $"Ping yanıtı alınamadı ({adres}: {yanit.Status}). Bazı cihazlar ping'i engelleyebilir; kablo ve alt ağı kontrol edin.");
        }
        catch (Exception ex)
        {
            return new BaglantiTestSonucu(false, $"Ağ testi başarısız ({adres}): {ex.Message}");
        }
    }
}
