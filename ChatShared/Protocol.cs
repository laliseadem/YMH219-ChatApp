namespace ChatShared;

/// <summary>
/// İstemci ile sunucu arasındaki satır tabanlı metin protokolü.
/// Her mesaj tek satırdır: KOMUT|arg1|arg2|...  (son argüman '|' içerebilir)
/// </summary>
public static class Protocol
{
    public const char Sep = '|';
    public const string DefaultRoom = "Genel";
    public const int MaxNameLength = 20;

    // İstemci -> Sunucu
    public const string Join = "JOIN";    // JOIN|kullanıcı|oda
    public const string Msg = "MSG";      // MSG|metin
    public const string Pm = "PM";        // PM|hedefKullanıcı|metin
    public const string Room = "ROOM";    // ROOM|yeniOda
    public const string Leave = "LEAVE";  // LEAVE

    // Sunucu -> İstemci
    public const string Ok = "OK";        // OK|kullanıcı|oda
    public const string Err = "ERR";      // ERR|açıklama
    public const string Sys = "SYS";      // SYS|saat|metin
    public const string Users = "USERS";  // USERS|oda|u1,u2,u3
    // MSG ve PM sunucudan istemciye de gider:
    //   MSG|oda|gönderen|saat|metin
    //   PM|gönderen|alıcı|saat|metin

    public static string Build(params string[] parts) => string.Join(Sep, parts);

    public static string CommandOf(string line)
    {
        int i = line.IndexOf(Sep);
        return i < 0 ? line : line[..i];
    }

    /// <summary>Komuttan sonraki en fazla <paramref name="maxArgs"/> argümanı döndürür.</summary>
    public static string[] ArgsOf(string line, int maxArgs)
    {
        var parts = line.Split(Sep, maxArgs + 1);
        return parts.Skip(1).ToArray();
    }

    /// <summary>Kullanıcı ve oda adları: 1-20 karakter, harf/rakam/_/-</summary>
    public static bool IsValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > MaxNameLength) return false;
        return name.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');
    }

    public static string Now() => DateTime.Now.ToString("HH:mm:ss");
}
