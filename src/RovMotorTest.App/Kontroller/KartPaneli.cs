using System.Drawing.Drawing2D;

namespace RovMotorTest.App.Kontroller;

public class KartPaneli : Panel
{
    public KartPaneli()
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

    public int KoseYaricapi { get; set; } = 4;

    public Color KenarRengi { get; set; } = Tema.Kenarlik;

    public float KenarKalinligi { get; set; } = 1f;

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.ArkaPlan);

        var dikdortgen = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var yol = Tema.YuvarlakYol(dikdortgen, KoseYaricapi);
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillPath(firca, yol);

        using var kalem = new Pen(KenarRengi, KenarKalinligi);
        e.Graphics.DrawPath(kalem, yol);

        base.OnPaint(e);
    }
}
