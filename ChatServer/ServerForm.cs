using System.Net;
using System.Net.Sockets;
using ChatUi;

namespace ChatServer;

public class ServerForm : Form
{
    private readonly ChatHost _host = new();

    private readonly TextBox txtPort = new() { Text = "5000", PlaceholderText = "Port" };
    private readonly RoundButton btnStart = new() { Text = "Başlat", NormalColor = Theme.Green, Margin = new Padding(8, 6, 4, 6) };
    private readonly RoundButton btnStop = new() { Text = "Durdur", NormalColor = Theme.Orange, Enabled = false, Margin = new Padding(4, 6, 4, 6) };
    private readonly Label lblStatus = new()
    {
        Text = "Durum: Kapalı", ForeColor = Color.White, Font = Theme.Base, AutoSize = true, Margin = new Padding(14, 13, 3, 0)
    };
    private readonly ListView lvClients = new()
    {
        View = View.Details, FullRowSelect = true, GridLines = false, Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None, Font = Theme.Base
    };
    private readonly RichTextBox txtLog = new()
    {
        ReadOnly = true, Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.None,
        Font = new Font("Consolas", 9.5f)
    };

    public ServerForm()
    {
        Text = "Chat Sunucusu";
        ClientSize = new Size(860, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.Base;
        BackColor = Theme.Background;

        lvClients.Columns.Add("Kullanıcı", 160);
        lvClients.Columns.Add("Adres (IP:Port)", 190);
        lvClients.Columns.Add("Oda", 130);
        lvClients.Columns.Add("Bağlanma zamanı", 150);

        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, BackColor = Theme.Teal, Padding = new Padding(10, 4, 10, 4)
        };
        header.Controls.Add(new Label
        {
            Text = "Chat Sunucusu", ForeColor = Color.White, Font = Theme.Title, AutoSize = true, Margin = new Padding(4, 10, 18, 0)
        });
        header.Controls.Add(Theme.FieldPill(txtPort, 80, Theme.Teal));
        header.Controls.Add(btnStart);
        header.Controls.Add(btnStop);
        header.Controls.Add(lblStatus);

        var clientsPanel = new Panel { Dock = DockStyle.Top, Height = 270, BackColor = Color.White, Padding = new Padding(14, 8, 14, 10) };
        clientsPanel.Controls.Add(lvClients);
        clientsPanel.Controls.Add(SectionTitle("Bağlı istemciler", Color.White));

        var logPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(14, 8, 14, 14) };
        logPanel.Controls.Add(txtLog);
        logPanel.Controls.Add(SectionTitle("Sunucu günlüğü", Theme.Background));

        // Dock sırası: önce Fill, sonra kenarlara yaslananlar
        Controls.Add(logPanel);
        Controls.Add(clientsPanel);
        Controls.Add(header);

        btnStart.Click += BtnStart_Click;
        btnStop.Click += (_, _) => StopServer();
        _host.Log += s => OnUi(() => AppendLog(s));
        _host.ClientsChanged += () => OnUi(RefreshClients);
        FormClosing += (_, _) => _host.Stop();
    }

    private static Label SectionTitle(string text, Color back) => new()
    {
        Text = text, Dock = DockStyle.Top, Height = 30, Font = Theme.Bold, ForeColor = Theme.Teal,
        BackColor = back, TextAlign = ContentAlignment.MiddleLeft
    };

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        if (!int.TryParse(txtPort.Text, out int port) || port is < 1 or > 65535)
        {
            MessageBox.Show("Geçerli bir port girin (1-65535).", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            _host.Start(port);
            btnStart.Enabled = false;
            btnStop.Enabled = true;
            txtPort.Enabled = false;
            lblStatus.Text = $"Dinleniyor: {string.Join(", ", LocalAddresses())} : {port}";
        }
        catch (SocketException ex)
        {
            MessageBox.Show($"Sunucu başlatılamadı (port kullanımda olabilir):\n{ex.Message}",
                "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopServer()
    {
        _host.Stop();
        btnStart.Enabled = true;
        btnStop.Enabled = false;
        txtPort.Enabled = true;
        lblStatus.Text = "Durum: Kapalı";
    }

    private void RefreshClients()
    {
        lvClients.BeginUpdate();
        lvClients.Items.Clear();
        foreach (var c in _host.GetClients())
        {
            var item = new ListViewItem(c.Username);
            item.SubItems.Add(c.Endpoint);
            item.SubItems.Add(c.Room);
            item.SubItems.Add(c.ConnectedAt.ToString("HH:mm:ss"));
            lvClients.Items.Add(item);
        }
        lvClients.EndUpdate();
    }

    private void AppendLog(string text)
    {
        txtLog.AppendText(text + Environment.NewLine);
        txtLog.ScrollToCaret();
    }

    private static IEnumerable<string> LocalAddresses()
    {
        try
        {
            return Dns.GetHostAddresses(Dns.GetHostName())
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.ToString()).ToList();
        }
        catch { return new[] { "127.0.0.1" }; }
    }

    // Olaylar arka plan iş parçacığından gelir; arayüz iş parçacığına aktarılır.
    private void OnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action); else action();
    }
}
