using System.Net;
using System.Net.Sockets;

namespace ChatApp
{
    // Sunucu penceresi: sunucuyu başlatır/durdurur, bağlı istemcileri ve mesaj günlüğünü gösterir
    public class ServerForm : ChatFormBase
    {
        private readonly ChatServer _server = new ChatServer();

        // Ayar satırı
        private readonly FlowLayoutPanel pnlSettings = new FlowLayoutPanel();
        private readonly NumericUpDown numPort = new NumericUpDown();
        private readonly Button btnStart = new Button();
        private readonly Button btnStop = new Button();
        private readonly Label lblAddresses = new Label();

        // Sağ: bağlı istemciler
        private readonly Panel pnlRight = new Panel();
        private readonly Label lblClientsTitle = new Label();
        private readonly ListView lvClients = new ListView();

        // Orta: günlük
        private readonly Panel pnlCenter = new Panel();
        private readonly RichTextBox rtbLog = new RichTextBox();

        // Alt: duyuru ve kaydetme
        private readonly Panel pnlBottom = new Panel();
        private readonly TextBox txtAnnouncement = new TextBox();
        private readonly Button btnAnnounce = new Button();
        private readonly Button btnSaveLog = new Button();

        public ServerForm()
        {
            Text = "Sohbet Sunucusu - YMH219 ChatApp";
            ClientSize = new Size(1000, 600);
            MinimumSize = new Size(940, 560);

            CreateHeader("Sohbet Sunucusu");
            CreateSettingsBar();
            CreateClientList();
            CreateLogArea();
            CreateBottomBar();

            // Yerleşim sırası: önce ortadaki alan, en son kenarlar
            Controls.Add(pnlCenter);
            Controls.Add(pnlRight);
            Controls.Add(pnlBottom);
            Controls.Add(pnlSettings);
            Controls.Add(pnlHeader);

            // Sunucu olayları -> arayüz
            _server.Log += (text, type) => RunOnUi(() => AddLog(text, type));
            _server.ClientsChanged += () => RunOnUi(RefreshClientList);

            btnStart.Click += BtnStart_Click;
            btnStop.Click += BtnStop_Click;
            btnAnnounce.Click += async (s, e) => await SendAnnouncementAsync();
            txtAnnouncement.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SendAnnouncementAsync();
                }
            };
            btnSaveLog.Click += (s, e) => SaveHistory("SOHBET SUNUCUSU GÜNLÜĞÜ", "sunucu_gunlugu", rtbLog.Lines);
            FormClosing += (s, e) => _server.Stop();

            UpdateUi();
            RefreshClientList();
        }

        // ---------------- ARAYÜZ ----------------

        private void CreateSettingsBar()
        {
            pnlSettings.Dock = DockStyle.Top;
            pnlSettings.Height = 58;
            pnlSettings.Padding = new Padding(12, 11, 12, 0);
            pnlSettings.WrapContents = false;

            numPort.Minimum = 1024;
            numPort.Maximum = 65535;
            numPort.Value = 5000;
            numPort.Width = 90;
            numPort.Margin = new Padding(0, 6, 14, 0);

            StyleButton(btnStart, "Sunucuyu Başlat", GreenColor, 150);
            btnStart.Margin = new Padding(0, 0, 8, 0);
            StyleButton(btnStop, "Durdur", RedColor, 110);
            btnStop.Margin = new Padding(0, 0, 18, 0);

            lblAddresses.AutoSize = true;
            lblAddresses.ForeColor = GrayColor;
            lblAddresses.Margin = new Padding(0, 9, 0, 0);
            lblAddresses.Text = "Bu bilgisayarın IP adresleri: " + GetLocalAddresses();

            pnlSettings.Controls.Add(CreateFieldLabel("Port:"));
            pnlSettings.Controls.Add(numPort);
            pnlSettings.Controls.Add(btnStart);
            pnlSettings.Controls.Add(btnStop);
            pnlSettings.Controls.Add(lblAddresses);
        }

        private void CreateClientList()
        {
            pnlRight.Dock = DockStyle.Right;
            pnlRight.Width = 420;
            pnlRight.Padding = new Padding(6, 4, 12, 8);

            lblClientsTitle.Dock = DockStyle.Top;
            lblClientsTitle.Height = 28;
            lblClientsTitle.Font = new Font("Segoe UI", 11, FontStyle.Bold);

            lvClients.Dock = DockStyle.Fill;
            lvClients.View = View.Details;
            lvClients.FullRowSelect = true;
            lvClients.GridLines = true;
            lvClients.Columns.Add("Kullanıcı", 110);
            lvClients.Columns.Add("Adres (IP:Port)", 150);
            lvClients.Columns.Add("Bağlanma", 80);
            lvClients.Columns.Add("Mesaj", 55);

            pnlRight.Controls.Add(lvClients);
            pnlRight.Controls.Add(lblClientsTitle);
        }

        private void CreateLogArea()
        {
            pnlCenter.Dock = DockStyle.Fill;
            pnlCenter.Padding = new Padding(12, 4, 6, 8);

            Label lblLogTitle = new Label
            {
                Text = "Sunucu Günlüğü",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 11, FontStyle.Bold)
            };

            rtbLog.Dock = DockStyle.Fill;
            rtbLog.ReadOnly = true;
            rtbLog.BackColor = Color.White;
            rtbLog.BorderStyle = BorderStyle.FixedSingle;
            rtbLog.DetectUrls = false;

            pnlCenter.Controls.Add(rtbLog);
            pnlCenter.Controls.Add(lblLogTitle);
        }

        private void CreateBottomBar()
        {
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.Size = new Size(ClientSize.Width, 58);
            int width = ClientSize.Width;

            StyleButton(btnSaveLog, "Günlüğü Kaydet", GrayColor, 150);
            btnSaveLog.Location = new Point(width - 12 - 150, 10);
            btnSaveLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            StyleButton(btnAnnounce, "Duyuru Gönder", BlueColor, 140);
            btnAnnounce.Location = new Point(btnSaveLog.Left - 10 - 140, 10);
            btnAnnounce.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            txtAnnouncement.PlaceholderText = "Tüm istemcilere gönderilecek duyuruyu yaz ve Enter'a bas...";
            txtAnnouncement.MaxLength = 500;
            txtAnnouncement.Location = new Point(12, 15);
            txtAnnouncement.Width = btnAnnounce.Left - 10 - 12;
            txtAnnouncement.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            pnlBottom.Controls.Add(txtAnnouncement);
            pnlBottom.Controls.Add(btnAnnounce);
            pnlBottom.Controls.Add(btnSaveLog);
        }

        // ---------------- OLAYLAR ----------------

        private void BtnStart_Click(object? sender, EventArgs e)
        {
            int port = (int)numPort.Value;
            try
            {
                _server.Start(port);
            }
            catch (SocketException ex)
            {
                MessageBox.Show(this,
                    $"Sunucu başlatılamadı. {port} portu başka bir program tarafından kullanılıyor olabilir.\n" +
                    $"Farklı bir port deneyin.\n\nAyrıntı: {ex.Message}",
                    "Sunucu Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateUi();
        }

        private void BtnStop_Click(object? sender, EventArgs e)
        {
            _server.Stop();
            UpdateUi();
        }

        private async Task SendAnnouncementAsync()
        {
            string text = txtAnnouncement.Text.Trim();
            if (text.Length == 0 || !_server.IsRunning)
            {
                return;
            }

            txtAnnouncement.Clear();
            await _server.SendAnnouncementAsync(text);
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        private void AddLog(string text, LogType type)
        {
            Color color = type switch
            {
                LogType.Chat => Color.Black,
                LogType.Private => PurpleColor,
                LogType.Warning => OrangeColor,
                _ => BlueColor
            };
            FontStyle style = type == LogType.Chat ? FontStyle.Regular : FontStyle.Bold;
            AppendLine(rtbLog, $"[{DateTime.Now:HH:mm:ss}] {text}", color, style);
        }

        private void RefreshClientList()
        {
            List<ClientConnection> clients = _server.GetClients();

            lvClients.BeginUpdate();
            lvClients.Items.Clear();
            foreach (ClientConnection client in clients)
            {
                lvClients.Items.Add(new ListViewItem(new[]
                {
                    client.UserName,
                    client.Address,
                    client.ConnectedAt.ToString("HH:mm:ss"),
                    client.MessageCount.ToString()
                }));
            }
            lvClients.EndUpdate();

            lblClientsTitle.Text = $"Bağlı İstemciler ({clients.Count})";
        }

        private void UpdateUi()
        {
            bool running = _server.IsRunning;

            btnStart.Enabled = !running;
            btnStop.Enabled = running;
            numPort.Enabled = !running;
            txtAnnouncement.Enabled = running;
            btnAnnounce.Enabled = running;
            RefreshButtonColors(btnStart, btnStop, btnAnnounce, btnSaveLog);

            SetState(running ? $"ÇALIŞIYOR - Port {_server.Port}" : "DURDURULDU", running);
        }

        // Bu bilgisayarın IPv4 adresleri (aynı ağdaki istemciler bu adreslerle bağlanır)
        private static string GetLocalAddresses()
        {
            try
            {
                IEnumerable<string> addresses = Dns.GetHostAddresses(Dns.GetHostName())
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.ToString());
                return string.Join(", ", addresses.Prepend("127.0.0.1"));
            }
            catch (SocketException)
            {
                return "127.0.0.1";
            }
        }
    }
}