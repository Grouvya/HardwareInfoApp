using System;
using System.IO;

namespace HardwareInfoApp
{
    public class AppSettings
    {
        public bool? UseGeorgian { get; set; }
        public bool PrivacyMode { get; set; }
        public string GlassStyle { get; set; } // "Aero", "Acrylic", "Solid"
        public int GlassOpacity { get; set; }  // 45 to 100
        public string AccentKey { get; set; }  // "SkyBlue", "AeroCyan", "Emerald", "Violet", "Amber", "Rose"

        public AppSettings()
        {
            UseGeorgian = null;
            PrivacyMode = true;
            GlassStyle = "Aero";
            GlassOpacity = 62;
            AccentKey = "SkyBlue";
        }

        private static string GetSettingsPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(Path.Combine(appData, "Grouvya"), "HardwareInfo"), "settings.ini");
        }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();
            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path)) return settings;

                string[] lines = File.ReadAllLines(path);
                foreach (string rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine)) continue;
                    int eq = rawLine.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = rawLine.Substring(0, eq).Trim();
                    string val = rawLine.Substring(eq + 1).Trim();

                    if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "ka", StringComparison.OrdinalIgnoreCase)) settings.UseGeorgian = true;
                        else if (string.Equals(val, "en", StringComparison.OrdinalIgnoreCase)) settings.UseGeorgian = false;
                    }
                    else if (string.Equals(key, "PrivacyMode", StringComparison.OrdinalIgnoreCase))
                    {
                        bool b;
                        if (bool.TryParse(val, out b)) settings.PrivacyMode = b;
                    }
                    else if (string.Equals(key, "GlassStyle", StringComparison.OrdinalIgnoreCase))
                    {
                        if (val == "Aero" || val == "Acrylic" || val == "Solid") settings.GlassStyle = val;
                    }
                    else if (string.Equals(key, "GlassOpacity", StringComparison.OrdinalIgnoreCase))
                    {
                        int op;
                        if (int.TryParse(val, out op)) settings.GlassOpacity = Math.Max(45, Math.Min(100, op));
                    }
                    else if (string.Equals(key, "AccentKey", StringComparison.OrdinalIgnoreCase))
                    {
                        if (val.Length > 0) settings.AccentKey = val;
                    }
                }
            }
            catch
            {
            }
            return settings;
        }

        public void Save()
        {
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string langVal = UseGeorgian.HasValue ? (UseGeorgian.Value ? "ka" : "en") : "auto";
                string content =
                    "Language=" + langVal + Environment.NewLine +
                    "PrivacyMode=" + PrivacyMode.ToString() + Environment.NewLine +
                    "GlassStyle=" + GlassStyle + Environment.NewLine +
                    "GlassOpacity=" + GlassOpacity.ToString() + Environment.NewLine +
                    "AccentKey=" + AccentKey + Environment.NewLine;

                File.WriteAllText(path, content);
            }
            catch
            {
            }
        }
    }
}
