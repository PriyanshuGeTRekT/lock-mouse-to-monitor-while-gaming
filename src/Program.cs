using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace CursorCage
{
    internal static class Program
    {
        const string MutexName = "Local\\CursorCage.SingleInstance.5e2b97";
        const string ShowEventName = "Local\\CursorCage.Show.5e2b97";
        const string QuitEventName = "Local\\CursorCage.Quit.5e2b97";

        [STAThread]
        static int Main(string[] args)
        {
            // Whatever happens, the cursor must never stay confined.
            AppDomain.CurrentDomain.UnhandledException += (s, e) => CageEngine.SafeRelease();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => CageEngine.SafeRelease();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => CageEngine.SafeRelease();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                return Run(args);
            }
            finally
            {
                CageEngine.SafeRelease();
            }
        }

        static int Run(string[] args)
        {
            int si = Array.FindIndex(args, a => a.Equals("--screenshot", StringComparison.OrdinalIgnoreCase));
            if (si >= 0)
            {
                string dir = si + 1 < args.Length ? args[si + 1] : "docs";
                return Screenshots.Run(Path.GetFullPath(dir));
            }
            int ti = Array.FindIndex(args, a => a.Equals("--selftest", StringComparison.OrdinalIgnoreCase));
            if (ti >= 0)
            {
                string file = ti + 1 < args.Length ? args[ti + 1] : "selftest.txt";
                return SelfTest.Run(Path.GetFullPath(file));
            }
            int ci = Array.FindIndex(args, a => a.Equals("--crashtest", StringComparison.OrdinalIgnoreCase));
            if (ci >= 0) return SelfTest.Crash(ci + 1 < args.Length ? args[ci + 1] : "throw");

            bool quit = args.Any(a => a.Equals("--quit", StringComparison.OrdinalIgnoreCase));
            bool background = args.Any(a => a.Equals("--background", StringComparison.OrdinalIgnoreCase) ||
                                            a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

            using (var mutex = new Mutex(true, MutexName, out bool first))
            {
                if (!first)
                {
                    // We were just started by the user, so we may hand the right to come to the front to the running copy.
                    try { Native.AllowSetForegroundWindow(-1); } catch { }
                    try { using (var ev = EventWaitHandle.OpenExisting(quit ? QuitEventName : ShowEventName)) ev.Set(); } catch { }
                    return 0;
                }
                if (quit) return 0;
                // A leftover box from a force-killed earlier run is cleared on start.
                CageEngine.SafeRelease();

                using (var showEv = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (var quitEv = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName))
                {
                    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                    var app = new AppController(false, background);
                    var ui = SynchronizationContext.Current;
                    var waiter = new Thread(() =>
                    {
                        var handles = new WaitHandle[] { showEv, quitEv };
                        while (true)
                        {
                            int i;
                            try { i = WaitHandle.WaitAny(handles); } catch { return; }
                            if (i == 0) ui.Post(_ => app.ShowMain(), null);
                            else { ui.Post(_ => app.ExitApp(), null); return; }
                        }
                    }) { IsBackground = true, Name = "CursorCage instance signal" };
                    waiter.Start();
                    try { Application.Run(app); }
                    finally { CageEngine.SafeRelease(); }
                }
            }
            return 0;
        }
    }

    /// <summary>--screenshot &lt;folder&gt;: renders the real UI with this PC's real monitors and apps to PNG at 2x, then exits. Never touches the cursor.</summary>
    internal static class Screenshots
    {
        public static int Run(string dir)
        {
            Directory.CreateDirectory(dir);
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            var app = new AppController(true, true);
            const float S = 2f;

            // With no saved rules, show only apps whose lock was really exercised on this PC
            // (Notepad: --selftest; Character Map: the same live lock test). In memory only, never saved.
            if (app.Settings.Rules.Count == 0)
            {
                string sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
                void Add(string exe, string name, CageMode mode, bool on = true)
                {
                    if (!File.Exists(exe)) return;
                    app.Settings.Rules.Add(new Rule { Process = Path.GetFileNameWithoutExtension(exe), ExePath = exe, AppName = name, Mode = mode, Enabled = on });
                }
                Add(Path.Combine(sys, "notepad.exe"), "Notepad", CageMode.Monitor);
                Add(Path.Combine(sys, "charmap.exe"), "Character Map", CageMode.Window);
            }
            var first = app.Settings.Rules.FirstOrDefault();
            var mon = app.Monitors.FirstOrDefault(m => m.Primary) ?? app.Monitors.FirstOrDefault();

            // 1) locked to a whole monitor (the real primary monitor's real bounds)
            if (first != null && mon != null)
            {
                var mode0 = first.Mode;
                first.Mode = CageMode.Monitor;
                var st = new CageState { Locked = true, AppName = first.Label, Process = first.Process, ExePath = first.ExePath, Mode = CageMode.Monitor, Rect = mon.Bounds };
                using (var main = new MainForm(app) { PreviewState = st }) Save(main.RenderToBitmap(S), Path.Combine(dir, "main.png"));
                using (var menu = new TrayMenuForm(app) { PreviewState = st }) Save(menu.RenderToBitmap(S, 8), Path.Combine(dir, "tray-menu.png"));
                Save(Toast.Render(AppController.LockedToast(st, app.Monitors), S), Path.Combine(dir, "toast.png"));

                // 2) the same app in "game window" mode, using the real client area of an open window on this PC
                var win = WinUtil.TopLevelAppWindows().Select(h => new CageEngine(app.Settings, () => app.Monitors).TargetRect(h, CageMode.Window))
                    .Where(r => r.Width >= 400 && r.Height >= 300 && r.Width > r.Height * 1.2 && mon.Bounds.Contains(r) && r.Width <= mon.Bounds.Width * 0.8)
                    .OrderByDescending(r => r.Width * r.Height).DefaultIfEmpty(Rectangle.Empty).First();
                if (win.IsEmpty) win = new Rectangle(mon.Bounds.X + mon.Bounds.Width / 4, mon.Bounds.Y + mon.Bounds.Height / 5, mon.Bounds.Width / 2, mon.Bounds.Height / 2);
                first.Mode = CageMode.Window;
                var ws = new CageState { Locked = true, AppName = first.Label, Process = first.Process, ExePath = first.ExePath, Mode = CageMode.Window, Rect = win };
                using (var main = new MainForm(app) { PreviewState = ws }) Save(main.RenderToBitmap(S), Path.Combine(dir, "window-mode.png"));
                first.Mode = mode0;
            }
            else using (var main = new MainForm(app)) Save(main.RenderToBitmap(S), Path.Combine(dir, "main.png"));

            using (var set = new SettingsForm(app)) Save(set.RenderToBitmap(S), Path.Combine(dir, "settings.png"));
            CageEngine.SafeRelease();
            return 0;
        }

        static void Save(Bitmap b, string path)
        {
            using (b) b.Save(path, ImageFormat.Png);
        }
    }
}
