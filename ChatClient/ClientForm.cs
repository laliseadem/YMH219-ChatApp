using System.Net.Sockets;
using ChatShared;
using ChatUi;

namespace ChatClient;

public class ClientForm : Form
{
    private const string EveryoneItem = "Herkes (oda)";

    private ChatConnection? _conn;
    private string _user = "";
    private string _room = "";

    // Bağlantı alanları (üst çubuk)
    private readonly TextBox txtHost = new() { Text = "127.0.0.1", PlaceholderText = "Sunucu IP" };
    private readonly TextBox txtPort = new() { Text = "5000", PlaceholderText = "Port" };
    private readonly TextBox txtUser = new() { PlaceholderText = "Kullanıcı adı" };
    private readonly TextBox txtRoom = new() { Text = Protocol.DefaultRoom, PlaceholderText = "Oda" };
    private readonly RoundButton btnConnect = new() { Text = "Bağlan", NormalColor = Theme.Green, Margin = new Padding(8, 6, 4, 6) };
    private readonly RoundButton btnDisconnect = new() { Text = "Bağlantıyı Kes", NormalColor = Theme.Orange, Width = 150, Enabled = false, Margin = new Padding(4, 6, 4, 6) };
    private readonly RoundButton btnChangeRoom = new() { Text = "Odaya Geç", NormalColor = Theme.Violet, Enabled = false, Margin = new Padding(4, 6, 4, 6) };
    private readonly CheckBox chkSave = new() { Text = "Geçmişi kaydet", ForeColor = Color.White, AutoSize = true, Checked = true, Margin = new Padding(14, 13, 4, 0) };

    // Sohbet alanı
    private readonly ChatView chatView = new() { Dock = DockStyle.Fill };
    private readonly UserListBox lstUsers = new() { Dock = DockStyle.Fill };
    private readonly Label lblUsers = new()
    {
        Text = "Odadaki kullanıcılar", Dock = DockStyle.Top, Height = 46, TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(14, 0, 0, 0), Font = Theme.Bold, ForeColor = Theme.Teal, BackColor = Color.White
    };

    // Mesaj yazma çubuğu (alt)
    private readonly ComboBox cmbTarget = new() { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = Theme.Base, Enabled = false };
    private readonly TextBox txtMessage = new() { Enabled = false, PlaceholderText = "Bir mesaj yazın" };
    private readonly RoundButton btnSend = new()
    {
        Circle = true, SendIcon = true, NormalColor = Theme.Green, Size = new Size(48, 48), Enabled = false
    };
    private readonly ToolStripStatusLabel lblStatus = new() { Text = "Bağlı değil", ForeColor = Color.White };

    public ClientForm()
    {
        Text = "Chat İstemcisi";
        ClientSize = new Size(1000, 680);
        MinimumSize = new Size(820, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.Base;
        BackColor = Theme.Background;

        // Üst çubuk (WhatsApp başlık çubuğu gibi koyu yeşil)
        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, BackColor = Theme.Teal, Padding = new Padding(10, 4, 10, 4)
        };
        header.Controls.Add(new Label
        {
            Text = "ChatApp", ForeColor = Color.White, Font = Theme.Title, AutoSize = true, Margin = new Padding(4, 10, 18, 0)
        });
        header.Controls.Add(Theme.FieldPill(txtHost, 130, Theme.Teal));
        header.Controls.Add(Theme.FieldPill(txtPort, 70, Theme.Teal));
        header.Controls.Add(Theme.FieldPill(txtUser, 140, Theme.Teal));
        header.Controls.Add(Theme.FieldPill(txtRoom, 110, Theme.Teal));
        header.Controls.Add(btnConnect);
        header.Controls.Add(btnDisconnect);
        header.Controls.Add(btnChangeRoom);
        header.Controls.Add(chkSave);

        // Sağ panel: kullanıcı listesi
        var usersPanel = new Panel { Dock = DockStyle.Right, Width = 230, BackColor = Color.White };
        usersPanel.Controls.Add(lstUsers);
        usersPanel.Controls.Add(lblUsers);

        // Alt çubuk: alıcı seçimi + mesaj kutusu + gönder
        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 68, ColumnCount = 3, RowCount = 1,
            BackColor = Theme.Hover, Padding = new Padding(8)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        cmbTarget.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cmbTarget.Margin = new Padding(4, 0, 8, 0);

        txtMessage.BorderStyle = BorderStyle.None;
        txtMessage.Font = Theme.Base;
        txtMessage.BackColor = Color.White;
        txtMessage.ForeColor = Theme.TextDark;
        var msgPill = new RoundedPanel
        {
            Dock = DockStyle.Fill, Radius = 22, FillColor = Color.White, BackColor = Theme.Hover, Margin = new Padding(0, 2, 8, 2)
        };
        msgPill.Controls.Add(txtMessage);
        msgPill.Resize += (_, _) =>
        {
            txtMessage.Width = Math.Max(20, msgPill.Width - 36);
            txtMessage.Location = new Point(18, (msgPill.Height - txtMessage.Height) / 2);
        };

        btnSend.Anchor = AnchorStyles.None;
        bottom.Controls.Add(cmbTarget, 0, 0);
        bottom.Controls.Add(msgPill, 1, 0);
        bottom.Controls.Add(btnSend, 2, 0);

        // Durum çubuğu
        var status = new StatusStrip { BackColor = Theme.GreenDark, SizingGrip = false };
        status.Items.Add(lblStatus);

        // Dock sırası: önce Fill, sonra kenarlara yaslananlar
        Controls.Add(chatView);
        Controls.Add(usersPanel);
        Controls.Add(bottom);
        Controls.Add(status);
        Controls.Add(header);

        AcceptButton = btnSend;
        cmbTarget.Items.Add(EveryoneItem);
        cmbTarget.SelectedIndex = 0;

        btnConnect.Click += BtnConnect_Click;
        btnDisconnect.Click += BtnDisconnect_Click;
        btnSend.Click += BtnSend_Click;
        btnChangeRoom.Click += BtnChangeRoom_Click;
        cmbTarget.SelectedIndexChanged += (_, _) => UpdateSendMode();
        lstUsers.DoubleClick += (_, _) =>
        {
            // Çift tıklanan kullanıcıya özel mesaj
            if (lstUsers.SelectedItem is string u && !u.Equals(_user, StringComparison.OrdinalIgnoreCase))
            {
                int idx = cmbTarget.Items.IndexOf(u);
                if (idx >= 0) cmbTarget.SelectedIndex = idx;
                txtMessage.Focus();
            }
        };
        FormClosing += (_, _) => _conn?.Dispose();
    }

    // ---------------- Bağlantı işlemleri ----------------

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        if (!int.TryParse(txtPort.Text, out int port) || port is < 1 or > 65535)
        {
            MessageBox.Show("Geçerli bir port girin (1-65535).", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var user = txtUser.Text.Trim();
        var room = txtRoom.Text.Trim();
        if (!Protocol.IsValidName(user))
        {
            MessageBox.Show("Kullanıcı adı 1-20 karakter olmalı; harf, rakam, _ veya - içerebilir.",
                "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (room.Length > 0 && !Protocol.IsValidName(room))
        {
            MessageBox.Show("Geçersiz oda adı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnConnect.Enabled = false;
        lblStatus.Text = "Bağlanıyor...";
        var conn = new ChatConnection();
        conn.LineReceived += line => OnUi(() => { if (conn == _conn) HandleLine(line); });
        conn.Disconnected += reason => OnUi(() => { if (conn == _conn) HandleDisconnected(reason); });

        // Sunucudan ilk satırlar (kullanıcı listesi vb.) ConnectAsync dönmeden gelebilir;
        // bu yüzden _conn ve _user bağlanmadan önce atanır, hata olursa geri alınır.
        _conn = conn;
        _user = user;
        lstUsers.CurrentUser = user;
        try
        {
            _room = await conn.ConnectAsync(txtHost.Text.Trim(), port, user, room);
            txtRoom.Text = _room;
            SetConnected(true);
            AddBubble(BubbleKind.System, "", $"Sunucuya bağlanıldı ({txtHost.Text.Trim()}:{port}).");
        }
        catch (SocketException ex)
        {
            conn.Dispose();
            ShowError($"Sunucuya bağlanılamadı: {ex.Message}");
        }
        catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or IOException or ArgumentException)
        {
            conn.Dispose();
            ShowError($"Bağlantı başarısız: {ex.Message}");
        }
        catch (Exception ex)
        {
            conn.Dispose();
            ShowError($"Beklenmeyen hata: {ex.Message}");
        }
        finally
        {
            if (!conn.IsConnected)
            {
                if (_conn == conn) { _conn = null; _user = ""; }
                btnConnect.Enabled = true;
            }
        }
    }

    private async void BtnDisconnect_Click(object? sender, EventArgs e)
    {
        if (_conn == null) return;
        var conn = _conn;
        await conn.DisconnectAsync();
        conn.Dispose();
        _conn = null;
        AddBubble(BubbleKind.System, "", "Bağlantı kesildi.");
        SetConnected(false);
    }

    private async void BtnSend_Click(object? sender, EventArgs e)
    {
        var text = txtMessage.Text.Trim();
        if (text.Length == 0 || _conn == null) return;
        try
        {
            string line = cmbTarget.SelectedIndex > 0
                ? Protocol.Build(Protocol.Pm, (string)cmbTarget.SelectedItem!, text)
                : Protocol.Build(Protocol.Msg, text);
            await _conn.SendAsync(line);
            txtMessage.Clear();
            txtMessage.Focus();
        }
        catch (Exception ex)
        {
            ShowError($"Mesaj gönderilemedi: {ex.Message}");
        }
    }

    private async void BtnChangeRoom_Click(object? sender, EventArgs e)
    {
        var room = txtRoom.Text.Trim();
        if (_conn == null) return;
        if (!Protocol.IsValidName(room))
        {
            MessageBox.Show("Geçersiz oda adı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try { await _conn.SendAsync(Protocol.Build(Protocol.Room, room)); }
        catch (Exception ex) { ShowError($"Oda değiştirilemedi: {ex.Message}"); }
    }

    // ---------------- Sunucudan gelen mesajlar ----------------

    private void HandleLine(string line)
    {
        switch (Protocol.CommandOf(line))
        {
            case Protocol.Msg:
            {
                var a = Protocol.ArgsOf(line, 4);              // oda, gönderen, saat, metin
                if (a.Length < 4) return;
                bool mine = a[1].Equals(_user, StringComparison.OrdinalIgnoreCase);
                AddBubble(mine ? BubbleKind.Mine : BubbleKind.Other, mine ? "" : a[1], a[3], a[2]);
                break;
            }
            case Protocol.Pm:
            {
                var a = Protocol.ArgsOf(line, 4);              // gönderen, alıcı, saat, metin
                if (a.Length < 4) return;
                bool mine = a[0].Equals(_user, StringComparison.OrdinalIgnoreCase);
                AddBubble(mine ? BubbleKind.PrivateMine : BubbleKind.Private,
                    mine ? $"özel → {a[1]}" : $"{a[0]} • özel", a[3], a[2]);
                break;
            }
            case Protocol.Sys:
            {
                var a = Protocol.ArgsOf(line, 2);
                if (a.Length < 2) return;
                AddBubble(BubbleKind.System, "", a[1], a[0]);
                break;
            }
            case Protocol.Users:
            {
                var a = Protocol.ArgsOf(line, 2);
                if (a.Length < 2) return;
                UpdateUsers(a[0], a[1].Split(',', StringSplitOptions.RemoveEmptyEntries));
                break;
            }
            case Protocol.Ok:                                  // oda değişikliği onayı
            {
                var a = Protocol.ArgsOf(line, 2);
                if (a.Length < 2) return;
                _room = a[1];
                txtRoom.Text = _room;
                AddBubble(BubbleKind.System, "", $"'{_room}' odasındasınız.");
                lblStatus.Text = $"Bağlı: {_user} @ {_room}";
                break;
            }
            case Protocol.Err:
            {
                var a = Protocol.ArgsOf(line, 1);
                AddBubble(BubbleKind.Error, "", $"Hata: {a.FirstOrDefault()}");
                break;
            }
        }
    }

    private void HandleDisconnected(string? reason)
    {
        _conn?.Dispose();
        _conn = null;
        AddBubble(BubbleKind.Error, "", $"Bağlantı koptu: {reason ?? "bilinmeyen neden"}");
        SetConnected(false);
    }

    // ---------------- Arayüz yardımcıları ----------------

    private void UpdateUsers(string room, string[] names)
    {
        lblUsers.Text = $"{room} odası ({names.Length})";
        lstUsers.CurrentUser = _user;
        lstUsers.Items.Clear();
        lstUsers.Items.AddRange(names);

        var previous = cmbTarget.SelectedItem as string;
        cmbTarget.Items.Clear();
        cmbTarget.Items.Add(EveryoneItem);
        foreach (var n in names.Where(n => !n.Equals(_user, StringComparison.OrdinalIgnoreCase)))
            cmbTarget.Items.Add(n);
        int idx = previous != null ? cmbTarget.Items.IndexOf(previous) : 0;
        cmbTarget.SelectedIndex = idx >= 0 ? idx : 0;
    }

    // Özel mesaj modunda gönder düğmesi mora döner (WhatsApp'ta yeşil, burada özel = mor).
    private void UpdateSendMode()
    {
        bool isPrivate = cmbTarget.SelectedIndex > 0;
        btnSend.NormalColor = isPrivate ? Theme.Violet : Theme.Green;
        txtMessage.PlaceholderText = isPrivate ? $"Özel mesaj → {cmbTarget.SelectedItem}" : "Bir mesaj yazın";
    }

    private void SetConnected(bool connected)
    {
        btnConnect.Enabled = !connected;
        btnDisconnect.Enabled = connected;
        btnChangeRoom.Enabled = connected;
        btnSend.Enabled = connected;
        txtMessage.Enabled = connected;
        cmbTarget.Enabled = connected;
        txtHost.Enabled = txtPort.Enabled = txtUser.Enabled = !connected;
        lblStatus.Text = connected ? $"Bağlı: {_user} @ {_room}" : "Bağlı değil";
        if (connected) txtMessage.Focus();
        else
        {
            lstUsers.Items.Clear();
            lblUsers.Text = "Odadaki kullanıcılar";
            cmbTarget.Items.Clear();
            cmbTarget.Items.Add(EveryoneItem);
            cmbTarget.SelectedIndex = 0;
        }
    }

    private void AddBubble(BubbleKind kind, string header, string body, string? time = null)
    {
        time ??= Protocol.Now();
        chatView.AddMessage(kind, header, body, time);
        SaveHistory($"[{time}] {(header.Length > 0 ? header + ": " : "")}{body}");
    }

    // İsteğe bağlı geliştirme: mesaj geçmişi history/ klasörüne kullanıcı bazlı dosyaya yazılır.
    private void SaveHistory(string text)
    {
        if (!chkSave.Checked || string.IsNullOrEmpty(_user)) return;
        try
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "history");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, $"history_{_user}.txt"), $"{DateTime.Now:yyyy-MM-dd} {text}{Environment.NewLine}");
        }
        catch { /* dosya hatası sohbeti durdurmasın */ }
    }

    private void ShowError(string message)
    {
        lblStatus.Text = "Hata";
        AddBubble(BubbleKind.Error, "", message);
        MessageBox.Show(message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void OnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action); else action();
    }
}
