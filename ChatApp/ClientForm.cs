using System.Net.Sockets;

namespace ChatApp
{
    // İstemci penceresi: sunucuya bağlanır, mesaj gönderir/alır, çevrimiçi kullanıcıları gösterir
    public class ClientForm : ChatFormBase
    {
        private const string Everyone = "Herkes";

        private readonly ChatClient _client = new ChatClient();
        private string _serverAddress = "";

        // Bağlantı satırı
        private readonly FlowLayoutPanel pnlConnection = new FlowLayoutPanel();
        private readonly TextBox txtHost = new TextBox();
        private readonly NumericUpDown numPort = new NumericUpDown();
        private readonly TextBox txtUserName = new TextBox();
        private readonly Button btnConnect = new Button();
        private readonly Button btnDisconnect = new Button();

        // Sağ: çevrimiçi kullanıcılar
        private readonly Panel pnlRight = new Panel();
        private readonly Label lblUsersTitle = new Label();
        private readonly ListBox lstUsers = new ListBox();

        // Orta: mesajlar
        private readonly Panel pnlCenter = new Panel();
        private readonly RichTextBox rtbMessages = new RichTextBox();

        // Alt: mesaj yazma
        private readonly Panel pnlBottom = new Panel();
        private readonly ComboBox cmbRecipient = new ComboBox();
        private readonly TextBox txtMessage = new TextBox();
        private readonly Button btnSend = new Button();
        private readonly Button btnSaveHistory = new Button();

        public ClientForm()
        {
            Text = "Sohbet İstemcisi - YMH219 ChatApp";
            ClientSize = new Size(960, 600);
            MinimumSize = new Size(900, 520);

            CreateHeader("Sohbet İstemcisi");
            CreateConnectionBar();
            CreateUserList();
            CreateMessageArea();
            CreateBottomBar();

            Controls.Add(pnlCenter);
            Controls.Add(pnlRight);
            Controls.Add(pnlBottom);
            Controls.Add(pnlConnection);
            Controls.Add(pnlHeader);

            // İstemci olayları -> arayüz
            _client.MessageReceived += message => RunOnUi(() => ShowMessage(message));
            _client.UserListReceived += users => RunOnUi(() => UpdateUserList(users));
            _client.Disconnected += reason => RunOnUi(() => OnConnectionLost(reason));

            btnConnect.Click += BtnConnect_Click;
            btnDisconnect.Click += BtnDisconnect_Click;
            btnSend.Click += async (s, e) => await SendCurrentMessageAsync();
            txtMessage.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SendCurrentMessageAsync();
                }
            };
            lstUsers.DoubleClick += LstUsers_DoubleClick;
            btnSaveHistory.Click += (s, e) =>
                SaveHistory($"SOHBET GEÇMİŞİ - {_client.UserName}", "sohbet_gecmisi", rtbMessages.Lines);
            FormClosing += (s, e) => _client.Disconnect();

            UpdateUserList(new List<string>());
            UpdateUi();
        }

        // ---------------- ARAYÜZ ----------------

        private void CreateConnectionBar()
        {
            pnlConnection.Dock = DockStyle.Top;
            pnlConnection.Height = 58;
            pnlConnection.Padding = new Padding(12, 11, 12, 0);
            pnlConnection.WrapContents = false;

            txtHost.Text = "127.0.0.1";
            txtHost.Width = 130;
            txtHost.Margin = new Padding(0, 6, 14, 0);

            numPort.Minimum = 1024;
            numPort.Maximum = 65535;
            numPort.Value = 5000;
            numPort.Width = 80;
            numPort.Margin = new Padding(0, 6, 14, 0);

            txtUserName.Width = 140;
            txtUserName.MaxLength = 20;
            txtUserName.Margin = new Padding(0, 6, 14, 0);

            StyleButton(btnConnect, "Bağlan", GreenColor, 110);
            btnConnect.Margin = new Padding(0, 0, 8, 0);
            StyleButton(btnDisconnect, "Bağlantıyı Kes", RedColor, 140);
            btnDisconnect.Margin = new Padding(0);

            pnlConnection.Controls.Add(CreateFieldLabel("Sunucu IP:"));
            pnlConnection.Controls.Add(txtHost);
            pnlConnection.Controls.Add(CreateFieldLabel("Port:"));
            pnlConnection.Controls.Add(numPort);
            pnlConnection.Controls.Add(CreateFieldLabel("Kullanıcı adı:"));
            pnlConnection.Controls.Add(txtUserName);
            pnlConnection.Controls.Add(btnConnect);
            pnlConnection.Controls.Add(btnDisconnect);
        }

        private void CreateUserList()
        {
            pnlRight.Dock = DockStyle.Right;
            pnlRight.Width = 220;
            pnlRight.Padding = new Padding(6, 4, 12, 8);

            lblUsersTitle.Dock = DockStyle.Top;
            lblUsersTitle.Height = 28;
            lblUsersTitle.Font = new Font("Segoe UI", 11, FontStyle.Bold);

            Label lblHint = new Label
            {
                Text = "Özel mesaj için kullanıcıya çift tıkla",
                Dock = DockStyle.Bottom,
                Height = 36,
                ForeColor = GrayColor,
                Font = new Font("Segoe UI", 8.5f)
            };

            lstUsers.Dock = DockStyle.Fill;
            lstUsers.IntegralHeight = false;
            lstUsers.BorderStyle = BorderStyle.FixedSingle;

            pnlRight.Controls.Add(lstUsers);
            pnlRight.Controls.Add(lblHint);
            pnlRight.Controls.Add(lblUsersTitle);
        }

        private void CreateMessageArea()
        {
            pnlCenter.Dock = DockStyle.Fill;
            pnlCenter.Padding = new Padding(12, 4, 6, 8);

            Label lblMessagesTitle = new Label
            {
                Text = "Mesajlar",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 11, FontStyle.Bold)
            };

            rtbMessages.Dock = DockStyle.Fill;
            rtbMessages.ReadOnly = true;
            rtbMessages.BackColor = Color.White;
            rtbMessages.BorderStyle = BorderStyle.FixedSingle;
            rtbMessages.DetectUrls = false;

            pnlCenter.Controls.Add(rtbMessages);
            pnlCenter.Controls.Add(lblMessagesTitle);
        }

        private void CreateBottomBar()
        {
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.Size = new Size(ClientSize.Width, 58);
            int width = ClientSize.Width;

            cmbRecipient.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRecipient.Location = new Point(12, 15);
            cmbRecipient.Width = 150;

            StyleButton(btnSaveHistory, "Geçmişi Kaydet", GrayColor, 150);
            btnSaveHistory.Location = new Point(width - 12 - 150, 10);
            btnSaveHistory.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            StyleButton(btnSend, "Gönder", BlueColor, 110);
            btnSend.Location = new Point(btnSaveHistory.Left - 10 - 110, 10);
            btnSend.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            txtMessage.PlaceholderText = "Mesajını yaz ve Enter'a bas...";
            txtMessage.MaxLength = 500;
            txtMessage.Location = new Point(cmbRecipient.Right + 10, 15);
            txtMessage.Width = btnSend.Left - 10 - txtMessage.Left;
            txtMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            pnlBottom.Controls.Add(cmbRecipient);
            pnlBottom.Controls.Add(txtMessage);
            pnlBottom.Controls.Add(btnSend);
            pnlBottom.Controls.Add(btnSaveHistory);
        }

        // ---------------- OLAYLAR ----------------

        private async void BtnConnect_Click(object? sender, EventArgs e)
        {
            string host = txtHost.Text.Trim();
            string userName = txtUserName.Text.Trim();
            int port = (int)numPort.Value;

            if (host.Length == 0)
            {
                ShowError("Sunucu IP adresini yazmalısın (aynı bilgisayar için 127.0.0.1).");
                return;
            }
            if (userName.Length < 2 || userName.Equals(Everyone, StringComparison.OrdinalIgnoreCase))
            {
                ShowError("Kullanıcı adı en az 2 karakter olmalı ve \"Herkes\" olamaz.");
                return;
            }

            btnConnect.Enabled = false;
            RefreshButtonColors(btnConnect);
            SetState("BAĞLANIYOR...", false);
            AppendLine(rtbMessages, $"[{DateTime.Now:HH:mm:ss}] • {host}:{port} sunucusuna \"{userName}\" olarak bağlanılıyor...",
                GrayColor, FontStyle.Italic);

            try
            {
                await _client.ConnectAsync(host, port, userName);
                _serverAddress = $"{host}:{port}";
                Text = $"Sohbet İstemcisi - {userName}";
                txtMessage.Focus();
            }
            catch (SocketException ex)
            {
                ShowError("Sunucuya bağlanılamadı.\n\nSunucunun çalıştığından, IP adresinin ve port numarasının " +
                          $"doğru olduğundan emin ol.\n\nAyrıntı: {ex.Message}");
            }
            catch (OperationCanceledException)
            {
                ShowError("Bağlantı zaman aşımına uğradı (5 saniye). Sunucu adresini kontrol et.");
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message); // Örneğin: kullanıcı adı zaten kullanılıyor
            }
            catch (IOException ex)
            {
                ShowError("Bağlantı sırasında bir hata oluştu.\n\nAyrıntı: " + ex.Message);
            }
            finally
            {
                UpdateUi();
            }
        }

        private void BtnDisconnect_Click(object? sender, EventArgs e)
        {
            _client.Disconnect();
            AppendLine(rtbMessages, $"[{DateTime.Now:HH:mm:ss}] • Bağlantıyı kestin.", GrayColor, FontStyle.Italic);
            ResetAfterDisconnect();
        }

        // Sunucu kapandığında veya ağ koptuğunda çağrılır (uygulama kapanmaz, kullanıcıya bildirilir)
        private void OnConnectionLost(string reason)
        {
            AppendLine(rtbMessages, $"[{DateTime.Now:HH:mm:ss}] • {reason}", RedColor, FontStyle.Bold);
            ResetAfterDisconnect();
            MessageBox.Show(this, reason + "\n\nTekrar bağlanmak için Bağlan düğmesini kullanabilirsin.",
                "Bağlantı Kesildi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void LstUsers_DoubleClick(object? sender, EventArgs e)
        {
            if (lstUsers.SelectedItem is string name && name != _client.UserName && cmbRecipient.Items.Contains(name))
            {
                cmbRecipient.SelectedItem = name;
                txtMessage.Focus();
            }
        }

        private async Task SendCurrentMessageAsync()
        {
            string text = txtMessage.Text.Trim();
            if (text.Length == 0 || !_client.IsConnected)
            {
                return;
            }

            string? recipient = cmbRecipient.SelectedItem as string;
            if (recipient == Everyone)
            {
                recipient = null;
            }

            try
            {
                await _client.SendAsync(text, recipient);
                txtMessage.Clear();
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                _client.Disconnect();
                OnConnectionLost("Mesaj gönderilemedi, bağlantı koptu.");
            }
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        private void ShowMessage(ChatMessage message)
        {
            string time = message.Time.ToString("HH:mm:ss");

            switch (message.Type)
            {
                case MessageType.Chat:
                    bool mine = message.From == _client.UserName;
                    AppendLine(rtbMessages, $"[{time}] {(mine ? "Ben" : message.From)}: {message.Text}",
                        mine ? BlueColor : Color.Black, mine ? FontStyle.Bold : FontStyle.Regular);
                    break;

                case MessageType.Private:
                    string direction = message.From == _client.UserName
                        ? $"Ben -> {message.To}"
                        : $"{message.From} -> Ben";
                    AppendLine(rtbMessages, $"[{time}] (Özel) {direction}: {message.Text}", PurpleColor, FontStyle.Bold);
                    break;

                case MessageType.System:
                    AppendLine(rtbMessages, $"[{time}] • {message.Text}", GrayColor, FontStyle.Italic);
                    break;
            }
        }

        // Çevrimiçi listesini ve alıcı seçim kutusunu günceller
        private void UpdateUserList(List<string> users)
        {
            lstUsers.BeginUpdate();
            lstUsers.Items.Clear();
            foreach (string user in users)
            {
                lstUsers.Items.Add(user);
            }
            lstUsers.EndUpdate();
            lblUsersTitle.Text = $"Çevrimiçi ({users.Count})";

            string? previous = cmbRecipient.SelectedItem as string;
            cmbRecipient.BeginUpdate();
            cmbRecipient.Items.Clear();
            cmbRecipient.Items.Add(Everyone);
            foreach (string user in users.Where(u => u != _client.UserName))
            {
                cmbRecipient.Items.Add(user);
            }
            cmbRecipient.EndUpdate();
            cmbRecipient.SelectedItem = previous != null && cmbRecipient.Items.Contains(previous) ? previous : Everyone;
        }

        private void ResetAfterDisconnect()
        {
            Text = "Sohbet İstemcisi - YMH219 ChatApp";
            UpdateUserList(new List<string>());
            UpdateUi();
        }

        private void UpdateUi()
        {
            bool connected = _client.IsConnected;

            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            txtHost.Enabled = !connected;
            numPort.Enabled = !connected;
            txtUserName.Enabled = !connected;
            cmbRecipient.Enabled = connected;
            txtMessage.Enabled = connected;
            btnSend.Enabled = connected;
            RefreshButtonColors(btnConnect, btnDisconnect, btnSend, btnSaveHistory);

            SetState(connected ? $"BAĞLI: {_client.UserName} @ {_serverAddress}" : "BAĞLI DEĞİL", connected);
        }
    }
}