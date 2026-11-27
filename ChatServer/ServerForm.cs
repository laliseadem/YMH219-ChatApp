using System.Net;
using System.Net.Sockets;

namespace ChatServer;

public class ServerForm : Form
{
    private readonly ChatHost _host = new();

    private readonly TextBox txtPort = new() { Text = "5000", Width = 70 };
    private readonly Button btnStart = new() { Text = "Başlat", AutoSize = true };
    private readonly Button btnStop = new() { Text = "Durdur", AutoSize = true, Enabled = false };
    private readonly Label lblStatus = new() { Text = "Durum: Kapalı", AutoSize = true, Margin = new Padding(16, 6, 3, 0) };
    private readonly ListView lvClients = new()
    {
        View = View.Details, FullRowSelect = true, GridLines = true, Dock = DockStyle.Fill
    };
    private readonly RichTextBox txtLog = new()
    {
        ReadOnly = true, Dock = DockStyle.Fill, BackColor = Color.White
    };

    public ServerForm()
    {
        Text = "Chat Sunucusu";
        Size = new Size(820, 580);
        StartPosition = FormStartPosition.CenterScreen;

        lvClients.Columns.Add("Kullanıcı", 150);
        lvClients.Columns.Add("Adres (IP:Port)", 170);
        lvClients.Columns.Add("Oda", 120);
        lvClients.Columns.Add("Bağlanma zamanı", 150);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "Port:", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
        top.Controls.Add(txtPort);
        top.Controls.Add(btnStart);
        top.Controls.Add(btnStop);
        top.Controls.Add(lblStatus);

        var grpClients = new GroupBox { Text = "Bağlı istemciler", Dock = DockStyle.Top, Height = 230, Padding = new Padding(6) };
        grpClients.Controls.Add(lvClients);
        var grpLog = new GroupBox { Text = "Sunucu günlüğü", Dock = DockStyle.Fill, Padding = new Padding(6) };
        grpLog.Controls.Add(txtLog);

        // Dock sırası: önce Fill, sonra kenarlara yaslananlar eklenir.
        Controls.Add(grpLog);
        Controls.Add(grpClients);
        Controls.Add(top);

        btnStart.Click += BtnStart_Click;
        btnStop.Click += (_, _) => StopServer();
        _host.Log += s => OnUi(() => AppendLog(s));
        _host.ClientsChanged += () => OnUi(RefreshClients);
        FormClosing += (_, _) => _host.Stop();
    }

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
            lblStatus.Text = $"Durum: Dinleniyor ({string.Join(", ", LocalAddresses())}:{port})";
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
