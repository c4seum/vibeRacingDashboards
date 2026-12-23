using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Panels;

namespace vibeRacingDashboards
{
    /// <summary>What the program remembers about one dashboard.</summary>
    sealed class DashSettings
    {
        /// <summary>The device id of the chosen screen (<see cref="Screens"/>), null = none chosen yet.</summary>
        public string Screen { get; set; }
        /// <summary>Only to name it when it isn't there.</summary>
        public string ScreenName { get; set; }
        public bool FullScreen { get; set; }
        /// <summary>It was on screen: it comes back at the next start.</summary>
        public bool Open { get; set; }
        /// <summary>Only for <see cref="Dash.Driving"/>: a page that stays, null = automatic.</summary>
        public Page? Page { get; set; }
    }

    /// <summary>The file dashboards.json.</summary>
    sealed class DashFile
    {
        /// <summary>The look of all dashboards: Klasse or Focus, like the widgets.</summary>
        public WidgetStyle Style { get; set; } = WidgetStyle.Klasse;
        public Dictionary<Dash, DashSettings> Dashboards { get; set; } = new Dictionary<Dash, DashSettings>();

        /// <summary>The settings of one dashboard, made when it has none yet.</summary>
        public DashSettings Of(Dash d)
        {
            if (!Dashboards.TryGetValue(d, out var s) || s == null) Dashboards[d] = s = new DashSettings();
            return s;
        }

        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

        public static DashFile Load(string file, out string problem)
        {
            problem = null;
            if (!File.Exists(file)) return new DashFile();
            try
            {
                var f = JsonSerializer.Deserialize<DashFile>(File.ReadAllText(file), Options);
                if (f?.Dashboards == null) throw new JsonException("empty file");
                return f;
            }
            catch (Exception ex)
            {
                // keep the unreadable file and say so, instead of quietly starting over
                Log.Write("Settings not readable: " + ex);
                string keep = file + ".unreadable-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try { File.Copy(file, keep, true); } catch (Exception) { }
                problem = "The settings could not be read. A copy is kept as " + Path.GetFileName(keep);
                return new DashFile();
            }
        }

        /// <summary>Via a second file, so a crash halfway never leaves half a file.</summary>
        public void Save(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(this, Options));
                File.Move(file + ".tmp", file, true);
            }
            catch (Exception ex) { Log.Write("Settings not saved: " + ex); }
        }
    }
}
