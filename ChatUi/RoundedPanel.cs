using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ChatUi;

/// <summary>Yuvarlak köşeli dolu panel (mesaj kutusu ve giriş alanları için).</summary>
public class RoundedPanel : Panel
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 18;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.White;

    public RoundedPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), Radius);
        using var br = new SolidBrush(FillColor);
        e.Graphics.FillPath(br, path);
    }
}
