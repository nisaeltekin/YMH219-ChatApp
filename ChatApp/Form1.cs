namespace ChatApp
{
    // Başlangıç penceresi: sunucu veya istemci penceresi açılır
    public partial class Form1 : ChatFormBase
    {
        private ServerForm? _serverForm;
        private int _openedClients;

        public Form1()
        {
            InitializeComponent();
            Text = "YMH219 ChatApp";
            ClientSize = new Size(480, 340);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            CreateHeader("YMH219 Chat Uygulaması", showState: false);

            Button btnServer = new Button();
            StyleButton(btnServer, "Sunucu Penceresini Aç", GreenColor, 400);
            btnServer.Height = 50;
            btnServer.Location = new Point(40, 90);
            btnServer.Font = new Font("Segoe UI Semibold", 12);

            Button btnClient = new Button();
            StyleButton(btnClient, "Yeni İstemci Penceresi Aç", BlueColor, 400);
            btnClient.Height = 50;
            btnClient.Location = new Point(40, 155);
            btnClient.Font = new Font("Segoe UI Semibold", 12);

            Label lblInfo = new Label
            {
                Text = "Aynı bilgisayarda denemek için önce sunucuyu başlat, sonra bir veya birden fazla " +
                       "istemci penceresi aç. Başka bir bilgisayardan bağlanmak için programı o bilgisayarda " +
                       "çalıştırıp yalnızca istemci aç ve sunucunun IP adresini yaz.",
                ForeColor = GrayColor,
                Location = new Point(40, 222),
                Size = new Size(400, 100)
            };

            btnServer.Click += BtnServer_Click;
            btnClient.Click += BtnClient_Click;

            Controls.Add(btnServer);
            Controls.Add(btnClient);
            Controls.Add(lblInfo);
            Controls.Add(pnlHeader);
        }

        // Tek bir sunucu penceresi açılır; zaten açıksa öne getirilir
        private void BtnServer_Click(object? sender, EventArgs e)
        {
            if (_serverForm == null || _serverForm.IsDisposed)
            {
                _serverForm = new ServerForm();
                _serverForm.Show();
            }
            else
            {
                _serverForm.Activate();
            }
        }

        // Her tıklamada yeni bir istemci penceresi açılır (pencereler biraz kaydırılarak)
        private void BtnClient_Click(object? sender, EventArgs e)
        {
            ClientForm clientForm = new ClientForm();
            clientForm.StartPosition = FormStartPosition.Manual;
            int offset = 30 * (_openedClients % 6);
            clientForm.Location = new Point(80 + offset, 60 + offset);
            clientForm.Show();
            _openedClients++;
        }
    }
}