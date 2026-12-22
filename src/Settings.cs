using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CursorCage
{
    /// <summary>Where the cursor is kept while the app is in front.</summary>
    internal enum CageMode { Monitor, Window }

    /// <summary>"While &lt;game.exe&gt; is the foreground app, keep the cursor on its monitor (or inside its window)."</summary>
    internal sealed class Rule
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 12);
        public bool Enabled = true;
        /// <summary>Process name without ".exe", matched case-insensitively (e.g. "notepad").</summary>
        public string Process = "";
        public string ExePath = "";
        public string AppName = "";
        public CageMode Mode = CageMode.Monitor;

        public string ExeFile => (Process ?? "") + ".exe";
        public string Label => string.IsNullOrWhiteSpace(AppName) ? Process : AppName;
        public Rule Clone() => (Rule)MemberwiseClone();

        public static string ModeName(CageMode m) => m == CageMode.Window ? "Game window" : "Whole monitor";
    }

    internal sealed class Settings
    {
        public List<Rule> Rules = new List<Rule>();
        /// <summary>Automatic (per-app) locking is paused. The manual hotkey still works.</summary>
        public bool Paused;
        public string PanicHotkey = "Ctrl+Alt+Pause";
        public string LockNowHotkey = "Ctrl+Alt+L";
        public CageMode ManualMode = CageMode.Monitor;
        public bool ReleaseOnWinKey = true;
        public bool ShowToasts = true;
        /// <summary>How often the lock is re-checked (only while a lock is active), in ms.</summary>
        public int RecheckMs = 250;

        public bool ReadOnly;
        [ScriptIgnore] public bool IsNew = true;

        /// <summary>Portable mode: a settings.json next to CursorCage.exe wins over %APPDATA%.</summary>
        public static string Dir
        {
            get
            {
                try
                {
                    var exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                    if (File.Exists(Path.Combine(exeDir, "settings.json"))) return exeDir;
                }
                catch { }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CursorCage");
            }
        }
        public static string FilePath => Path.Combine(Dir, "settings.json");

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                s.IsNew = false;
                var d = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(FilePath, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null) return s;
                string S(Dictionary<string, object> m, string k, string def = "") => m.TryGetValue(k, out var v) && v != null ? Convert.ToString(v) : def;
                bool B(Dictionary<string, object> m, string k, bool def) => m.TryGetValue(k, out var v) && v is bool b ? b : def;
                int I(Dictionary<string, object> m, string k, int def) => m.TryGetValue(k, out var v) && v != null && int.TryParse(Convert.ToString(v), out int i) ? i : def;

                s.Paused = B(d, "paused", false);
                s.PanicHotkey = S(d, "panicHotkey", s.PanicHotkey);
                s.LockNowHotkey = S(d, "lockNowHotkey", s.LockNowHotkey);
                s.ManualMode = Enum.TryParse(S(d, "manualMode"), true, out CageMode mm) ? mm : CageMode.Monitor;
                s.ReleaseOnWinKey = B(d, "releaseOnWinKey", true);
                s.ShowToasts = B(d, "showToasts", true);
                s.RecheckMs = Math.Max(50, Math.Min(2000, I(d, "recheckMs", 250)));
                if (d.TryGetValue("rules", out var rv) && rv is object[] arr)
                    foreach (var o in arr.OfType<Dictionary<string, object>>())
                    {
                        var rule = new Rule
                        {
                            Id = S(o, "id").Length > 0 ? S(o, "id") : Guid.NewGuid().ToString("N").Substring(0, 12),
                            Enabled = B(o, "enabled", true),
                            Process = S(o, "process"),
                            ExePath = S(o, "exePath"),
                            AppName = S(o, "appName"),
                            Mode = Enum.TryParse(S(o, "mode"), true, out CageMode m) ? m : CageMode.Monitor,
                        };
                        if (rule.Process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) rule.Process = rule.Process.Substring(0, rule.Process.Length - 4);
                        if (rule.Process.Length > 0) s.Rules.Add(rule);
                    }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            if (ReadOnly) return;
            try
            {
                var d = new Dictionary<string, object>
                {
                    ["version"] = 1,
                    ["paused"] = Paused,
                    ["panicHotkey"] = PanicHotkey ?? "",
                    ["lockNowHotkey"] = LockNowHotkey ?? "",
                    ["manualMode"] = ManualMode.ToString(),
                    ["releaseOnWinKey"] = ReleaseOnWinKey,
                    ["showToasts"] = ShowToasts,
                    ["recheckMs"] = RecheckMs,
                    ["rules"] = Rules.Select(r => new Dictionary<string, object>
                    {
                        ["id"] = r.Id, ["enabled"] = r.Enabled, ["process"] = r.Process, ["exePath"] = r.ExePath,
                        ["appName"] = r.AppName, ["mode"] = r.Mode.ToString(),
                    }).ToList(),
                };
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, PrettyJson(new JavaScriptSerializer().Serialize(d)), new UTF8Encoding(false));
                IsNew = false;
            }
            catch { }
        }

        /// <summary>Indents the serializer's one-line output so the file is pleasant to hand-edit.</summary>
        static string PrettyJson(string json)
        {
            var sb = new StringBuilder();
            int ind = 0; bool str = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"' && (i == 0 || json[i - 1] != '\\')) str = !str;
                if (str) { sb.Append(c); continue; }
                switch (c)
                {
                    case '{': case '[':
                        sb.Append(c).Append('\n').Append(' ', ++ind * 2); break;
                    case '}': case ']':
                        sb.Append('\n').Append(' ', --ind * 2).Append(c); break;
                    case ',':
                        sb.Append(c).Append('\n').Append(' ', ind * 2); break;
                    case ':':
                        sb.Append(": "); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }

    internal static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "CursorCage";

        public static bool IsEnabled
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue(ValueName) != null; }
                catch { return false; }
            }
        }

        public static void Set(bool enable)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (enable) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --background");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }
    }
}
