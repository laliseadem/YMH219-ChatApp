using System.Net.Sockets;
using System.Text;

namespace ChatServer;

/// <summary>Sunucuya bağlı tek bir istemciyi temsil eder.</summary>
public class ClientSession
{
    private readonly TcpClient _tcp;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public StreamReader Reader { get; }
    public StreamWriter Writer { get; }
    public string Username { get; set; } = "";
    public string Room { get; set; } = "";
    public string Endpoint { get; }
    public DateTime ConnectedAt { get; } = DateTime.Now;

    public ClientSession(TcpClient tcp)
    {
        _tcp = tcp;
        Endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "?";
        var stream = tcp.GetStream();
        Reader = new StreamReader(stream, Encoding.UTF8);
        Writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
    }

    // Aynı soketa aynı anda iki yazma yapılmasın diye kilit kullanılır.
    public async Task SendAsync(string line)
    {
        await _writeLock.WaitAsync();
        try { await Writer.WriteLineAsync(line); }
        finally { _writeLock.Release(); }
    }

    public void Close()
    {
        try { _tcp.Close(); } catch { /* yok say */ }
    }
}
