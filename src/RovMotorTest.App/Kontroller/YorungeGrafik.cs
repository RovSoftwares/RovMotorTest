using System.Drawing.Drawing2D;
using System.Globalization;

namespace RovMotorTest.App.Kontroller;

public sealed class YorungeGrafik : Control
{
    private const int PencereSaniye = 20;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly Queue<Ornek> _motor1 = new();
    private readonly Queue<Ornek> _motor2 = new();
    private Ornek? _son1;
    private Ornek? _son2;

    public YorungeGrafik()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = Tema.Panel;
        ForeColor = Tema.Metin;
    }

    public void Ekle(DateTimeOffset zaman, int motorNo, double hedef, double cikis)
    {
        var ornek = new Ornek(zaman, hedef, Math.Clamp(cikis, -100, 100));
        if (motorNo == 1)
        {
            _motor1.Enqueue(ornek);
            _son1 = ornek;
        }
        else
        {
            _motor2.Enqueue(ornek);
            _son2 = ornek;
        }

        EskiOrnekleriTemizle(zaman);
        Invalidate();
    }

    public void Temizle()
    {
        _motor1.Clear();
        _motor2.Clear();
        _son1 = null;
        _son2 = null;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        TextRenderer.DrawText(
            g,
            "ÇIKIŞ GRAFİĞİ",
            Tema.KartBasligi,
            new Point(14, 10),
            Tema.Metin);

        TextRenderer.DrawText(
            g,
            $"Son {PencereSaniye} sn  •  kesikli hedef, düz çıkış",
            Tema.Kucuk,
            new Point(14, 30),
            Tema.SolukMetin);

        if (Width > 420)
        {
            LejantCiz(g);
        }

        var sol = 44;
        var sag = 12;
        var ust = 56;
        var alt = 24;
        var genislik = Width - sol - sag;
        var yukseklik = Height - ust - alt;

        if (genislik < 120 || yukseklik < 120)
        {
            return;
        }

        var bitis = EnYeniZaman();
        var baslangic = bitis.AddSeconds(-PencereSaniye);
        var ara = 12;
        var seritYuksekligi = (yukseklik - ara) / 2;

        var serit1 = new Rectangle(sol, ust, genislik, seritYuksekligi);
        var serit2 = new Rectangle(sol, ust + seritYuksekligi + ara, genislik, seritYuksekligi);

        SeritCiz(g, serit1, _motor1, _son1, Tema.Motor1, "MOTOR 1", baslangic, bitis, false);
        SeritCiz(g, serit2, _motor2, _son2, Tema.Motor2, "MOTOR 2", baslangic, bitis, true);
    }

    private void LejantCiz(Graphics g)
    {
        var x = Width - 156;
        const int y = 18;

        using (var firca1 = new SolidBrush(Tema.Motor1))
        {
            g.FillRectangle(firca1, x, y + 4, 8, 6);
        }

        TextRenderer.DrawText(g, "Motor 1", Tema.Mini, new Point(x + 12, y), Tema.Metin);

        x += 76;
        using (var kalem2 = new Pen(Tema.Motor2, 1.4f))
        {
            g.DrawRectangle(kalem2, x, y + 4, 7, 5);
        }

        TextRenderer.DrawText(g, "Motor 2", Tema.Mini, new Point(x + 12, y), Tema.SolukMetin);
    }

    private void SeritCiz(
        Graphics g,
        Rectangle dis,
        Queue<Ornek> ornekler,
        Ornek? son,
        Color renk,
        string etiket,
        DateTimeOffset baslangic,
        DateTimeOffset bitis,
        bool zamanEtiketleri)
    {
        using var arkaYol = Tema.YuvarlakYol(dis, 3);
        using var arkaFirca = new SolidBrush(Tema.Girdi);
        g.FillPath(arkaFirca, arkaYol);
        using var kenarKalemi = new Pen(Tema.Kenarlik);
        g.DrawPath(kenarKalemi, arkaYol);

        TextRenderer.DrawText(g, etiket, Tema.Mini, new Point(dis.X + 8, dis.Y + 4), renk);

        if (son is Ornek sonuc)
        {
            var metin = $"hedef {Isaretli(sonuc.Hedef)}%   çıkış {Isaretli(sonuc.Cikis)}%";
            var alan = new Rectangle(dis.Right - 220, dis.Y + 4, 210, 16);
            TextRenderer.DrawText(
                g,
                metin,
                Tema.Mini,
                alan,
                Tema.SolukMetin,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        var cizim = new Rectangle(
            dis.X + 6,
            dis.Y + 22,
            Math.Max(1, dis.Width - 14),
            Math.Max(1, dis.Height - 28));

        CizgileriCiz(g, dis, cizim, zamanEtiketleri);
        VerileriCiz(g, cizim, ornekler, baslangic, bitis, renk);

        if (ornekler.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                "Veri bekleniyor…",
                Tema.Kucuk,
                cizim,
                Tema.SolukMetin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void CizgileriCiz(Graphics g, Rectangle dis, Rectangle cizim, bool zamanEtiketleri)
    {
        using var izgaraKalemi = new Pen(Tema.Saydam(Tema.Metin, 24));
        using var sifirKalemi = new Pen(Tema.Saydam(Tema.Metin, 64));

        foreach (var deger in new[] { 100, 50, 0, -50, -100 })
        {
            var y = (int)Math.Round(cizim.Top + (100 - deger) / 200.0 * cizim.Height);
            g.DrawLine(deger == 0 ? sifirKalemi : izgaraKalemi, cizim.Left, y, cizim.Right, y);

            var etiketAlani = new Rectangle(dis.X - 40, y - 8, 36, 16);
            TextRenderer.DrawText(
                g,
                deger.ToString(Tr),
                Tema.MonoKucuk,
                etiketAlani,
                Tema.SolukMetin,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        for (var i = 0; i <= 4; i++)
        {
            var x = cizim.Left + (int)Math.Round(cizim.Width * i / 4.0);
            g.DrawLine(izgaraKalemi, x, cizim.Top, x, cizim.Bottom);

            if (!zamanEtiketleri)
            {
                continue;
            }

            var metin = i switch
            {
                0 => $"{PencereSaniye} sn",
                4 => "şimdi",
                _ => $"{PencereSaniye - i * (PencereSaniye / 4)} sn"
            };

            var alan = new Rectangle(x - 32, cizim.Bottom + 3, 64, 16);
            TextRenderer.DrawText(
                g,
                metin,
                Tema.MonoKucuk,
                alan,
                Tema.SolukMetin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
        }
    }

    private static void VerileriCiz(
        Graphics g,
        Rectangle cizim,
        Queue<Ornek> ornekler,
        DateTimeOffset baslangic,
        DateTimeOffset bitis,
        Color renk)
    {
        if (ornekler.Count == 0)
        {
            return;
        }

        using var hedefKalemi = new Pen(Tema.Saydam(renk, 115), 1.3f)
        {
            DashStyle = DashStyle.Dash,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var cikisKalemi = new Pen(renk, 2.0f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        var alan = g.Clip;
        g.SetClip(cizim);
        NoktalariCiz(g, cizim, ornekler, baslangic, bitis, hedefKalemi, o => o.Hedef);
        NoktalariCiz(g, cizim, ornekler, baslangic, bitis, cikisKalemi, o => o.Cikis);
        g.Clip = alan;
    }

    private static void NoktalariCiz(
        Graphics g,
        Rectangle cizim,
        Queue<Ornek> ornekler,
        DateTimeOffset baslangic,
        DateTimeOffset bitis,
        Pen kalem,
        Func<Ornek, double> secici)
    {
        var toplamMs = Math.Max(1, (bitis - baslangic).TotalMilliseconds);
        PointF? onceki = null;
        var noktaSayisi = 0;

        foreach (var ornek in ornekler)
        {
            if (ornek.Zaman < baslangic || ornek.Zaman > bitis)
            {
                continue;
            }

            var x = cizim.Left + (float)((ornek.Zaman - baslangic).TotalMilliseconds / toplamMs * cizim.Width);
            var deger = Math.Clamp(secici(ornek), -100, 100);
            var y = cizim.Top + (float)((100 - deger) / 200.0 * cizim.Height);
            var nokta = new PointF(x, y);

            if (onceki is PointF evvelki)
            {
                g.DrawLine(kalem, evvelki, nokta);
            }

            onceki = nokta;
            noktaSayisi++;
        }

        if (noktaSayisi == 1 && onceki is PointF tek)
        {
            using var firca = new SolidBrush(kalem.Color);
            g.FillEllipse(firca, tek.X - 2.5f, tek.Y - 2.5f, 5, 5);
        }
    }

    private DateTimeOffset EnYeniZaman()
    {
        var zaman1 = _son1?.Zaman ?? DateTimeOffset.MinValue;
        var zaman2 = _son2?.Zaman ?? DateTimeOffset.MinValue;
        var zaman = zaman1 > zaman2 ? zaman1 : zaman2;
        return zaman == DateTimeOffset.MinValue ? DateTimeOffset.UtcNow : zaman;
    }

    private void EskiOrnekleriTemizle(DateTimeOffset simdi)
    {
        var esik = simdi.AddSeconds(-(PencereSaniye + 5));
        Temizle(_motor1, esik);
        Temizle(_motor2, esik);
    }

    private static void Temizle(Queue<Ornek> kuyruk, DateTimeOffset esik)
    {
        while (kuyruk.Count > 0 && kuyruk.Peek().Zaman < esik)
        {
            kuyruk.Dequeue();
        }
    }

    private static string Isaretli(double deger)
    {
        return (deger > 0.05 ? "+" : string.Empty) + deger.ToString("0", Tr);
    }

    private readonly record struct Ornek(DateTimeOffset Zaman, double Hedef, double Cikis);
}
