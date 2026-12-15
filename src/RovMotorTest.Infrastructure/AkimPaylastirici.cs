namespace RovMotorTest.Infrastructure;

public static class AkimPaylastirici
{
    public static double?[] Paylastir(
        double? bataryaAkimA,
        IReadOnlyList<double?> escAkimlari,
        IReadOnlyList<double> agirliklar)
    {
        ArgumentNullException.ThrowIfNull(escAkimlari);
        ArgumentNullException.ThrowIfNull(agirliklar);
        if (escAkimlari.Count != agirliklar.Count)
        {
            throw new ArgumentException("ESC akımları ve ağırlık listeleri aynı uzunlukta olmalıdır.");
        }

        var sonuc = new double?[escAkimlari.Count];
        var bilinenToplam = 0.0;
        for (var i = 0; i < escAkimlari.Count; i++)
        {
            if (escAkimlari[i] is double akim && double.IsFinite(akim) && akim >= 0)
            {
                sonuc[i] = akim;
                bilinenToplam += akim;
            }
        }

        if (bataryaAkimA is not double batarya || !double.IsFinite(batarya) || batarya < 0)
        {
            return sonuc;
        }

        var aciklar = new List<int>();
        for (var i = 0; i < sonuc.Length; i++)
        {
            if (sonuc[i] is null)
            {
                aciklar.Add(i);
            }
        }

        if (aciklar.Count == 0)
        {
            return sonuc;
        }

        var kalan = Math.Max(0, batarya - bilinenToplam);
        var agirlikToplami = 0.0;
        foreach (var index in aciklar)
        {
            var agirlik = agirliklar[index];
            if (double.IsFinite(agirlik) && agirlik > 0)
            {
                agirlikToplami += agirlik;
            }
        }

        if (agirlikToplami <= double.Epsilon)
        {
            var pay = kalan / aciklar.Count;
            foreach (var index in aciklar)
            {
                sonuc[index] = pay;
            }

            return sonuc;
        }

        foreach (var index in aciklar)
        {
            var agirlik = agirliklar[index];
            var gecerliAgirlik = double.IsFinite(agirlik) && agirlik > 0 ? agirlik : 0;
            sonuc[index] = kalan * (gecerliAgirlik / agirlikToplami);
        }

        return sonuc;
    }
}
