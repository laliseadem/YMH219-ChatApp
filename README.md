# YMH219-ChatApp

İstemci-Sunucu mimarisiyle çalışan, TCP tabanlı bir sohbet uygulaması. YMH219 dersi 5. ödevi için geliştirilmiştir.
Sunucu ve istemci ayrı Windows Forms uygulamalarıdır; aynı bilgisayarda ya da aynı yerel ağda çalışır.

## Özellikler

**Temel gereksinimler**
- Sunucu (`TcpListener`) ve en az bir istemci (`TcpClient`); `StreamReader`/`StreamWriter` ile satır tabanlı iletişim
- Kullanıcı adı ile bağlanma, **Bağlan / Mesaj Gönder / Bağlantıyı Kes** işlevleri
- Gönderilen ve alınan tüm mesajlar saat bilgisiyle gösterilir
- Bağlantı hataları (sunucu kapalı, zaman aşımı, bağlantı kopması, aynı kullanıcı adı vb.) uygulama kapanmadan bildirilir
- Sunucuda bağlı istemcilerin kullanıcı adı, IP:port, oda ve bağlanma zamanı listelenir

**İsteğe bağlı geliştirmeler**
- Birden fazla istemci aynı odaya katılabilir; istemci çalışırken odaya geçebilir
- Özel mesaj: sağdaki listede kullanıcıya çift tıkla ya da alıcıyı açılır listeden seç
- Mesaj geçmişi dosyaya kaydedilir (istemci: `history/history_<kullanıcı>.txt`, sunucu: `history/chat-<tarih>.log`)

## Tasarım
Arayüz WhatsApp/Telegram'dan esinlenmiştir: tüm mesajlar (sistem ve hata bildirimleri dahil) balon içinde gösterilir,
kendi mesajlarım sağda, diğerlerinin mesajları solda durur. Renk paleti üçlü (triadic) uyuma dayanır:
**yeşil** (ana renk, bağlan/gönder, kendi mesajlarım), **turuncu** (bağlantıyı kes, hata/uyarı), **mor** (özel mesaj ve oda değiştirme).
Zemin sıcak bej olduğu için yeşil ve turuncu birbirinden iyi ayrışır (60-30-10 kuralı).

## Kullanılan teknolojiler
- C# / .NET 10, Windows Forms
- `System.Net.Sockets` (`TcpListener`, `TcpClient`), `StreamReader` / `StreamWriter`
- `async` / `await`, `CancellationToken`, `ConcurrentDictionary`, `SemaphoreSlim`

## Proje yapısı
| Klasör | Açıklama |
|---|---|
| `ChatShared` | Ortak protokol sabitleri ve yardımcıları (`Protocol.cs`) |
| `ChatUi` | Ortak görünüm: renk paleti, yuvarlak buton ve panel (iki projeye de bağlanır) |
| `ChatServer` | Sunucu arayüzü (`ServerForm`) ve mantığı (`ChatHost`, `ClientSession`, `HistoryLogger`) |
| `ChatClient` | İstemci arayüzü (`ClientForm`, `ChatView`, `MessageRow`, `UserListBox`) ve ağ katmanı (`ChatConnection`) |

## Protokol (özet)
Her mesaj tek satırdır: `KOMUT|arg1|arg2|...`

| Yön | Komutlar |
|---|---|
| İstemci → Sunucu | `JOIN\|kullanıcı\|oda`, `MSG\|metin`, `PM\|hedef\|metin`, `ROOM\|oda`, `LEAVE` |
| Sunucu → İstemci | `OK`, `ERR`, `MSG`, `PM`, `SYS`, `USERS` |

## Çalıştırma adımları
Gereksinimler: Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/<kullanici-adi>/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet build ChatApp.sln

# Terminal 1 - sunucu
dotnet run --project ChatServer

# Terminal 2 ve 3 - istemciler
dotnet run --project ChatClient
dotnet run --project ChatClient
```

1. Sunucuda portu (varsayılan 5000) girip **Başlat**'a tıklayın.
2. İstemcide sunucu IP'sini (aynı bilgisayar için `127.0.0.1`), portu, kullanıcı adını ve odayı girip **Bağlan**'a tıklayın.
3. Aynı ağdaki başka bir bilgisayardan bağlanmak için sunucu IP'sini girin ve Windows Güvenlik Duvarı'nda portu açın.

## Ekran görüntüleri
![Sunucu](docs/server.png)
![İstemci](docs/client.png)


## Öğrenci
**Ad Soyad:** _Lalise Adem Wado_  
**Öğrenci No:** _240541610_
