using System.Text;

namespace ChatApp
{
    // Mesaj geçmişini .txt dosyasına kaydeden yardımcı sınıf
    public static class HistoryFile
    {
        // Hata olursa istisna fırlatır; Form yakalayıp kullanıcıya gösterir
        public static void Save(string path, string title, IEnumerable<string> lines)
        {
            using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);
            writer.WriteLine(title);
            writer.WriteLine($"Kayıt zamanı: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            writer.WriteLine(new string('-', 60));

            foreach (string line in lines)
            {
                writer.WriteLine(line);
            }
        }
    }
}