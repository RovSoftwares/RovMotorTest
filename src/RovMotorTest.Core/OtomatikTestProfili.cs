using System.Globalization;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Core;

public sealed class OtomatikTestProfili
{
    private readonly List<TestAdimi> _adimlar;
    private int _aktifAdimIndex;
    private int _adimGecenMs;
    private int _toplamGecenMs;

    public OtomatikTestProfili(IEnumerable<TestAdimi> adimlar)
    {
        ArgumentNullException.ThrowIfNull(adimlar);
        _adimlar = adimlar.Select(a => a.Kopyala()).ToList();
        if (_adimlar.Count == 0)
        {
            throw new ArgumentException("Otomatik test profili en az bir adım içermelidir.", nameof(adimlar));
        }

        ToplamSureMs = _adimlar.Sum(a => a.SureMs);
        HedefYuzde = _adimlar[0].HedefYuzde;
    }

    public IReadOnlyList<TestAdimi> Adimlar => _adimlar;

    public int ToplamSureMs { get; }

    public int GecenSureMs => _toplamGecenMs;

    public int AktifAdimIndex => _aktifAdimIndex;

    public int ToplamAdimSayisi => _adimlar.Count;

    public double HedefYuzde { get; private set; }

    public bool Tamamlandi { get; private set; }

    public double Ilerleme => ToplamSureMs <= 0
        ? 1.0
        : Math.Clamp((double)_toplamGecenMs / ToplamSureMs, 0.0, 1.0);

    public string AdimEtiketi
    {
        get
        {
            if (Tamamlandi)
            {
                return "Tamamlandı";
            }

            var hedef = _adimlar[_aktifAdimIndex].HedefYuzde.ToString("0", CultureInfo.GetCultureInfo("tr-TR"));
            return $"Adım {_aktifAdimIndex + 1}/{_adimlar.Count}: %{hedef}";
        }
    }

    public void Ilerle(int gecenMs)
    {
        if (Tamamlandi || gecenMs <= 0)
        {
            return;
        }

        var kalan = gecenMs;
        while (kalan > 0 && !Tamamlandi)
        {
            var adim = _adimlar[_aktifAdimIndex];
            var adimKalan = adim.SureMs - _adimGecenMs;
            if (adimKalan <= 0)
            {
                SonrakiAdim();
                continue;
            }

            var kullanilan = Math.Min(kalan, adimKalan);
            _adimGecenMs += kullanilan;
            _toplamGecenMs += kullanilan;
            kalan -= kullanilan;

            if (_adimGecenMs >= adim.SureMs)
            {
                SonrakiAdim();
            }
        }

        HedefYuzde = Tamamlandi ? 0 : _adimlar[_aktifAdimIndex].HedefYuzde;
    }

    private void SonrakiAdim()
    {
        if (_aktifAdimIndex + 1 >= _adimlar.Count)
        {
            Tamamlandi = true;
            _toplamGecenMs = ToplamSureMs;
            return;
        }

        _aktifAdimIndex++;
        _adimGecenMs = 0;
    }
}
