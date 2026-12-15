using System.Drawing.Drawing2D;

namespace RovMotorTest.App.Kontroller;

public sealed class CubukGostergesi : Control
{
    private double _hedef;
    private double _cikis;

    public CubukGostergesi()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        Height = 22;
        BackColor = Tema.Panel;
    }

    public double Hedef
    {
        get => _hedef;
        set
        {
            _hedef = Math.Clamp(value, -100, 100);
            Invalidate();
        }
    }

    public double Cikis
    {
        get => _cikis;
        set
        {
            _cikis = Math.Clamp(value, -100, 100);
            Invalidate();
        }
    }

    public Color Renk { get; set; } = Tema.Motor1;

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Panel);

        var sol = 3;
        var genislik = Math.Max(1, Width - 6);
        var ust = Math.Max(3, Height / 2 - 4);
        var yukseklik = 8;
        var iz = new Rectangle(sol, ust, genislik, yukseklik);

        using (var izYolu = Tema.YuvarlakYol(iz, 2))
        using (var izFircasi = new SolidBrush(Tema.Girdi))
        using (var izKalemi = new Pen(Tema.Kenarlik))
        {
            e.Graphics.FillPath(izFircasi, izYolu);
            e.Graphics.DrawPath(izKalemi, izYolu);
        }

        var merkez = sol + genislik / 2f;

        if (Math.Abs(_cikis) > 0.05)
        {
            var x = merkez + (float)(_cikis / 100.0) * (genislik / 2f);
            var dolgu = new Rectangle(
                (int)Math.Round(Math.Min(merkez, x)),
                ust,
                Math.Max(1, (int)Math.Round(Math.Abs(x - merkez))),
                yukseklik);

            using var dolguYolu = Tema.YuvarlakYol(dolgu, 2);
            using var dolguFircasi = new SolidBrush(Renk);
            e.Graphics.FillPath(dolguFircasi, dolguYolu);
        }

        using (var sifirKalemi = new Pen(Tema.Saydam(Tema.Metin, 110)))
        {
            e.Graphics.DrawLine(sifirKalemi, merkez, ust - 2, merkez, ust + yukseklik + 2);
        }

        var hedefX = merkez + (float)(_hedef / 100.0) * (genislik / 2f);
        using (var hedefKalemi = new Pen(Tema.Metin, 1.8f))
        {
            e.Graphics.DrawLine(hedefKalemi, hedefX, ust - 4, hedefX, ust + yukseklik + 4);
        }
    }
}
