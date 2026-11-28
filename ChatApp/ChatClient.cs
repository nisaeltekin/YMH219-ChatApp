using System.Net.Sockets;
using System.Text;

namespace ChatApp
{
    // TcpClient ile sunucuya bağlanan sohbet istemcisi
    public class ChatClient
    {
        private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);
        private TcpClient? _tcpClient;
        private StreamReader? _reader;
        private StreamWriter? _writer;

        public bool IsConnected { get; private set; }
        public string UserName { get; private set; } = "";

        public event Action<ChatMessage>? MessageReceived;   // Sohbet, özel veya sistem mesajı geldi
        public event Action<List<string>>? UserListReceived; // Çevrimiçi kullanıcı listesi geldi
        public event Action<string>? Disconnected;           // Bağlantı beklenmedik şekilde koptu

        // Sunucuya bağlanır ve kullanıcı adıyla katılır.
        // Hata durumunda istisna fırlatır: SocketException, OperationCanceledException (zaman aşımı),
        // InvalidOperationException (kullanıcı adı reddedildi), IOException.
        public async Task ConnectAsync(string host, int port, string userName)
        {
            _tcpClient = new TcpClient();
            try
            {
                using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await _tcpClient.ConnectAsync(host, port, timeout.Token);

                NetworkStream stream = _tcpClient.GetStream();
                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

                await _writer.WriteLineAsync(ChatMessage.CreateJoin(userName).ToJson());

                string? line = await _reader.ReadLineAsync(timeout.Token);
                ChatMessage? answer = line == null ? null : ChatMessage.FromJson(line);

                if (answer?.Type == MessageType.JoinRejected)
                {
                    throw new InvalidOperationException(answer.Text);
                }
                if (answer?.Type != MessageType.JoinAccepted)
                {
                    throw new IOException("Sunucudan geçerli bir yanıt alınamadı.");
                }
            }
            catch
            {
                _tcpClient.Close();
                throw;
            }

            UserName = userName;
            IsConnected = true;
            _ = ReceiveMessagesAsync();
        }

        // Herkese (toUser boşsa) veya tek bir kullanıcıya mesaj gönderir
        public async Task SendAsync(string text, string? toUser)
        {
            if (!IsConnected || _writer == null)
            {
                throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");
            }

            ChatMessage message = string.IsNullOrEmpty(toUser)
                ? ChatMessage.CreateChat(UserName, text)
                : ChatMessage.CreatePrivate(UserName, toUser, text);

            await _writeLock.WaitAsync();
            try
            {
                await _writer.WriteLineAsync(message.ToJson());
            }
            finally
            {
                _writeLock.Release();
            }
        }

        // Kullanıcının isteğiyle bağlantıyı kapatır
        public void Disconnect()
        {
            if (!IsConnected)
            {
                return;
            }

            IsConnected = false;
            _tcpClient?.Close();
        }

        // Sunucudan gelen mesajları sürekli okuyan döngü
        private async Task ReceiveMessagesAsync()
        {
            string reason = "Sunucu bağlantıyı kapattı.";
            try
            {
                while (true)
                {
                    string? line = await _reader!.ReadLineAsync();
                    if (line == null)
                    {
                        break;
                    }

                    ChatMessage? message = ChatMessage.FromJson(line);
                    if (message == null)
                    {
                        continue;
                    }

                    if (message.Type == MessageType.UserList)
                    {
                        UserListReceived?.Invoke(message.Users);
                    }
                    else
                    {
                        MessageReceived?.Invoke(message);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
            {
                reason = "Sunucuyla bağlantı koptu.";
            }

            // Bağlantıyı kullanıcı kesmediyse (sunucu kapandı, ağ koptu) bildir
            if (IsConnected)
            {
                IsConnected = false;
                _tcpClient?.Close();
                Disconnected?.Invoke(reason);
            }
        }
    }
}