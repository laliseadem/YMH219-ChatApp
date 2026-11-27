namespace ChatServer;

/// <summary>Oda mesajlarını ve sistem olaylarını günlük dosyaya ekler (isteğe bağlı geliştirme).</summary>
public class HistoryLogger
{
    private readonly object _lock = new();
    private readonly string _dir = Path.Combine(AppContext.BaseDirectory, "history");

    public void Write(string line)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(_dir);
                var file = Path.Combine(_dir, $"chat-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd} {line}{Environment.NewLine}");
            }
        }
        catch { /* dosya hatası sohbeti durdurmasın */ }
    }
}
