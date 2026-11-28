namespace ChatApp
{
    // Sunucu, istemci ve başlangıç pencerelerinin ortak özelliklerini içeren temel form (kalıtım)
    public class ChatFormBase : Form
    {
        protected static readonly Color HeaderColor = Color.FromArgb(34, 47, 62);
        protected static readonly Color BackgroundColor = Color.FromArgb(245, 246, 250);
        protected static readonly Color GreenColor = Color.FromArgb(39, 174, 96);
        protected static readonly Color RedColor = Color.FromArgb(231, 76, 60);
        protected static readonly Color BlueColor = Color.FromArgb(41, 128, 185);
        protected static readonly Color GrayColor = Color.FromArgb(127, 140, 141);
        protected static readonly Color PurpleColor = Color.FromArgb(142, 68, 173);
        protected static readonly Color OrangeColor = Color.FromArgb(211, 84, 0);
        private static readonly Color DisabledColor = Color.FromArgb(205, 210, 214);

        protected readonly Panel pnlHeader = new Panel();
        private readonly Label lblTitle = new Label();
        private readonly FlowLayoutPanel pnlState = new FlowLayoutPanel();
        private readonly Label lblDot = new Label();
        private readonly Label lblState = new Label();

        public ChatFormBase()
        {
            Font = new Font("Segoe UI", 10);
            BackColor = BackgroundColor;
            StartPosition = FormStartPosition.CenterScreen;
        }

        // Üstteki koyu başlık şeridi (başlık + isteğe bağlı durum göstergesi)
        protected void CreateHeader(string title, bool showState = true)
        {
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 60;
            pnlHeader.BackColor = HeaderColor;

            lblTitle.Text = title;
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Segoe UI Semibold", 17);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 12);

            pnlState.Dock = DockStyle.Right;
            pnlState.Width = 430;
            pnlState.FlowDirection = FlowDirection.RightToLeft;
            pnlState.Padding = new Padding(0, 14, 16, 0);
            pnlState.WrapContents = false;

            lblState.AutoSize = true;
            lblState.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblState.Margin = new Padding(0, 3, 0, 0);

            lblDot.Text = "●";
            lblDot.AutoSize = true;
            lblDot.Font = new Font("Segoe UI", 16);

            pnlState.Controls.Add(lblState);
            pnlState.Controls.Add(lblDot);
            pnlHeader.Controls.Add(lblTitle);
            if (showState)
            {
                pnlHeader.Controls.Add(pnlState);
            }
        }

        // Sağ üstteki durum yazısı: aktifse yeşil, değilse gri
        protected void SetState(string text, bool active)
        {
            lblState.Text = text;
            lblState.ForeColor = active ? Color.FromArgb(46, 204, 113) : Color.Gainsboro;
            lblDot.ForeColor = active ? Color.FromArgb(46, 204, 113) : GrayColor;
        }

        protected static void StyleButton(Button button, string text, Color color, int width = 130)
        {
            button.Text = text;
            button.Size = new Size(width, 36);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = color;
            button.Tag = color; // Asıl renk (pasif olunca griye dönüp geri gelebilsin)
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI Semibold", 10);
            button.Cursor = Cursors.Hand;
        }

        // Pasif düğmeler gri, aktif düğmeler kendi renginde görünsün
        protected static void RefreshButtonColors(params Button[] buttons)
        {
            foreach (Button button in buttons)
            {
                button.BackColor = button.Enabled ? (Color)button.Tag! : DisabledColor;
            }
        }

        // Satır başı hizalı küçük etiket (ayar satırlarında kullanılır)
        protected static Label CreateFieldLabel(string text)
        {
            return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 9, 4, 0) };
        }

        // RichTextBox'a renkli bir satır ekler ve en alta kaydırır
        protected static void AppendLine(RichTextBox box, string text, Color color, FontStyle style = FontStyle.Regular)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionColor = color;
            box.SelectionFont = new Font(box.Font, style);
            box.AppendText(text + Environment.NewLine);
            box.SelectionStart = box.TextLength;
            box.ScrollToCaret();
        }

        // Ağ olayları arka plan iş parçacığından gelebilir; arayüzü her zaman ana iş parçacığında güncelle
        protected void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }

        // Mesaj geçmişini kullanıcının seçtiği .txt dosyasına kaydeder
        protected void SaveHistory(string title, string fileNamePrefix, IEnumerable<string> lines)
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Geçmişi Kaydet",
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"{fileNamePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                HistoryFile.Save(dialog.FileName, title, lines.Where(l => l.Length > 0));
                MessageBox.Show("Geçmiş başarıyla kaydedildi.", "Kaydedildi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected void ShowError(string message)
        {
            MessageBox.Show(this, message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}