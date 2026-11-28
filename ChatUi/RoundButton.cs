using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ChatUi;

/// <summary>WhatsApp tarzı düz, yuvarlak köşeli (veya daire) buton.</summary>
public class RoundButton : Button
{
    private Color _normal = Theme.Green;
    private bool _hover, _down;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color NormalColor { get => _normal; set { _normal = value; Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 17;
    /// <summary>true ise buton tam daire olur (gönder düğmesi gibi).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Circle { get; set; }
    /// <summary>true ise metin yerine "gönder" ok simgesi çizilir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SendIcon { get; set; }

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        ForeColor = Color.White;
        Font = Theme.Bold;
        Cursor = Cursors.Hand;
        Size = new Size(110, 34);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? SystemColors.Control);

        Color fill = !Enabled ? Theme.Disabled
                   : _down ? ControlPaint.Dark(_normal, 0.1f)
                   : _hover ? ControlPaint.Light(_normal, 0.1f)
                   : _normal;

        using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2),
            Circle ? Math.Min(Width, Height) / 2f : Radius);
        using var br = new SolidBrush(fill);
        g.FillPath(br, path);

        if (SendIcon)
        {
            float cx = Width / 2f + 1, cy = Height / 2f;
            var pts = new[]
            {
                new PointF(cx - 9, cy - 10), new PointF(cx + 11, cy),
                new PointF(cx - 9, cy + 10), new PointF(cx - 5, cy)
            };
            using var ib = new SolidBrush(Color.White);
            g.FillPolygon(ib, pts);
        }
        else
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
