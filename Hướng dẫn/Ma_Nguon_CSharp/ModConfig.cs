using System;
using System.IO;
using System.Text;

namespace ShadowrunDragonfallVietHoa
{
    public enum LanguageMode
    {
        Vi100 = 0,
        Vi50 = 1,
        En = 2
    }

    public static class ModConfig
    {
        public const string FontPackCyberpunk = "cyberpunk";
        public const string FontPackBeVietnamPro = "bevietnampro";

        public static LanguageMode Language = LanguageMode.Vi100;
        public static LanguageMode LastVietnameseLanguage = LanguageMode.Vi100;
        public static string FontPack = FontPackCyberpunk;
        public static bool ShowMainMenuCredit = true;
        public static bool FirstLaunchDone = false;

        private static string _configPath;

        public static void Load(string modDir)
        {
            _configPath = Path.Combine(modDir, "config.ini");
            if (!File.Exists(_configPath))
            {
                Save();
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(_configPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i];
                    if (string.IsNullOrEmpty(raw)) continue;
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';' || line[0] == '[') continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();
                    string valLower = val.ToLowerInvariant();

                    if (key == "language")
                    {
                        if (valLower == "vi100")
                        {
                            Language = LanguageMode.Vi100;
                            LastVietnameseLanguage = LanguageMode.Vi100;
                        }
                        else if (valLower == "vi50")
                        {
                            Language = LanguageMode.Vi50;
                            LastVietnameseLanguage = LanguageMode.Vi50;
                        }
                        else if (valLower == "en" || valLower == "english")
                        {
                            Language = LanguageMode.En;
                        }
                    }
                    else if (key == "last_vi_language")
                    {
                        if (valLower == "vi50") LastVietnameseLanguage = LanguageMode.Vi50;
                        else LastVietnameseLanguage = LanguageMode.Vi100;
                    }
                    else if (key == "font" || key == "font_pack")
                    {
                        if (valLower == FontPackBeVietnamPro) FontPack = FontPackBeVietnamPro;
                        else FontPack = FontPackCyberpunk;
                    }
                    else if (key == "show_main_menu_credit")
                    {
                        ShowMainMenuCredit = ParseBool(valLower, true);
                    }
                    else if (key == "first_launch_done")
                    {
                        FirstLaunchDone = ParseBool(valLower, false);
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModConfig.Load error: " + ex.Message);
            }
        }

        public static void Save()
        {
            if (string.IsNullOrEmpty(_configPath)) return;

            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Shadowrun: Dragonfall - Director's Cut - Cau hinh Viet Hoa");
                sb.AppendLine("# language: vi100 | vi50 | en");
                sb.AppendLine("# font: cyberpunk | bevietnampro");
                sb.AppendLine("[VietHoa]");
                sb.AppendLine("language=" + LanguageToCode(Language));
                sb.AppendLine("last_vi_language=" + LanguageToCode(LastVietnameseLanguage));
                sb.AppendLine("font=" + FontPack);
                sb.AppendLine("show_main_menu_credit=" + (ShowMainMenuCredit ? "true" : "false"));
                sb.AppendLine("first_launch_done=" + (FirstLaunchDone ? "true" : "false"));
                File.WriteAllText(_configPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModConfig.Save error: " + ex.Message);
            }
        }

        public static string LanguageToCode(LanguageMode mode)
        {
            switch (mode)
            {
                case LanguageMode.Vi50: return "vi50";
                case LanguageMode.En: return "en";
                default: return "vi100";
            }
        }

        public static string LanguageDisplayName(LanguageMode mode)
        {
            switch (mode)
            {
                case LanguageMode.Vi50: return "TIẾNG VIỆT 50";
                case LanguageMode.En: return "ENGLISH";
                default: return "TIẾNG VIỆT 100";
            }
        }

        public static string FontDisplayName(string packId)
        {
            return string.Equals(packId, FontPackBeVietnamPro, StringComparison.OrdinalIgnoreCase)
                ? "Be Vietnam Pro"
                : "Cyberpunk";
        }

        private static bool ParseBool(string valLower, bool fallback)
        {
            if (valLower == "true" || valLower == "1" || valLower == "yes" || valLower == "on") return true;
            if (valLower == "false" || valLower == "0" || valLower == "no" || valLower == "off") return false;
            return fallback;
        }
    }
}
