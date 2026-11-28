# YMH219 - İstemci-Sunucu Chat Uygulaması

Nesne Tabanlı Programlama (YMH 219) dersi için C# ve Windows Forms ile geliştirilmiş, TCP/IP tabanlı bir istemci-sunucu sohbet uygulamasıdır. Bir sunucu ve birden fazla istemci aynı bilgisayarda veya aynı yerel ağda mesajlaşabilir.

## Kullanılan Teknolojiler
- C# / .NET 10
- Windows Forms
- `System.Net.Sockets` (TcpListener, TcpClient, NetworkStream)
- StreamReader / StreamWriter
- async / await
- System.Text.Json (mesajlar tek satırlık JSON olarak gönderilir)
- Harici NuGet paketi kullanılmamıştır.

## Kurulum ve Çalıştırma
1. Depoyu klonlayın: `git clone https://github.com/nisaeltekin/YMH219-ChatApp.git`
2. `YMH219-ChatApp.slnx` dosyasını Visual Studio ile açın ve **F5** ile çalıştırın.
3. Açılan başlangıç penceresinden **Sunucu Penceresini Aç** → **Sunucuyu Başlat** (varsayılan port: 5000).
4. **Yeni İstemci Penceresi Aç** ile bir veya daha fazla istemci açın, kullanıcı adı yazıp **Bağlan**'a basın.
   - Aynı bilgisayar için sunucu IP'si: `127.0.0.1`
   - Aynı ağdaki başka bir bilgisayar için: sunucu penceresinde yazan IP adresi (ör. `192.168.1.x`). Programı o bilgisayarda çalıştırıp yalnızca istemci açmanız yeterlidir.
   - Windows Güvenlik Duvarı izin isterse **İzin ver** seçilmelidir.

## Temel Özellikler
**Sunucu**
- Seçilen portta TcpListener ile dinleme, Başlat / Durdur
- Bağlı istemcilerin listesi: kullanıcı adı, IP:Port, bağlanma zamanı, mesaj sayısı
- Tüm olayların zaman bilgisiyle renkli günlüğü (bağlanma, ayrılma, mesajlar, reddedilen istekler)
- Tüm istemcilere duyuru gönderme
- Günlüğü .txt dosyasına kaydetme

**İstemci**
- Sunucu IP, port ve kullanıcı adı ile bağlanma
- Bağlan / Mesaj Gönder / Bağlantıyı Kes
- Gönderilen ve alınan mesajların zaman bilgisiyle gösterimi (kendi mesajlar mavi, özel mesajlar mor, sistem mesajları gri)
- Çevrimiçi kullanıcı listesi
- **Özel mesaj:** Alıcı listesinden kullanıcı seçerek veya kullanıcıya çift tıklayarak
- Mesaj geçmişini .txt dosyasına kaydetme

**Hata yönetimi**
- Sunucu kapalıyken, yanlış IP/port girildiğinde veya bağlantı zaman aşımına uğradığında açıklayıcı hata mesajı
- Aynı kullanıcı adıyla ikinci kez bağlanılamaz (sunucu reddeder, istemci bilgilendirilir)
- Sunucu kapandığında veya bağlantı koptuğunda istemci çökmez, kullanıcıya bildirir
- Port kullanımdaysa sunucu çökmeden uyarı verir

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `ChatMessage` | Ağ üzerinden gönderilen mesaj (tür, gönderen, alıcı, metin, zaman), JSON dönüşümü |
| `ChatServer` | TcpListener ile istemcileri kabul eder, mesajları herkese veya tek kişiye iletir |
| `ClientConnection` | Sunucu tarafında bağlı tek bir istemci (adres, bağlanma zamanı, mesaj sayısı) |
| `ChatClient` | TcpClient ile sunucuya bağlanır, mesaj gönderir ve alır |
| `HistoryFile` | Mesaj geçmişini .txt dosyasına yazar |
| `ChatFormBase` | Tüm pencerelerin ortak temel sınıfı (kalıtım): başlık, düğme stili, renkli yazı, thread güvenli arayüz güncelleme |
| `ServerForm` | Sunucu penceresi |
| `ClientForm` | İstemci penceresi |
| `Form1` | Başlangıç penceresi (sunucu / istemci açma) |

## Ekran Görüntüleri

### Sunucu
![Sunucu](screenshots/sunucu.png)

### İstemci - Ayşe
![İstemci Ayşe](screenshots/istemci-ayse.png)

### İstemci - Mehmet (özel mesaj)
![İstemci Mehmet](screenshots/istemci-mehmet.png)

### Sunucu Kapandığında İstemcinin Uyarısı
![Bağlantı Hatası](screenshots/baglanti-hatasi.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Mesajlar şifrelenmeden gönderilir; uygulama yalnızca ders kapsamında yerel ağ kullanımı içindir.
- Mesaj geçmişi yalnızca bellekte tutulur; kalıcı olması için "Geçmişi Kaydet" kullanılmalıdır.
- Tek bir sohbet odası vardır; çoklu oda desteği yoktur.
- Mesaj uzunluğu 500 karakterle sınırlıdır.

## Öğrenci Bilgileri
- **Ad Soyad:** Nisanur Eltekin
- **Öğrenci No:** 250541100