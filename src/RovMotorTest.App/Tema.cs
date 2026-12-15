using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace RovMotorTest.App;

internal static class Tema
{
    public static readonly Color ArkaPlan = Color.FromArgb(0, 0, 0);
    public static readonly Color Panel = Color.FromArgb(10, 10, 10);
    public static readonly Color PanelAcik = Color.FromArgb(24, 24, 24);
    public static readonly Color Girdi = Color.FromArgb(0, 0, 0);
    public static readonly Color Kenarlik = Color.FromArgb(54, 54, 54);
    public static readonly Color Metin = Color.FromArgb(255, 255, 255);
    public static readonly Color SolukMetin = Color.FromArgb(158, 158, 158);
    public static readonly Color Vurgu = Color.FromArgb(255, 255, 255);
    public static readonly Color VurguKoyu = Color.FromArgb(228, 228, 228);
    public static readonly Color Basari = Color.FromArgb(255, 255, 255);
    public static readonly Color Uyari = Color.FromArgb(212, 212, 212);
    public static readonly Color Tehlike = Color.FromArgb(255, 255, 255);
    public static readonly Color TehlikeKoyu = Color.FromArgb(0, 0, 0);
    public static readonly Color Motor1 = Color.FromArgb(255, 255, 255);
    public static readonly Color Motor2 = Color.FromArgb(182, 182, 182);

    public static readonly Font Baslik = new("Segoe UI Semibold", 16f);
    public static readonly Font AltBaslik = new("Segoe UI", 8.5f);
    public static readonly Font KartBasligi = new("Segoe UI Semibold", 10f);
    public static readonly Font Govde = new("Segoe UI", 9.25f);
    public static readonly Font Kucuk = new("Segoe UI", 8.25f);
    public static readonly Font Mini = new("Segoe UI Semibold", 7.5f);
    public static readonly Font Buton = new("Segoe UI Semibold", 9f);
    public static readonly Font BuyukButon = new("Segoe UI Semibold", 9.5f);
    public static readonly Font Deger = new("Segoe UI Semibold", 11f);
    public static readonly Font Yuzde = new("Segoe UI Semibold", 25f);
    public static readonly Font Mono = new("Consolas", 9.5f);
    public static readonly Font MonoKucuk = new("Consolas", 8.25f);
    public static readonly Icon UygulamaIkonu = IkonYukle();

    public static void IkonUygula(Form form)
    {
        form.Icon = UygulamaIkonu;
    }

    private static Icon IkonYukle()
    {
        using var akis = typeof(Tema).Assembly.GetManifestResourceStream("RovMotorTest.App.icon.ico");
        return akis is null ? SystemIcons.Application : new Icon(akis);
    }

    public static Color Acik(Color renk, int oran)
    {
        return Color.FromArgb(
            Math.Min(255, renk.R + oran),
            Math.Min(255, renk.G + oran),
            Math.Min(255, renk.B + oran));
    }

    public static Color Koyu(Color renk, int oran)
    {
        return Color.FromArgb(
            Math.Max(0, renk.R - oran),
            Math.Max(0, renk.G - oran),
            Math.Max(0, renk.B - oran));
    }

    public static Color Saydam(Color renk, int alfa)
    {
        return Color.FromArgb(Math.Clamp(alfa, 0, 255), renk);
    }

    public static GraphicsPath YuvarlakYol(Rectangle dikdortgen, int yaricap)
    {
        var yol = new GraphicsPath();
        if (yaricap <= 0 || dikdortgen.Width <= 0 || dikdortgen.Height <= 0)
        {
            yol.AddRectangle(dikdortgen);
            return yol;
        }

        var cap = Math.Min(yaricap * 2, Math.Min(dikdortgen.Width, dikdortgen.Height));
        yol.AddArc(dikdortgen.X, dikdortgen.Y, cap, cap, 180, 90);
        yol.AddArc(dikdortgen.Right - cap, dikdortgen.Y, cap, cap, 270, 90);
        yol.AddArc(dikdortgen.Right - cap, dikdortgen.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(dikdortgen.X, dikdortgen.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    public static void KoyuBaslik(Form form)
    {
        void Uygula()
        {
            try
            {
                var deger = 1;
                DwmSetWindowAttribute(form.Handle, 20, ref deger, sizeof(int));
            }
            catch
            {
            }
        }

        if (form.IsHandleCreated)
        {
            Uygula();
        }
        else
        {
            form.HandleCreated += (_, _) => Uygula();
        }
    }

    public static void EkranaSigdir(Form form, int idealGenislik, int idealYukseklik)
    {
        var alan = Screen.FromControl(form).WorkingArea;
        var maxGenislik = Math.Max(form.MinimumSize.Width, alan.Width - 24);
        var maxYukseklik = Math.Max(form.MinimumSize.Height, alan.Height - 24);
        form.ClientSize = new Size(
            Math.Min(idealGenislik, maxGenislik),
            Math.Min(idealYukseklik, maxYukseklik));
    }

    public static Label Etiket(
        string metin,
        Color? renk = null,
        Font? yaziTipi = null,
        ContentAlignment hizalama = ContentAlignment.MiddleLeft)
    {
        return new Label
        {
            Text = metin,
            ForeColor = renk ?? Metin,
            Font = yaziTipi ?? Govde,
            BackColor = Color.Transparent,
            AutoSize = false,
            TextAlign = hizalama
        };
    }

    public static void MetinAyarla(Label etiket, string metin)
    {
        if (etiket.Text != metin)
        {
            etiket.Text = metin;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr pencere, int ozellik, ref int deger, int boyut);
}
