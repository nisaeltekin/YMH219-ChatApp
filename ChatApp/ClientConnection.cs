using System.Net.Sockets;
using System.Text;

namespace ChatApp
{
    // Sunucu tarafında, bağlı olan tek bir istemciyi temsil eder
    public class ClientConnection
    {
        private readonly TcpClient _tcpClient;
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;
        private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1); // Aynı anda tek yazma

        public string UserName { get; set; } = "";
        public string Address { get; }                       // IP:Port
        public DateTime ConnectedAt { get; } = DateTime.Now; // Bağlanma zamanı
        public int MessageCount { get; set; }                // Gönderdiği mesaj sayısı

        public ClientConnection(TcpClient tcpClient)
        {
            _tcpClient = tcpClient;
            NetworkStream stream = tcpClient.GetStream();
            _reader = new StreamReader(stream, Encoding.UTF8);
            _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            Address = tcpClient.Client.RemoteEndPoint?.ToString() ?? "bilinmiyor";
        }

        // İstemciden bir satır okur; bağlantı kapandıysa null döner
        public async Task<string?> ReadLineAsync()
        {
            return await _reader.ReadLineAsync();
        }

        // İstemciye mesaj gönderir; bağlantı kopmuşsa sessizce geçer (okuma döngüsü temizler)
        public async Task SendAsync(ChatMessage message)
        {
            await _writeLock.WaitAsync();
            try
            {
                await _writer.WriteLineAsync(message.ToJson());
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException)
            {
                // Bağlantı kopmuş; istemci okuma döngüsünde listeden çıkarılacak
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public void Close()
        {
            _tcpClient.Close();
        }
    }
}