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
            var baslangicV2 = span.IndexOf(MavlinkSabitleri.BaslangicBayt);
            var baslangicV1 = span.IndexOf(MavlinkSabitleri.BaslangicBaytV1);
            var baslangic = IlkBaslangic(baslangicV1, baslangicV2);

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

            if (span[0] == MavlinkSabitleri.BaslangicBaytV1)
            {
                if (!V1CerceveIsle(span, cerceveler, out var tamamlandi))
                {
                    if (tamamlandi)
                    {
                        break;
                    }
                }

                continue;
            }

            if (!V2CerceveIsle(span, cerceveler, out var v2Tamamlandi))
            {
                if (v2Tamamlandi)
                {
                    break;
                }
            }
        }

        return cerceveler;
    }

    private bool V1CerceveIsle(ReadOnlySpan<byte> span, List<MavlinkCerceve> cerceveler, out bool yetersizVeri)
    {
        yetersizVeri = false;
        if (span.Length < 6)
        {
            yetersizVeri = true;
            return false;
        }

        uint mesajId = span[5];
        if (!MavlinkCodec.CrcEkiniDene(mesajId, out var crcEk))
        {
            _tampon.RemoveRange(0, 1);
            return false;
        }

        var yukUzunlugu = span[1];
        var cerceveUzunlugu = 6 + yukUzunlugu + 2;
        if (span.Length < cerceveUzunlugu)
        {
            yetersizVeri = true;
            return false;
        }

        var hesaplanan = MavlinkCodec.CrcHesapla(span.Slice(1, 5 + yukUzunlugu), crcEk);
        var beklenen = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(6 + yukUzunlugu, 2));
        if (hesaplanan != beklenen)
        {
            _tampon.RemoveRange(0, 1);
            return false;
        }

        var yuk = span.Slice(6, yukUzunlugu).ToArray();
        cerceveler.Add(new MavlinkCerceve(mesajId, span[3], span[4], span[2], yuk));
        _tampon.RemoveRange(0, cerceveUzunlugu);
        return true;
    }

    private bool V2CerceveIsle(ReadOnlySpan<byte> span, List<MavlinkCerceve> cerceveler, out bool yetersizVeri)
    {
        yetersizVeri = false;
        if (span.Length < 10)
        {
            yetersizVeri = true;
            return false;
        }

        if ((span[2] & 0b1111_1110) != 0)
        {
            _tampon.RemoveRange(0, 1);
            return false;
        }

        var mesajId = (uint)(span[7] | (span[8] << 8) | (span[9] << 16));
        if (!MavlinkCodec.CrcEkiniDene(mesajId, out var crcEk))
        {
            _tampon.RemoveRange(0, 1);
            return false;
        }

        var yukUzunlugu = span[1];
        var imzali = (span[2] & 0b0000_0001) != 0;
        var cerceveUzunlugu = 10 + yukUzunlugu + 2 + (imzali ? 13 : 0);
        if (span.Length < cerceveUzunlugu)
        {
            yetersizVeri = true;
            return false;
        }

        var hesaplanan = MavlinkCodec.CrcHesapla(span.Slice(1, 9 + yukUzunlugu), crcEk);
        var beklenen = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(10 + yukUzunlugu, 2));
        if (hesaplanan != beklenen)
        {
            _tampon.RemoveRange(0, 1);
            return false;
        }

        var yuk = span.Slice(10, yukUzunlugu).ToArray();
        cerceveler.Add(new MavlinkCerceve(mesajId, span[5], span[6], span[4], yuk));
        _tampon.RemoveRange(0, cerceveUzunlugu);
        return true;
    }

    private static int IlkBaslangic(int a, int b)
    {
        if (a < 0)
        {
            return b;
        }

        if (b < 0)
        {
            return a;
        }

        return Math.Min(a, b);
    }
}
