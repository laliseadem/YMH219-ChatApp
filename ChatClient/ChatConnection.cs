using System.Net.Sockets;
using System.Text;
using ChatShared;

namespace ChatClient;

/// <summary>Sunucuyla TCP bağlantısını yönetir; arayüzden bağımsızdır.</summary>
public class ChatConnection : IDisposable
{
    private TcpClient? _tcp;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private volatile bool _closing;

    /// <summary>Sunucudan gelen her satır (arka plan iş parçacığında tetiklenir).</summary>
    public event Action<string>? LineReceived;
    /// <summary>Bağlantı kullanıcı istemeden koptuğunda tetiklenir.</summary>
    public event Action<string?>? Disconnected;

    public bool IsConnected => _tcp?.Connected == true && !_closing;

    /// <summary>Bağlanır, JOIN gönderir, sunucunun onayını bekler. Başarılıysa odanın adını döndürür.</summary>
    public async Task<string> ConnectAsync(string host, int port, string user, string room, int timeoutMs = 5000)
    {
        var tcp = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(timeoutMs);
            await tcp.ConnectAsync(host, port, timeout.Token);

            var stream = tcp.GetStream();
            var reader = new StreamReader(stream, Encoding.UTF8);
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

            await writer.WriteLineAsync(Protocol.Build(Protocol.Join, user, room));
            var reply = await reader.ReadLineAsync(timeout.Token)
                        ?? throw new IOException("Sunucu bağlantıyı kapattı.");

            var cmd = Protocol.CommandOf(reply);
            if (cmd == Protocol.Err)
                throw new InvalidOperationException(Protocol.ArgsOf(reply, 1).FirstOrDefault() ?? "Sunucu bağlantıyı reddetti.");
            if (cmd != Protocol.Ok)
                throw new InvalidOperationException("Sunucudan beklenmeyen yanıt alındı.");

            var joinedRoom = Protocol.ArgsOf(reply, 2).ElementAtOrDefault(1) ?? room;

            _tcp = tcp;
            _writer = writer;
            _closing = false;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _ = Task.Run(() => ReceiveLoopAsync(reader, token));
            return joinedRoom;
        }
        catch (OperationCanceledException)
        {
            tcp.Dispose();
            throw new TimeoutException("Sunucudan zamanında yanıt alınamadı.");
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    public async Task SendAsync(string line)
    {
        if (!IsConnected || _writer == null) throw new InvalidOperationException("Bağlı değilsiniz.");
        await _sendLock.WaitAsync();
        try { await _writer.WriteLineAsync(line); }
        finally { _sendLock.Release(); }
    }

    /// <summary>Kullanıcı isteğiyle bağlantıyı düzgünce keser.</summary>
    public async Task DisconnectAsync()
    {
        if (_closing) return;
        try { await SendAsync(Protocol.Leave); } catch { /* zaten kopmuş olabilir */ }
        _closing = true;
        Cleanup();
    }

    private async Task ReceiveLoopAsync(StreamReader reader, CancellationToken ct)
    {
        string? reason = null;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line == null) { reason = "Sunucu bağlantıyı kapattı."; break; }
                LineReceived?.Invoke(line);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { reason = ex.Message; }

        if (!_closing)
        {
            _closing = true;
            Cleanup();
            Disconnected?.Invoke(reason);
        }
    }

    private void Cleanup()
    {
        try { _cts?.Cancel(); } catch { }
        try { _tcp?.Close(); } catch { }
    }

    public void Dispose()
    {
        _closing = true;
        Cleanup();
        _sendLock.Dispose();
    }
}
