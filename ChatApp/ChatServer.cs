using System.Net;
using System.Net.Sockets;

namespace ChatApp
{
    // Sunucu günlüğündeki satırların türü (arayüzde farklı renkte gösterilir)
    public enum LogType
    {
        Info,
        Chat,
        Private,
        Warning
    }

    // TcpListener ile istemcileri kabul eden ve mesajları dağıtan sohbet sunucusu
    public class ChatServer
    {
        private const int MaxMessageLength = 500;

        private readonly List<ClientConnection> _clients = new List<ClientConnection>();
        private readonly object _sync = new object();
        private TcpListener? _listener;

        public bool IsRunning { get; private set; }
        public int Port { get; private set; }

        public event Action<string, LogType>? Log; // Günlüğe yazılacak satır
        public event Action? ClientsChanged;       // Bağlı istemci listesi değişti

        // Bağlı istemcilerin anlık kopyası
        public List<ClientConnection> GetClients()
        {
            lock (_sync)
            {
                return _clients.ToList();
            }
        }

        // Sunucuyu başlatır. Port kullanımdaysa SocketException fırlatır (Form yakalar).
        public void Start(int port)
        {
            if (IsRunning)
            {
                return;
            }

            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            Port = port;
            IsRunning = true;
            Log?.Invoke($"Sunucu {port} portunda başlatıldı. İstemciler bekleniyor...", LogType.Info);
            _ = AcceptClientsAsync(_listener);
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            _listener?.Stop();

            foreach (ClientConnection client in GetClients())
            {
                client.Close();
            }

            lock (_sync)
            {
                _clients.Clear();
            }

            Log?.Invoke("Sunucu durduruldu. Tüm bağlantılar kapatıldı.", LogType.Warning);
            ClientsChanged?.Invoke();
        }

        // Sunucudan herkese duyuru gönderir
        public async Task SendAnnouncementAsync(string text)
        {
            Log?.Invoke($"Duyuru: {text}", LogType.Info);
            await BroadcastAsync(ChatMessage.CreateSystem($"Sunucu duyurusu: {text}"));
        }

        // Yeni bağlantıları sürekli kabul eden döngü
        private async Task AcceptClientsAsync(TcpListener listener)
        {
            while (IsRunning)
            {
                TcpClient tcpClient;
                try
                {
                    tcpClient = await listener.AcceptTcpClientAsync();
                }
                catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
                {
                    break; // Sunucu durduruldu
                }

                _ = HandleClientAsync(new ClientConnection(tcpClient));
            }
        }

        // Tek bir istemciyle konuşan döngü: önce katılım, sonra mesajlar
        private async Task HandleClientAsync(ClientConnection client)
        {
            bool joined = false;
            try
            {
                joined = await TryJoinAsync(client);
                if (!joined)
                {
                    return;
                }

                while (IsRunning)
                {
                    string? line = await client.ReadLineAsync();
                    if (line == null)
                    {
                        break; // İstemci bağlantıyı kapattı
                    }

                    ChatMessage? message = ChatMessage.FromJson(line);
                    if (message != null)
                    {
                        await ProcessMessageAsync(client, message);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
            {
                // Bağlantı beklenmedik şekilde koptu
            }
            finally
            {
                client.Close();
                if (joined)
                {
                    await RemoveClientAsync(client);
                }
            }
        }

        // İlk mesajın geçerli bir katılım isteği olup olmadığını kontrol eder
        private async Task<bool> TryJoinAsync(ClientConnection client)
        {
            string? firstLine = await client.ReadLineAsync();
            ChatMessage? join = firstLine == null ? null : ChatMessage.FromJson(firstLine);

            if (join == null || join.Type != MessageType.Join || string.IsNullOrWhiteSpace(join.From))
            {
                return false;
            }

            string userName = join.From.Trim();
            bool nameTaken;
            lock (_sync)
            {
                nameTaken = _clients.Any(c => c.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase));
            }

            if (nameTaken)
            {
                await client.SendAsync(ChatMessage.CreateJoinRejected($"'{userName}' kullanıcı adı zaten kullanılıyor."));
                Log?.Invoke($"{client.Address} adresinden gelen '{userName}' isteği reddedildi (ad kullanımda).", LogType.Warning);
                return false;
            }

            client.UserName = userName;
            lock (_sync)
            {
                _clients.Add(client);
            }

            await client.SendAsync(ChatMessage.CreateJoinAccepted());
            Log?.Invoke($"{userName} bağlandı ({client.Address}).", LogType.Info);
            ClientsChanged?.Invoke();

            await BroadcastAsync(ChatMessage.CreateSystem($"{userName} sohbete katıldı."));
            await BroadcastUserListAsync();
            return true;
        }

        private async Task ProcessMessageAsync(ClientConnection client, ChatMessage message)
        {
            string text = message.Text.Trim();
            if (text.Length == 0)
            {
                return;
            }
            if (text.Length > MaxMessageLength)
            {
                text = text.Substring(0, MaxMessageLength);
            }

            // Gönderen adını ve zamanı sunucu belirler (istemci başkası gibi davranamasın)
            message.From = client.UserName;
            message.Text = text;
            message.Time = DateTime.Now;
            client.MessageCount++;
            ClientsChanged?.Invoke();

            if (message.Type == MessageType.Chat)
            {
                Log?.Invoke($"{message.From}: {text}", LogType.Chat);
                await BroadcastAsync(message);
            }
            else if (message.Type == MessageType.Private)
            {
                ClientConnection? target = FindClient(message.To);
                if (target == null)
                {
                    await client.SendAsync(ChatMessage.CreateSystem($"'{message.To}' adlı kullanıcı bulunamadı."));
                    return;
                }

                Log?.Invoke($"[Özel] {message.From} -> {target.UserName}: {text}", LogType.Private);
                message.To = target.UserName;
                await target.SendAsync(message);
                if (target != client)
                {
                    await client.SendAsync(message); // Gönderen de kendi özel mesajını görsün
                }
            }
        }

        private async Task RemoveClientAsync(ClientConnection client)
        {
            bool removed;
            lock (_sync)
            {
                removed = _clients.Remove(client);
            }

            if (!removed || !IsRunning)
            {
                return;
            }

            Log?.Invoke($"{client.UserName} ayrıldı.", LogType.Warning);
            ClientsChanged?.Invoke();
            await BroadcastAsync(ChatMessage.CreateSystem($"{client.UserName} sohbetten ayrıldı."));
            await BroadcastUserListAsync();
        }

        private ClientConnection? FindClient(string userName)
        {
            lock (_sync)
            {
                return _clients.FirstOrDefault(c => c.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase));
            }
        }

        private async Task BroadcastAsync(ChatMessage message)
        {
            foreach (ClientConnection client in GetClients())
            {
                await client.SendAsync(message);
            }
        }

        private async Task BroadcastUserListAsync()
        {
            List<string> names = GetClients().Select(c => c.UserName).OrderBy(n => n).ToList();
            await BroadcastAsync(ChatMessage.CreateUserList(names));
        }
    }
}