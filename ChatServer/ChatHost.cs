using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using ChatShared;

namespace ChatServer;

/// <summary>Arayüzden bağımsız sohbet sunucusu mantığı: dinler, istemcileri yönetir, mesajları dağıtır.</summary>
public class ChatHost
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private readonly ConcurrentDictionary<string, ClientSession> _clients = new(StringComparer.OrdinalIgnoreCase);
    private readonly HistoryLogger _history = new();

    public event Action<string>? Log;
    public event Action? ClientsChanged;

    public bool IsRunning => _listener != null;

    public IReadOnlyList<ClientSession> GetClients() =>
        _clients.Values.OrderBy(c => c.ConnectedAt).ToList();

    public void Start(int port)
    {
        if (IsRunning) return;
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();                       // port doluysa SocketException fırlatır (arayüz yakalar)
        _listener = listener;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        RaiseLog($"Sunucu başlatıldı. Port {port} dinleniyor.");
        _ = Task.Run(() => AcceptLoopAsync(listener, token));
    }

    public void Stop()
    {
        if (!IsRunning) return;
        _cts!.Cancel();
        _listener!.Stop();
        _listener = null;
        foreach (var c in _clients.Values) c.Close();
        _clients.Clear();
        ClientsChanged?.Invoke();
        RaiseLog("Sunucu durduruldu.");
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var tcp = await listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(() => HandleClientAsync(tcp, ct));
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { RaiseLog($"Bağlantı kabul hatası: {ex.Message}"); }
        }
    }

    private async Task HandleClientAsync(TcpClient tcp, CancellationToken ct)
    {
        var session = new ClientSession(tcp);
        bool registered = false;
        try
        {
            // 1) İlk satır JOIN olmalı
            var first = await session.Reader.ReadLineAsync(ct);
            if (first == null || Protocol.CommandOf(first) != Protocol.Join)
            {
                await session.SendAsync(Protocol.Build(Protocol.Err, "İlk komut JOIN olmalıdır."));
                return;
            }
            var args = Protocol.ArgsOf(first, 2);
            string name = args.Length > 0 ? args[0].Trim() : "";
            string room = args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]) ? args[1].Trim() : Protocol.DefaultRoom;

            if (!Protocol.IsValidName(name))
            {
                await session.SendAsync(Protocol.Build(Protocol.Err, "Geçersiz kullanıcı adı (1-20 karakter; harf, rakam, _ veya -)."));
                return;
            }
            if (!Protocol.IsValidName(room))
            {
                await session.SendAsync(Protocol.Build(Protocol.Err, "Geçersiz oda adı."));
                return;
            }

            session.Username = name;
            session.Room = room;
            if (!_clients.TryAdd(name, session))
            {
                await session.SendAsync(Protocol.Build(Protocol.Err, "Bu kullanıcı adı zaten kullanımda."));
                return;
            }
            registered = true;

            await session.SendAsync(Protocol.Build(Protocol.Ok, name, room));
            RaiseLog($"{name} bağlandı ({session.Endpoint}) -> oda: {room}");
            ClientsChanged?.Invoke();
            await BroadcastSystemAsync(room, $"{name} odaya katıldı.");
            await BroadcastUsersAsync(room);

            // 2) Komut döngüsü
            while (!ct.IsCancellationRequested)
            {
                var line = await session.Reader.ReadLineAsync(ct);
                if (line == null) break;           // istemci bağlantıyı kapattı
                if (line.Length == 0) continue;

                switch (Protocol.CommandOf(line))
                {
                    case Protocol.Msg:
                        await HandleMessageAsync(session, line);
                        break;
                    case Protocol.Pm:
                        await HandlePrivateAsync(session, line);
                        break;
                    case Protocol.Room:
                        await HandleRoomChangeAsync(session, line);
                        break;
                    case Protocol.Leave:
                        return;
                    default:
                        await session.SendAsync(Protocol.Build(Protocol.Err, "Bilinmeyen komut."));
                        break;
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (IOException) { }                    // istemci aniden koptu
        catch (ObjectDisposedException) { }
        catch (Exception ex) { RaiseLog($"İstemci hatası ({session.Username}): {ex.Message}"); }
        finally
        {
            if (registered)
            {
                _clients.TryRemove(new KeyValuePair<string, ClientSession>(session.Username, session));
                RaiseLog($"{session.Username} ayrıldı.");
                ClientsChanged?.Invoke();
                if (!ct.IsCancellationRequested)
                {
                    await BroadcastSystemAsync(session.Room, $"{session.Username} ayrıldı.");
                    await BroadcastUsersAsync(session.Room);
                }
            }
            session.Close();
        }
    }

    private async Task HandleMessageAsync(ClientSession s, string line)
    {
        var a = Protocol.ArgsOf(line, 1);
        var text = a.Length > 0 ? a[0].Trim() : "";
        if (text.Length == 0) return;

        var time = Protocol.Now();
        _history.Write($"[{time}] [{s.Room}] {s.Username}: {text}");
        await BroadcastAsync(s.Room, Protocol.Build(Protocol.Msg, s.Room, s.Username, time, text));
    }

    private async Task HandlePrivateAsync(ClientSession s, string line)
    {
        var a = Protocol.ArgsOf(line, 2);
        if (a.Length < 2 || string.IsNullOrWhiteSpace(a[1])) return;

        if (!_clients.TryGetValue(a[0], out var target))
        {
            await s.SendAsync(Protocol.Build(Protocol.Err, $"'{a[0]}' kullanıcısı bulunamadı."));
            return;
        }
        var msg = Protocol.Build(Protocol.Pm, s.Username, target.Username, Protocol.Now(), a[1].Trim());
        await target.SendAsync(msg);
        if (target != s) await s.SendAsync(msg);   // gönderen de kendi mesajını görsün
    }

    private async Task HandleRoomChangeAsync(ClientSession s, string line)
    {
        var a = Protocol.ArgsOf(line, 1);
        var newRoom = a.Length > 0 ? a[0].Trim() : "";
        if (!Protocol.IsValidName(newRoom))
        {
            await s.SendAsync(Protocol.Build(Protocol.Err, "Geçersiz oda adı."));
            return;
        }
        var oldRoom = s.Room;
        if (string.Equals(oldRoom, newRoom, StringComparison.OrdinalIgnoreCase)) return;

        s.Room = newRoom;
        await s.SendAsync(Protocol.Build(Protocol.Ok, s.Username, newRoom));
        RaiseLog($"{s.Username}: {oldRoom} -> {newRoom}");
        ClientsChanged?.Invoke();

        await BroadcastSystemAsync(oldRoom, $"{s.Username} '{newRoom}' odasına geçti.");
        await BroadcastSystemAsync(newRoom, $"{s.Username} odaya katıldı.");
        await BroadcastUsersAsync(oldRoom);
        await BroadcastUsersAsync(newRoom);
    }

    private async Task BroadcastAsync(string room, string line)
    {
        foreach (var c in _clients.Values.Where(c => string.Equals(c.Room, room, StringComparison.OrdinalIgnoreCase)))
        {
            try { await c.SendAsync(line); }
            catch { /* kopan istemciyi kendi döngüsü temizler */ }
        }
    }

    private Task BroadcastSystemAsync(string room, string text)
    {
        var time = Protocol.Now();
        _history.Write($"[{time}] [{room}] * {text}");
        return BroadcastAsync(room, Protocol.Build(Protocol.Sys, time, text));
    }

    private Task BroadcastUsersAsync(string room)
    {
        var names = _clients.Values
            .Where(c => string.Equals(c.Room, room, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Username).OrderBy(n => n);
        return BroadcastAsync(room, Protocol.Build(Protocol.Users, room, string.Join(',', names)));
    }

    private void RaiseLog(string text) => Log?.Invoke($"[{Protocol.Now()}] {text}");
}
