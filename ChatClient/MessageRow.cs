using System.Drawing.Drawing2D;
using ChatUi;

namespace ChatClient;

public enum BubbleKind { Mine, Other, Private, PrivateMine, System, Error }

/// <summary>Sohbet listesindeki tek bir mesaj balonu (satır). Kendi boyutunu ve çizimini yönetir.</summary>
public class MessageRow : Control
{
    private const int Edge = 14, PadX = 12, PadTop = 7, PadBottom = 5, VGap = 3, Radius = 12;

    private const TextFormatFlags Common = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
    private const TextFormatFlags BodyFlags = Common | TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top;
    private const TextFormatFlags LineFlags = Common | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.Left;

    public BubbleKind Kind { get; }
    public string Header { get; }
    public string Body { get; }
    public string Time { get; }

    private Rectangle _bubble, _headerRect, _bodyRect, _timeRect;

    private bool Centered => Kind is BubbleKind.System or BubbleKind.Error;
    private bool OnRight => Kind is BubbleKind.Mine or BubbleKind.PrivateMine;
    // Sistem ve hata balonlarında saat metnin başına eklenir; diğerlerinde balonun sağ altında gösterilir.
    private string DisplayText => Centered && Time.Length > 0 ? $"{Time} · {Body}" : Body;

    public MessageRow(BubbleKind kind, string header, string body, string time)
    {
        Kind = kind; Header = header; Body = body; Time = time;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    /// <summary>Verilen genişliğe göre balonun yerleşimini hesaplar ve satır yüksekliğini ayarlar.</summary>
    public void ApplyWidth(int width)
    {
        width = Math.Max(width, 140);
        var bodyFont = Centered ? Theme.Small : Theme.Base;
        int maxBubble = (int)(width * (Centered ? 0.85 : 0.70));
        int maxText = Math.Max(60, maxBubble - 2 * PadX);

        var textSize = TextRenderer.MeasureText(DisplayText, bodyFont, new Size(maxText, int.MaxValue), BodyFlags);
        var headerSize = Header.Length > 0
            ? TextRenderer.MeasureText(Header, Theme.SmallBold, new Size(maxText, int.MaxValue), LineFlags)
            : Size.Empty;
        var timeSize = !Centered && Time.Length > 0
            ? TextRenderer.MeasureText(Time, Theme.Tiny, new Size(int.MaxValue, int.MaxValue), Common | TextFormatFlags.SingleLine)
            : Size.Empty;

        int contentW = Math.Max(textSize.Width, Math.Max(headerSize.Width, timeSize.Width)) + 2;
        int bubbleW = contentW + 2 * PadX;
        int hdrH = headerSize.Height;
        int timeH = timeSize.Height;
        int bubbleH = PadTop + (hdrH > 0 ? hdrH + VGap : 0) + textSize.Height + (timeH > 0 ? VGap + timeH : 0) + PadBottom;

        int x = Centered ? (width - bubbleW) / 2 : OnRight ? width - Edge - bubbleW : Edge;
        const int top = 3;
        _bubble = new Rectangle(x, top, bubbleW, bubbleH);

        int cx = x + PadX, cy = top + PadTop;
        _headerRect = new Rectangle(cx, cy, contentW, hdrH);
        if (hdrH > 0) cy += hdrH + VGap;
        _bodyRect = new Rectangle(cx, cy, contentW, textSize.Height);
        cy += textSize.Height + VGap;
        _timeRect = new Rectangle(cx, cy, contentW, timeH);

        Size = new Size(width, bubbleH + top + 3);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_bubble.IsEmpty) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        (Color fill, Color text, Color header) = Kind switch
        {
            BubbleKind.Mine => (Theme.BubbleMine, Theme.TextDark, Theme.GreenDark),
            BubbleKind.Other => (Color.White, Theme.TextDark, Theme.AvatarColor(Header)),
            BubbleKind.Private or BubbleKind.PrivateMine => (Theme.VioletSoft, Theme.TextDark, Theme.Violet),
            BubbleKind.Error => (Theme.OrangeSoft, Theme.OrangeDark, Theme.OrangeDark),
            _ => (Color.FromArgb(225, 255, 255, 255), Theme.TextMuted, Theme.TextMuted)
        };

        // Hafif gölge + balon
        var shadow = _bubble; shadow.Offset(0, 1);
        using (var sp = Theme.RoundedRect(shadow, Radius))
        using (var sb = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
            g.FillPath(sb, sp);
        using (var bp = Theme.RoundedRect(_bubble, Radius))
        using (var fb = new SolidBrush(fill))
            g.FillPath(fb, bp);

        if (Header.Length > 0)
            TextRenderer.DrawText(g, Header, Theme.SmallBold, _headerRect, header, LineFlags);

        TextRenderer.DrawText(g, DisplayText, Centered ? Theme.Small : Theme.Base, _bodyRect, text,
            BodyFlags | (Centered ? TextFormatFlags.HorizontalCenter : 0));

        if (!Centered && Time.Length > 0)
            TextRenderer.DrawText(g, Time, Theme.Tiny, _timeRect, Theme.TextMuted,
                Common | TextFormatFlags.SingleLine | TextFormatFlags.Right);
    }
}
