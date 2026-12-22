using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CursorCage
{
    /// <summary>Owns settings, monitors, the cage engine, hotkeys, the tray icon and all windows.</summary>
    internal sealed class AppController : ApplicationContext
    {
        public readonly Settings Settings;
        public List<MonitorInfo> Monitors = new List<MonitorInfo>();
        public readonly CageEngine Engine;
        public event Action StateChanged;
        /// <summary>Hotkeys that failed to register: "panic" and/or "locknow".</summary>
        public readonly HashSet<string> FailedHotkeys = new HashSet<string>();

        readonly bool screenshotMode;
        readonly SynchronizationContext ui;
        NotifyIcon tray;
        Icon trayLocked, trayFree;
        MainForm main;
        SettingsForm settingsForm;
        TrayMenuForm trayMenu;
        Toast toast;
        HotkeyWindow hotkeys;
        bool hotkeysSuspended;
        readonly EventHandler displayChanged;
        readonly SessionSwitchEventHandler sessionSwitch;

        public AppController(bool screenshotMode, bool startHidden)
        {
            this.screenshotMode = screenshotMode;
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            Settings = Settings.Load();
            if (screenshotMode) Settings.ReadOnly = true;
            RefreshMonitors();
            Engine = new CageEngine(Settings, () => Monitors);
            if (screenshotMode) return;

            Engine.Changed += OnCageChanged;
            Engine.Reapplied += () => StateChanged?.Invoke();
            displayChanged = (s, e) => ui.Post(_ => { RefreshMonitors(); Engine.Refresh(); }, null);
            SystemEvents.DisplaySettingsChanged += displayChanged;
            // Locking the PC (Win+L) or switching user: never keep the cursor caged.
            sessionSwitch = (s, e) => ui.Post(_ => { if (e.Reason == SessionSwitchReason.SessionLock) Engine.Panic("session"); else Engine.Refresh(); }, null);
            SystemEvents.SessionSwitch += sessionSwitch;

            hotkeys = new HotkeyWindow();
            RegisterHotkeys();
            MakeTrayIcons();
            tray = new NotifyIcon { Icon = trayFree, Visible = true };
            tray.MouseUp += Tray_MouseUp;
            UpdateTray();
            Engine.Start();
            if (!startHidden || Settings.IsNew) ShowMain();
        }

        public void RefreshMonitors()
        {
            try { Monitors = CursorCage.Monitors.GetAll(); } catch { }
            StateChanged?.Invoke();
        }

        public int ActiveRuleCount => Settings.Rules.Count(r => r.Enabled);

        // ---- cage events -----------------------------------------------------------------------------

        void OnCageChanged(CageState old, CageState now)
        {
            UpdateTray();
            StateChanged?.Invoke();
            if (!Settings.ShowToasts) return;
            if (now.Locked && (!old.Locked || old.Hwnd != now.Hwnd || old.Mode != now.Mode))
                ShowToast(LockedToast(now, Monitors));
            else if (!now.Locked && old.Locked && (now.Reason == "panic" || now.Reason == "hotkey" || now.Reason == "win"))
                ShowToast(ReleasedToast(old, now.Reason, Settings));
            // Plain Alt+Tab releases stay silent: you can see that you left the game.
        }

        public static ToastInfo LockedToast(CageState s, IList<MonitorInfo> mons)
        {
            var mon = CursorCage.Monitors.ForRect(mons, s.Rect);
            string where = s.Mode == CageMode.Window
                ? $"Inside the window  \u00B7  {s.Rect.Width} \u00D7 {s.Rect.Height}"
                : (mon != null ? $"Monitor {mon.Number}  \u00B7  {mon.Resolution}" : $"{s.Rect.Width} \u00D7 {s.Rect.Height}");
            return new ToastInfo { Caption = s.Manual ? "CURSOR LOCKED (HOTKEY)" : "CURSOR LOCKED", Title = s.AppName, Sub = where, Glyph = Theme.GLock };
        }

        public static ToastInfo ReleasedToast(CageState old, string reason, Settings settings)
        {
            string sub = reason == "win" ? "Win key pressed  \u00B7  locks again when the game gets focus"
                : reason == "hotkey" ? "Locks again when the game gets focus"
                : $"{Pretty(settings.PanicHotkey)}  \u00B7  locks again when the game gets focus";
            return new ToastInfo { Caption = "CURSOR RELEASED", Title = old.AppName, Sub = sub, Glyph = Theme.GUnlock, Muted = true };
        }

        static string Pretty(string hk) => Hotkey.TryParse(hk, out var h) ? string.Join(" + ", h.Parts()) : hk;

        void ShowToast(ToastInfo t)
        {
            if (toast == null || toast.IsDisposed) toast = new Toast();
            toast.Show(t);
        }

        // ---- hotkeys ---------------------------------------------------------------------------------

        public void RegisterHotkeys()
        {
            if (hotkeys == null) return;
            hotkeys.UnregisterAll();
            FailedHotkeys.Clear();
            if (hotkeysSuspended) return;
            void Reg(string owner, string text, Action a)
            {
                if (!Hotkey.TryParse(text, out var hk)) return;
                if (!hotkeys.Register(hk, a)) FailedHotkeys.Add(owner);
            }
            Reg("panic", Settings.PanicHotkey, PanicHotkey);
            Reg("locknow", Settings.LockNowHotkey, LockNowHotkey);
        }

        /// <summary>While the user records a new hotkey, our own hotkeys must not fire.</summary>
        public void SuspendHotkeys(bool suspend)
        {
            hotkeysSuspended = suspend;
            RegisterHotkeys();
        }

        public void PanicHotkey()
        {
            CageEngine.SafeRelease(); // first thing, whatever state we think we're in
            Engine.Panic("panic");
            StateChanged?.Invoke();
        }

        void LockNowHotkey()
        {
            bool wasLocked = Engine.State.Locked;
            bool locked = Engine.ToggleLockNow();
            if (!wasLocked && !locked && Settings.ShowToasts)
                ShowToast(new ToastInfo { Caption = "NOTHING TO LOCK", Title = "Click into a game or app first", Sub = "Then press " + Pretty(Settings.LockNowHotkey), Glyph = Theme.GMouse, Muted = true });
            StateChanged?.Invoke();
        }

        // ---- rules -----------------------------------------------------------------------------------

        public void AddRule(string exePath, string process, string name)
        {
            if (string.IsNullOrWhiteSpace(process)) return;
            var existing = Settings.Rules.FirstOrDefault(r => r.Process.Equals(process, StringComparison.OrdinalIgnoreCase));
            if (existing != null) { existing.Enabled = true; Commit(); return; }
            Settings.Rules.Add(new Rule { Process = process, ExePath = exePath ?? "", AppName = name ?? process });
            Commit();
        }

        public void DeleteRule(Rule r) { Settings.Rules.Remove(r); Commit(); }
        public void SetEnabled(Rule r, bool on) { r.Enabled = on; Commit(); }
        public void SetMode(Rule r, CageMode m) { r.Mode = m; Commit(); }
        public void SetPaused(bool paused) { Settings.Paused = paused; Commit(); }

        public void Commit()
        {
            Settings.Save();
            Engine.Refresh();
            UpdateTray();
            StateChanged?.Invoke();
        }

        public void ReleaseNow() { Engine.Panic("panic"); StateChanged?.Invoke(); }

        // ---- tray & windows --------------------------------------------------------------------------

        void MakeTrayIcons()
        {
            int sz = SystemInformation.SmallIconSize.Width;
            trayLocked = Theme.LoadIcon(sz);
            using (var src = Theme.LoadIcon(sz).ToBitmap())
            using (var grey = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(grey))
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix(new[]
                    {
                        new float[] { .25f, .25f, .25f, 0, 0 }, new float[] { .45f, .45f, .45f, 0, 0 }, new float[] { .1f, .1f, .1f, 0, 0 },
                        new float[] { 0, 0, 0, .9f, 0 }, new float[] { .08f, .08f, .1f, 0, 1 },
                    }));
                    g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                trayFree = Icon.FromHandle(grey.GetHicon());
            }
        }

        void UpdateTray()
        {
            if (tray == null) return;
            var s = Engine.State;
            tray.Icon = s.Locked ? trayLocked : trayFree;
            string t;
            if (s.Locked) t = "CursorCage \u2013 locked to " + s.AppName;
            else if (Settings.Paused) t = "CursorCage \u2013 auto-lock paused";
            else t = $"CursorCage \u2013 free ({ActiveRuleCount} game{(ActiveRuleCount == 1 ? "" : "s")} watched)";
            tray.Text = t.Length > 63 ? t.Substring(0, 62) + "\u2026" : t;
        }

        void Tray_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) ShowMain();
            else if (e.Button == MouseButtons.Right)
            {
                if (trayMenu == null || trayMenu.IsDisposed) trayMenu = new TrayMenuForm(this);
                trayMenu.ShowAt(Cursor.Position);
            }
        }

        public void ShowMain()
        {
            if (main == null || main.IsDisposed) main = new MainForm(this);
            main.ShowAndActivate();
        }

        public void ShowSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed) settingsForm = new SettingsForm(this);
            settingsForm.ShowAndActivate();
        }


        public void ExitApp()
        {
            try
            {
                if (displayChanged != null) SystemEvents.DisplaySettingsChanged -= displayChanged;
                if (sessionSwitch != null) SystemEvents.SessionSwitch -= sessionSwitch;
                hotkeys?.Dispose(); hotkeys = null;
                Engine.Dispose();
                if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
                toast?.Dispose();
                settingsForm?.Close();
            }
            finally
            {
                CageEngine.SafeRelease();
                ExitThread();
            }
        }
    }
}
