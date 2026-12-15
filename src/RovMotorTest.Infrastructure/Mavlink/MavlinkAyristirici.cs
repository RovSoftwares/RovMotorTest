using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RovMotorTest.Infrastructure.Mavlink;

public sealed class MavlinkAyristirici
{
    private const int AzamiTampon = 65536;
    private readonly List<byte> _tampon = new();

    public IReadOnlyList<MavlinkCerceve> Besle(ReadOnlySpan<byte> veri)
    {
        if (veri.IsEmpty)
        {
            return Array.Empty<MavlinkCerceve>();
        }

        _tampon.AddRange(veri.ToArray());
        if (_tampon.Count > AzamiTampon)
        {
            _tampon.RemoveRange(0, _tampon.Count - AzamiTampon);
        }

        var cerceveler = new List<MavlinkCerceve>();

        while (true)
        {
            var span = CollectionsMarshal.AsSpan(_tampon);
            var baslangic = span.IndexOf(MavlinkSabitleri.BaslangicBayt);
            if (baslangic < 0)
            {
                _tampon.Clear();
                break;
            }

            if (baslangic > 0)
            {
                _tampon.RemoveRange(0, baslangic);
                span = CollectionsMarshal.AsSpan(_tampon);
            }

            if (span.Length < 12)
            {
                break;
            }

            var yukUzunlugu = span[1];
            if ((span[2] & 0b1111_1110) != 0)
            {
                _tampon.RemoveRange(0, 1);
                continue;
            }

            var imzali = (span[2] & 0b0000_0001) != 0;
            var cerceveUzunlugu = 10 + yukUzunlugu + 2 + (imzali ? 13 : 0);
            if (span.Length < cerceveUzunlugu)
            {
                break;
            }

            var mesajId = (uint)(span[7] | (span[8] << 8) | (span[9] << 16));
            if (!MavlinkCodec.CrcEkiniDene(mesajId, out var crcEk))
            {
                _tampon.RemoveRange(0, 1);
                continue;
            }

            var hesaplanan = MavlinkCodec.CrcHesapla(span.Slice(1, 9 + yukUzunlugu), crcEk);
            var beklenen = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(10 + yukUzunlugu, 2));
            if (hesaplanan != beklenen)
            {
                _tampon.RemoveRange(0, 1);
                continue;
            }

            var yuk = span.Slice(10, yukUzunlugu).ToArray();
            cerceveler.Add(new MavlinkCerceve(mesajId, span[5], span[6], span[4], yuk));
            _tampon.RemoveRange(0, cerceveUzunlugu);
        }

        return cerceveler;
    }
}
