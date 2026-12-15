using System.Drawing.Drawing2D;

namespace RovMotorTest.App.Kontroller;

public sealed class IlerlemeCubugu : Control
{
    private double _deger;

    public IlerlemeCubugu()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        Height = 10;
        BackColor = Tema.Panel;
    }

    public double Deger
    {
        get => _deger;
        set
        {
            _deger = Math.Clamp(value, 0, 1);
            Invalidate();
        }
    }

    public Color Renk { get; set; } = Tema.Metin;

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Panel);

        var iz = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using (var izYolu = Tema.YuvarlakYol(iz, 2))
        using (var izFircasi = new SolidBrush(Tema.Girdi))
        using (var izKalemi = new Pen(Tema.Kenarlik))
        {
            e.Graphics.FillPath(izFircasi, izYolu);
            e.Graphics.DrawPath(izKalemi, izYolu);
        }

        var dolguGenisligi = (int)Math.Round((Width - 1) * _deger);
        if (dolguGenisligi <= 0)
        {
            return;
        }

        var dolgu = new Rectangle(0, 0, Math.Max(4, dolguGenisligi), Math.Max(1, Height - 1));
        using var dolguYolu = Tema.YuvarlakYol(dolgu, 2);
        using var dolguFircasi = new SolidBrush(Renk);
        e.Graphics.FillPath(dolguFircasi, dolguYolu);
    }
}
