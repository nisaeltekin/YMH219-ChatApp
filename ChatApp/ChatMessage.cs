using System.Text.Json;

namespace ChatApp
{
    // Sunucu ile istemci arasında gidip gelen mesaj türleri
    public enum MessageType
    {
        Join,          // İstemci -> Sunucu: "Bu kullanıcı adıyla katılmak istiyorum"
        JoinAccepted,  // Sunucu -> İstemci: Katılım kabul edildi
        JoinRejected,  // Sunucu -> İstemci: Katılım reddedildi (ör. ad kullanımda)
        Chat,          // Herkese açık mesaj
        Private,       // Özel mesaj
        System,        // Sunucu bildirimi (katıldı, ayrıldı, duyuru...)
        UserList       // Sunucu -> İstemci: Çevrimiçi kullanıcı listesi
    }

    // Ağ üzerinden gönderilen tek bir mesaj. Her mesaj tek satırlık JSON olarak gönderilir.
    public class ChatMessage
    {
        public MessageType Type { get; set; }
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string Text { get; set; } = "";
        public DateTime Time { get; set; } = DateTime.Now;
        public List<string> Users { get; set; } = new List<string>();

        // Nesneyi tek satırlık JSON metnine çevirir
        public string ToJson()
        {
            return JsonSerializer.Serialize(this);
        }

        // JSON metnini nesneye çevirir; bozuk veri gelirse null döner
        public static ChatMessage? FromJson(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<ChatMessage>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // Hazır mesaj oluşturan yardımcı metotlar
        public static ChatMessage CreateJoin(string userName) =>
            new ChatMessage { Type = MessageType.Join, From = userName };

        public static ChatMessage CreateJoinAccepted() =>
            new ChatMessage { Type = MessageType.JoinAccepted };

        public static ChatMessage CreateJoinRejected(string reason) =>
            new ChatMessage { Type = MessageType.JoinRejected, Text = reason };

        public static ChatMessage CreateChat(string from, string text) =>
            new ChatMessage { Type = MessageType.Chat, From = from, Text = text };

        public static ChatMessage CreatePrivate(string from, string to, string text) =>
            new ChatMessage { Type = MessageType.Private, From = from, To = to, Text = text };

        public static ChatMessage CreateSystem(string text) =>
            new ChatMessage { Type = MessageType.System, Text = text };

        public static ChatMessage CreateUserList(List<string> users) =>
            new ChatMessage { Type = MessageType.UserList, Users = users };
    }
}