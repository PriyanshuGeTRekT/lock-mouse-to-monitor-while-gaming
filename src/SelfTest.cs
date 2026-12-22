using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CursorCage
{
    /// <summary>
    /// --selftest &lt;file&gt;: exercises the real engine, real ClipCursor and real global hotkeys against a small Notepad
    /// window ("game window" mode, so it works on a single-monitor PC), writes PASS/FAIL lines, closes Notepad and
    /// always frees the cursor. Key presses are real SendInput keystrokes.
    /// </summary>
    internal static class SelfTest
    {
        static readonly StringBuilder log = new StringBuilder();
        static int pass, fail;
        static List<string> traceRef;

        static void Check(bool ok, string what, string detail = "")
        {
            if (ok) pass++; else fail++;
            traceRef?.Add(DateTime.Now.ToString("ss.fff") + " == " + (ok ? "pass " : "FAIL ") + what);
            log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + (detail.Length > 0 ? "  (" + detail + ")" : ""));
        }

        static void Note(string s) => log.AppendLine("      " + s);

        static void Pump(int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); }
        }

        static IntPtr lastFg;
        static void WatchFg() { var f = CageEngine.Foreground(); if (f != lastFg) { lastFg = f; traceRef?.Add(DateTime.Now.ToString("ss.fff") + " (poll) foreground is now " + f.ToInt64().ToString("X") + " " + Native.ClassOf(f)); } }

        static bool WaitFor(Func<bool> cond, int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { Application.DoEvents(); WatchFg(); if (cond()) return true; Thread.Sleep(5); }
            return cond();
        }

        static Rectangle Clip() { Native.GetClipCursor(out var r); return Native.Rect(r); }
        static Rectangle Virtual => new Rectangle(Native.GetSystemMetrics(76), Native.GetSystemMetrics(77), Native.GetSystemMetrics(78), Native.GetSystemMetrics(79));
        static bool Free => Clip() == Virtual;
        static Point CursorAt() { Native.GetCursorPos(out var p); return new Point(p.X, p.Y); }

        static void Keys(params (ushort vk, bool up)[] seq)
        {
            var inputs = seq.Select(k => new Native.INPUT
            {
                type = 1,
                u = new Native.INPUTUNION { ki = new Native.KEYBDINPUT { wVk = k.vk, dwFlags = (k.up ? 2u : 0u) | (IsExtended(k.vk) ? 1u : 0u) } },
            }).ToArray();
            Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        static bool IsExtended(ushort vk) => vk == 0x5B || vk == 0x5C || (vk >= 0x21 && vk <= 0x2E);

        static void Combo(params ushort[] vks)
        {
            var seq = new List<(ushort, bool)>();
            foreach (var v in vks) seq.Add((v, false));
            foreach (var v in vks.Reverse()) seq.Add((v, true));
            Keys(seq.ToArray());
        }

        /// <summary>Puts a window in front the way a user click would (a lone Alt tap unlocks SetForegroundWindow).</summary>
        static bool Focus(IntPtr h)
        {
            for (int i = 0; i < 5; i++)
            {
                Keys((0x12, false), (0x12, true));
                Native.SetForegroundWindow(h);
                if (WaitFor(() => CageEngine.Foreground() == h, 400)) return true;
            }
            return false;
        }

        static IntPtr FindWindowOf(string process, HashSet<IntPtr> exclude)
        {
            foreach (var h in WinUtil.TopLevelAppWindows())
            {
                if (exclude.Contains(h)) continue;
                var p = WinUtil.ProcessNameFromPath(WinUtil.WindowProcessPath(h, out _));
                if (p.Equals(process, StringComparison.OrdinalIgnoreCase)) return h;
            }
            return IntPtr.Zero;
        }

        public static int Run(string file)
        {
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            log.AppendLine("CursorCage self-test  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            var mons = Monitors.GetAll();
            log.AppendLine($"      monitors: {mons.Count}  " + string.Join(", ", mons.Select(m => m.Resolution + (m.Primary ? " (main)" : ""))));
            if (mons.Count < 2) Note("single monitor: testing \"game window\" mode on a small Notepad window");

            var settings = new Settings { ReadOnly = true, ShowToasts = false, ManualMode = CageMode.Window };
            var rule = new Rule { Process = "notepad", AppName = "Notepad", Mode = CageMode.Window };
            settings.Rules.Add(rule);

            var other = new Form { Text = "CursorCage self-test (other app)", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(60, 60, 420, 260), ShowInTaskbar = true };
            var engine = new CageEngine(settings, () => mons);
            var hotkeys = new HotkeyWindow();
            int changes = 0;
            engine.Changed += (a, b) => changes++;
            var trace = new List<string>();
            traceRef = trace;
            engine.Trace = s => { trace.Add(DateTime.Now.ToString("ss.fff") + " " + s); if (trace.Count > 400) trace.RemoveAt(0); };
            IntPtr np = IntPtr.Zero;
            var before = new HashSet<IntPtr>(WinUtil.TopLevelAppWindows());
            try
            {
                Hotkey.TryParse(settings.PanicHotkey, out var panicHk);
                Hotkey.TryParse(settings.LockNowHotkey, out var lockHk);
                Check(hotkeys.Register(panicHk, () => engine.Panic("panic")), "register panic hotkey " + panicHk);
                Check(hotkeys.Register(lockHk, () => engine.ToggleLockNow()), "register lock-now hotkey " + lockHk);

                other.Show();
                Pump(200);
                engine.Start();

                Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true });
                WaitFor(() => (np = FindWindowOf("notepad", before)) != IntPtr.Zero, 8000);
                Check(np != IntPtr.Zero, "Notepad window opened");
                traceRef.Add("notepad=" + np.ToInt64().ToString("X") + " other=" + other.Handle.ToInt64().ToString("X"));
                if (np == IntPtr.Zero) return Finish(file);
                Native.ShowWindow(np, Native.SW_RESTORE);
                Native.SetWindowPos(np, IntPtr.Zero, 700, 300, 640, 420, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                Pump(300);

                // 1. rule: Notepad in front -> locked to its client area
                Check(Focus(np), "Notepad came to the foreground");
                var want = engine.TargetRect(np, CageMode.Window);
                Check(WaitFor(() => engine.State.Locked && Clip() == want, 1000), "rule locks when Notepad is in front", $"clip {Fmt(Clip())}, window client {Fmt(want)}");
                Native.SetCursorPos(0, 0);
                var p = CursorAt();
                Check(want.Contains(p) && p == want.Location, "cursor can't leave: SetCursorPos(0,0) lands at the cage corner", $"cursor {p.X},{p.Y}");
                Native.SetCursorPos(Virtual.Right + 500, Virtual.Bottom + 500);
                p = CursorAt();
                Check(p.X == want.Right - 1 && p.Y == want.Bottom - 1, "cursor can't leave past the bottom-right either", $"cursor {p.X},{p.Y}");

                // 2. something else resets ClipCursor (like a game does) -> re-applied by the re-check timer
                var sw = Stopwatch.StartNew();
                Native.ClipCursor(IntPtr.Zero);
                bool back = WaitFor(() => Clip() == want, 1500);
                Check(back && engine.State.Reapplied >= 1, "lock is re-applied after ClipCursor(NULL)", $"{sw.ElapsedMilliseconds} ms, re-applied {engine.State.Reapplied}x");

                // 3. polite: a tighter clip set by the game is left alone
                var tight = new Rectangle(want.X + 50, want.Y + 50, 120, 80);
                var tr = Native.R(tight);
                Native.ClipCursor(ref tr);
                Pump(700);
                Check(Clip() == tight, "a tighter clip set by the game is left alone", Fmt(Clip()));
                Native.ClipCursor(IntPtr.Zero);
                WaitFor(() => Clip() == want, 1000);

                // 4. window moves -> cage follows
                Native.SetWindowPos(np, IntPtr.Zero, 400, 200, 700, 460, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                var moved = engine.TargetRect(np, CageMode.Window);
                Check(moved != want && WaitFor(() => Clip() == moved, 1000), "cage follows the window when it moves / resizes", Fmt(Clip()));
                want = moved;

                // 5. focus goes to another app (what Alt+Tab does) -> released instantly
                sw.Restart();
                Check(Focus(other.Handle), "other window came to the foreground");
                bool freed = WaitFor(() => Free && !engine.State.Locked, 1000);
                Check(freed, "released when another app gets focus", $"{sw.ElapsedMilliseconds} ms incl. focus switch");
                Native.SetCursorPos(5, 5);
                Check(CursorAt() == new Point(5, 5), "cursor moves freely again", $"cursor {CursorAt().X},{CursorAt().Y}");

                // 6. real Alt+Tab keystroke from the other window back to Notepad
                Check(Focus(np) && WaitFor(() => engine.State.Locked, 1000), "locks again when Notepad is back in front");
                sw.Restart();
                Keys((0x12, false), (0x09, false), (0x09, true), (0x12, true));
                bool altTab = WaitFor(() => Free, 1500);
                long freedMs = sw.ElapsedMilliseconds;
                WaitFor(() => CageEngine.Foreground() != np, 1500);
                Note("Alt+Tab moved focus to: " + (CageEngine.Foreground() == other.Handle ? "the other test window" : "another window"));
                Check(altTab && WaitFor(() => Free && !engine.State.Locked, 1000), "real Alt+Tab keystroke releases the cursor", $"freed {freedMs} ms after the keystroke");

                // 7. panic hotkey
                Pump(600);
                bool fo = Focus(np);
                Check(fo && WaitFor(() => engine.State.Locked && Clip() == want, 1500), "locked again before panic test",
                    $"focus {fo}, locked {engine.State.Locked}, clip {Fmt(Clip())}, want {Fmt(want)}, now {Fmt(engine.TargetRect(np, CageMode.Window))}");
                want = engine.TargetRect(np, CageMode.Window);
                sw.Restart();
                Combo(0x11, 0x12, 0x13); // Ctrl+Alt+Pause
                Check(WaitFor(() => Free && !engine.State.Locked, 1000), "panic hotkey Ctrl+Alt+Pause releases", $"{sw.ElapsedMilliseconds} ms");
                Pump(800);
                Check(Free && CageEngine.Foreground() == np, "stays released while Notepad keeps focus (no re-lock fight)");
                Focus(other.Handle); Pump(150);
                Check(Focus(np) && WaitFor(() => engine.State.Locked, 1000), "locks again after focus leaves and comes back");

                // 8. Win key
                sw.Restart();
                Keys((0x5B, false), (0x5B, true));
                bool winFree = WaitFor(() => Free && !engine.State.Locked, 1000);
                Check(winFree, "Win key releases the cursor", $"{sw.ElapsedMilliseconds} ms");
                Pump(600);
                Keys((0x1B, false), (0x1B, true)); // close Start
                Pump(600);
                if (CageEngine.Foreground() != np) Focus(np);
                Check(WaitFor(() => engine.State.Locked, 1000), "locks again after Start is closed and Notepad is in front");

                // 9. lock-now hotkey on an app without a rule
                rule.Enabled = false;
                engine.Refresh();
                Check(WaitFor(() => Free && !engine.State.Locked, 500), "turning the rule off releases");
                Combo(0x11, 0x12, 0x4C); // Ctrl+Alt+L
                Check(WaitFor(() => engine.State.Locked && engine.State.Manual && Clip() == want, 1000), "lock-now hotkey Ctrl+Alt+L locks the app in front");
                Combo(0x11, 0x12, 0x4C);
                Check(WaitFor(() => Free && !engine.State.Locked, 1000), "pressing it again unlocks");
                Combo(0x11, 0x12, 0x4C);
                WaitFor(() => engine.State.Locked, 1000);
                Focus(other.Handle);
                Check(WaitFor(() => Free && !engine.State.Locked, 1000), "hotkey lock ends when focus moves away");
                Focus(np); Pump(400);
                Check(Free && !engine.State.Locked, "and does not come back by itself (no rule)");

                // 10. whole-monitor mode
                rule.Enabled = true; rule.Mode = CageMode.Monitor;
                engine.Refresh();
                var monRect = engine.TargetRect(np, CageMode.Monitor);
                Check(WaitFor(() => engine.State.Locked && Clip() == monRect, 1000), "whole-monitor mode clips to the monitor", Fmt(Clip()));
                Note(mons.Count < 2 ? "only one monitor here, so the monitor cage equals the whole desktop" : "");

                // 11. minimize -> released
                rule.Mode = CageMode.Window; engine.Refresh();
                WaitFor(() => Clip() == want, 1000);
                Native.ShowWindow(np, 6 /*SW_MINIMIZE*/);
                Check(WaitFor(() => Free && !engine.State.Locked, 1500), "minimizing the game releases");

                // 12. exit releases
                Native.ShowWindow(np, Native.SW_RESTORE);
                Focus(np);
                WaitFor(() => engine.State.Locked, 1000);
                engine.Dispose();
                Check(Free, "disposing the engine (app exit) releases");
                Note("foreground events seen: " + changes);
            }
            catch (Exception ex)
            {
                Check(false, "exception", ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                CageEngine.SafeRelease();
                engine.Dispose();
                hotkeys.Dispose();
                if (np != IntPtr.Zero && Native.IsWindow(np)) Native.PostMessage(np, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                other.Close();
                Pump(500);
                CageEngine.SafeRelease();
            }
            return Finish(file);
        }

        static string Fmt(Rectangle r) => $"{r.X},{r.Y} {r.Width}x{r.Height}";

        static int Finish(string file)
        {
            if (fail > 0 && traceRef != null) { log.AppendLine("--- engine trace ---"); foreach (var t in traceRef) log.AppendLine(t); }
            log.AppendLine($"{pass} passed, {fail} failed");
            File.WriteAllText(file, log.ToString());
            return fail == 0 ? 0 : 1;
        }

        /// <summary>--crashtest throw|hang: locks the cursor to a small box, then crashes (or waits to be killed). Used to check crash safety.</summary>
        public static int Crash(string how)
        {
            var r = new Native.RECT { Left = 300, Top = 300, Right = 700, Bottom = 600 };
            Native.ClipCursor(ref r);
            if (how == "hang") { Thread.Sleep(60000); return 0; }
            if (how == "ui")
            {
                // an exception on the UI thread: caught, cursor freed, app keeps running (then exits here)
                var t = new Form { ShowInTaskbar = false, Opacity = 0 };
                t.Shown += (s, e) =>
                {
                    var k = new System.Windows.Forms.Timer { Interval = 300 };
                    k.Tick += (s2, e2) => { k.Stop(); Native.GetClipCursor(out var c); File.WriteAllText(Path.Combine(Path.GetTempPath(), "cursorcage-crash-ui.txt"), $"{c.Left},{c.Top},{c.Right},{c.Bottom}"); t.Close(); };
                    k.Start();
                    throw new InvalidOperationException("simulated UI crash while locked");
                };
                Application.Run(t);
                return 0;
            }
            // an unhandled exception on another thread: the process dies, the handler frees the cursor first
            new Thread(() => { throw new InvalidOperationException("simulated crash while locked"); }).Start();
            Thread.Sleep(10000);
            return 0;
        }
    }
}
