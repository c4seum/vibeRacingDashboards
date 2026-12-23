using System.IO;

namespace vibeRacingDashboards
{
    static class Log
    {
        const long MaxSize = 1_000_000;
        static string file;

        public static void Open(string folder) { file = Path.Combine(folder, "dashboard.log"); }

        public static void Write(string text)
        {
            System.Diagnostics.Debug.WriteLine(text);
            if (file == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                if (File.Exists(file) && new FileInfo(file).Length > MaxSize) File.Move(file, file + ".old", true);
                File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine);
            }
            catch (Exception) { }   // a full disk must not stop the dashboard
        }
    }
}
