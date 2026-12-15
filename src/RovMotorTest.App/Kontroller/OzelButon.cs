using System.Drawing.Drawing2D;

namespace RovMotorTest.App.Kontroller;

public sealed class OzelButon : Button
{
    private bool _uzerinde;
    private bool _basili;

    public OzelButon()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        Font = Tema.Buton;
        ForeColor = Tema.Metin;
        BackColor = Tema.PanelAcik;
        Height = 36;
    }

    public Color NormalRenk { get; set; } = Tema.PanelAcik;

    public Color? HoverRenk { get; set; }

    public Color? BasiliRenk { get; set; }

    public Color? KenarRengi { get; set; } = Tema.Kenarlik;

    public float KenarKalinligi { get; set; } = 1f;

    public Color YaziRengi { get; set; } = Tema.Metin;

    public int KoseYaricapi { get; set; } = 3;

    public static OzelButon Birincil(string metin)
    {
        return new OzelButon
        {
            Text = metin,
            NormalRenk = Tema.Metin,
            HoverRenk = Color.FromArgb(224, 224, 224),
            BasiliRenk = Color.FromArgb(185, 185, 185),
            YaziRengi = Tema.ArkaPlan,
            KenarRengi = Tema.Metin,
            Font = Tema.BuyukButon
        };
    }

    public static OzelButon Ikincil(string metin)
    {
        return new OzelButon
        {
            Text = metin,
            NormalRenk = Tema.PanelAcik,
            HoverRenk = Color.FromArgb(38, 38, 38),
            BasiliRenk = Color.FromArgb(52, 52, 52),
            YaziRengi = Tema.Metin,
            KenarRengi = Tema.Kenarlik
        };
    }

    public static OzelButon Tehlike(string metin)
    {
        return new OzelButon
        {
            Text = metin,
            NormalRenk = Tema.ArkaPlan,
            HoverRenk = Color.FromArgb(32, 32, 32),
            BasiliRenk = Color.FromArgb(56, 56, 56),
            YaziRengi = Tema.Metin,
            KenarRengi = Tema.Metin,
            KenarKalinligi = 1.8f,
            Font = Tema.BuyukButon
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Panel);

        var renk = !Enabled
            ? Color.FromArgb(14, 14, 14)
            : _basili
                ? BasiliRenk ?? Tema.Koyu(NormalRenk, 18)
                : _uzerinde
                    ? HoverRenk ?? Tema.Acik(NormalRenk, 16)
                    : NormalRenk;

        var yaziRengi = Enabled ? YaziRengi : Color.FromArgb(92, 92, 92);
        var dikdortgen = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var yol = Tema.YuvarlakYol(dikdortgen, KoseYaricapi);
        using var firca = new SolidBrush(renk);
        e.Graphics.FillPath(firca, yol);

        if (KenarRengi is Color kenar)
        {
            var cizimKenar = Enabled ? kenar : Color.FromArgb(36, 36, 36);
            using var kalem = new Pen(cizimKenar, KenarKalinligi);
            e.Graphics.DrawPath(kalem, yol);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            yaziRengi,
            TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues && Enabled)
        {
            var odak = Rectangle.Inflate(dikdortgen, -4, -4);
            ControlPaint.DrawFocusRectangle(e.Graphics, odak, yaziRengi, renk);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _uzerinde = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _uzerinde = false;
        _basili = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _basili = true;
            Invalidate();
        }

        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _basili = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        _uzerinde = false;
        _basili = false;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnKeyDown(KeyEventArgs kevent)
    {
        if (kevent.KeyCode is Keys.Space or Keys.Enter)
        {
            _basili = true;
            Invalidate();
        }

        base.OnKeyDown(kevent);
    }

    protected override void OnKeyUp(KeyEventArgs kevent)
    {
        _basili = false;
        Invalidate();
        base.OnKeyUp(kevent);
    }
}
