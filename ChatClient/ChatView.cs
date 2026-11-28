using ChatUi;

namespace ChatClient;

/// <summary>Mesaj balonlarını alt alta listeleyen, kaydırılabilir sohbet alanı.</summary>
public class ChatView : FlowLayoutPanel
{
    private bool _relayout;

    public ChatView()
    {
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        BackColor = Theme.Background;
        DoubleBuffered = true;
        Padding = new Padding(0, 6, 0, 6);
        HorizontalScroll.Maximum = 0;   // yatay kaydırma çubuğunu engeller
        AutoScroll = true;
    }

    private int RowWidth => Math.Max(140, ClientSize.Width - Padding.Horizontal);

    public void AddMessage(BubbleKind kind, string header, string body, string time)
    {
        // Kullanıcı eski mesajları okumak için yukarı kaydırdıysa otomatik aşağı atlama.
        bool nearBottom = VerticalScroll.Value + VerticalScroll.LargeChange >= VerticalScroll.Maximum - 40;
        bool mine = kind is BubbleKind.Mine or BubbleKind.PrivateMine;

        var row = new MessageRow(kind, header, body, time) { Margin = Padding.Empty };
        row.ApplyWidth(RowWidth);
        Controls.Add(row);
        PerformLayout();
        if (nearBottom || mine) ScrollControlIntoView(row);
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        if (_relayout) return;
        _relayout = true;
        try
        {
            SuspendLayout();
            foreach (var r in Controls.OfType<MessageRow>()) r.ApplyWidth(RowWidth);
            ResumeLayout(true);
        }
        finally { _relayout = false; }
    }
}
