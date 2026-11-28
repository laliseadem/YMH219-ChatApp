using System.Drawing.Drawing2D;

namespace ChatUi;

/// <summary>
/// Ortak renk paleti ve yazı tipleri (client + server).
/// Üçlü (triadic) renk uyumu: yeşil (~150°) - turuncu (~25°) - mor (~255°) birbirinden ~120° uzaktadır.
/// 60-30-10 kuralı: baskın yeşil/teal + sıcak bej zemin, aksiyon için turuncu, özel mesaj için mor.
/// </summary>
public static class Theme
{
    private static Color Hex(string s) => ColorTranslator.FromHtml(s);

    // Yeşil ailesi (ana renk)
    public static readonly Color Teal = Hex("#075E54");        // üst çubuk
    public static readonly Color GreenDark = Hex("#128C7E");
    public static readonly Color Green = Hex("#25D366");       // Bağlan / Gönder
    public static readonly Color BubbleMine = Hex("#D9FDD3");  // benim mesajım

    // Turuncu (aksiyon / uyarı)
    public static readonly Color Orange = Hex("#FF8C42");      // Bağlantıyı Kes
    public static readonly Color OrangeDark = Hex("#B95A12");
    public static readonly Color OrangeSoft = Hex("#FFE9D6");  // hata balonu

    // Mor (özel mesaj / ikincil aksiyon)
    public static readonly Color Violet = Hex("#6C5CE7");
    public static readonly Color VioletSoft = Hex("#E9E6FF");

    // Nötrler
    public static readonly Color Background = Hex("#EFEAE2");  // sohbet zemini (sıcak bej)
    public static readonly Color Hover = Hex("#F0F2F5");
    public static readonly Color Divider = Hex("#E9EDEF");
    public static readonly Color TextDark = Hex("#111B21");
    public static readonly Color TextMuted = Hex("#667781");
    public static readonly Color Disabled = Hex("#B8C2C7");

    // Yazı tipleri
    public static readonly Font Base = new("Segoe UI", 10f);
    public static readonly Font Bold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 9f);
    public static readonly Font SmallBold = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font Tiny = new("Segoe UI", 8f);
    public static readonly Font Title = new("Segoe UI", 14f, FontStyle.Bold);

    private static readonly Color[] AvatarPalette =
        new[] { "#128C7E", "#1FA855", "#0B7A5B", "#E67326", "#C25E00", "#D98200" }.Select(Hex).ToArray();

    /// <summary>Kullanıcı adına göre sabit (her çalıştırmada aynı) bir avatar/isim rengi.</summary>
    public static Color AvatarColor(string name)
    {
        int h = 0;
        foreach (char c in name) h = (h * 31 + c) & 0x7fffffff;
        return AvatarPalette[h % AvatarPalette.Length];
    }

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>TextBox'ı yuvarlak köşeli beyaz bir "hap" içine yerleştirir.</summary>
    public static RoundedPanel FieldPill(TextBox tb, int width, Color outerBack)
    {
        tb.BorderStyle = BorderStyle.None;
        tb.Font = Base;
        tb.BackColor = Color.White;
        tb.ForeColor = TextDark;
        var p = new RoundedPanel
        {
            Width = width, Height = 34, Radius = 17, FillColor = Color.White,
            BackColor = outerBack, Margin = new Padding(4, 6, 4, 6)
        };
        tb.Width = width - 28;
        tb.Location = new Point(14, (p.Height - tb.Height) / 2);
        p.Controls.Add(tb);
        return p;
    }
}
