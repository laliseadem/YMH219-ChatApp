using System.ComponentModel;
using ChatUi;

namespace ChatClient;

/// <summary>Avatar dairesi + isim gösteren kullanıcı listesi (WhatsApp/Telegram kişi listesi gibi).</summary>
public class UserListBox : ListBox
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CurrentUser { get; set; } = "";

    public UserListBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 52;
        BorderStyle = BorderStyle.None;
        BackColor = Color.White;
        DoubleBuffered = true;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var name = Items[e.Index]?.ToString() ?? "";
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(selected ? Theme.Hover : Color.White))
            g.FillRectangle(bg, e.Bounds);

        const int size = 36;
        var avatar = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size);
        using (var br = new SolidBrush(Theme.AvatarColor(name)))
            g.FillEllipse(br, avatar);
        var initial = name.Length > 0 ? name[..1].ToUpperInvariant() : "?";
        TextRenderer.DrawText(g, initial, Theme.Bold, avatar, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        bool me = name.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase);
        var textRect = new Rectangle(avatar.Right + 10, e.Bounds.Y, e.Bounds.Width - avatar.Right - 18, e.Bounds.Height);
        TextRenderer.DrawText(g, me ? $"{name} (sen)" : name, Theme.Base, textRect, Theme.TextDark,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using var pen = new Pen(Theme.Divider);
        g.DrawLine(pen, textRect.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
    }
}
