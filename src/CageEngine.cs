using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CursorCage
{
    /// <summary>What the cage is doing right now.</summary>
    internal sealed class CageState
    {
        public bool Locked;
        public IntPtr Hwnd;
        public string Process = "", AppName = "", ExePath = "";
        public CageMode Mode;
        /// <summary>The rectangle the cursor is confined to, in physical screen pixels.</summary>
        public Rectangle Rect;
        public bool Manual;
        public int Reapplied;
        public DateTime Since;
        /// <summary>Why the last change happened ("rule", "hotkey", "focus", "panic", "win", ...).</summary>
        public string Reason = "";

        public CageState Clone() => (CageState)MemberwiseClone();
    }

    /// <summary>
    /// The core: watches the foreground window (SetWinEventHook, with a GetForegroundWindow check every 500 ms as a backup) and keeps the cursor
    /// inside the game's monitor or window with ClipCursor. Only standard user32 calls: no injection,
    /// no game memory access, no game files touched.
    /// </summary>
    internal sealed class CageEngine : IDisposable
    {
        readonly Settings settings;
        readonly Func<IList<MonitorInfo>> monitors;
        readonly uint ownPid = (uint)Process.GetCurrentProcess().Id;
        readonly Timer recheck = new Timer();
        /// <summary>One-shot: re-decides shortly after a focus event (the event can arrive before GetForegroundWindow reflects it).</summary>
        readonly Timer followUp = new Timer { Interval = 120 };
        /// <summary>Backup while unlocked: one GetForegroundWindow call every 500 ms, in case a focus event was missed.</summary>
        readonly Timer idle = new Timer { Interval = 500 };
        IntPtr lastFg;
        readonly Native.WinEventProc winEventProc;
        readonly Native.LowLevelProc keyboardProc;
        IntPtr fgHook, minHook, kbHook;
        bool disposed;

        /// <summary>A window the user released on purpose (panic / Win key / hotkey). It stays free until focus leaves it.</summary>
        IntPtr suspendedHwnd;
        /// <summary>A window locked with the "lock now" hotkey (no rule needed). Ends when focus leaves it.</summary>
        IntPtr manualHwnd;

        public CageState State { get; private set; } = new CageState();
        /// <summary>Raised after every lock / release (old, new). Not raised for silent re-applies.</summary>
        public event Action<CageState, CageState> Changed;
        /// <summary>Raised when the lock had to be re-applied because something reset ClipCursor.</summary>
        public event Action Reapplied;
        /// <summary>Diagnostics for --selftest.</summary>
        public Action<string> Trace;

        public CageEngine(Settings settings, Func<IList<MonitorInfo>> monitors)
        {
            this.settings = settings;
            this.monitors = monitors;
            winEventProc = OnWinEvent;
            keyboardProc = OnKeyboard;
            recheck.Tick += (s, e) => Recheck();
            followUp.Tick += (s, e) => { followUp.Stop(); if (!disposed) Evaluate("focus"); };
            idle.Tick += (s, e) => { if (!disposed && !State.Locked && Foreground() != lastFg) Evaluate("focus"); };
        }

        public void Start()
        {
            if (fgHook != IntPtr.Zero) return;
            fgHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, winEventProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
            minHook = Native.SetWinEventHook(EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZEEND, IntPtr.Zero, winEventProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
            idle.Start();
            Evaluate("start");
        }

        const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016, EVENT_SYSTEM_MINIMIZEEND = 0x0017;

        void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            Trace?.Invoke($"  event {evt:X} hwnd={hwnd.ToInt64():X} obj={idObject} child={idChild}");
            if (disposed || idObject != Native.OBJID_WINDOW) return;
            try
            {
                Evaluate(evt == EVENT_SYSTEM_MINIMIZESTART ? "minimized" : "focus");
                followUp.Stop();
                followUp.Start();
            }
            catch { SafeRelease(); }
        }

        // ---- decisions ---------------------------------------------------------------------------------

        static IntPtr RootOf(IntPtr h) => h == IntPtr.Zero ? IntPtr.Zero : (Native.GetAncestor(h, Native.GA_ROOT) is var r && r != IntPtr.Zero ? r : h);

        public static IntPtr Foreground() => RootOf(Native.GetForegroundWindow());

        /// <summary>Decides whether the current foreground window should be caged, and applies or releases.</summary>
        public void Evaluate(string reason)
        {
            if (disposed) return;
            var fg = Foreground();
            lastFg = fg;
            Trace?.Invoke($"evaluate({reason}) fg={fg.ToInt64():X} iconic={Native.IsIconic(fg)} locked={State.Locked}");
            if (suspendedHwnd != IntPtr.Zero && fg != suspendedHwnd) suspendedHwnd = IntPtr.Zero;
            if (manualHwnd != IntPtr.Zero && fg != manualHwnd) manualHwnd = IntPtr.Zero;

            if (fg == IntPtr.Zero || Native.IsIconic(fg) || fg == Native.GetShellWindow()) { Release(reason); return; }
            Native.GetWindowThreadProcessId(fg, out uint pid);
            if (pid == ownPid || fg == suspendedHwnd) { Release(reason); return; }

            if (fg == manualHwnd)
            {
                Apply(fg, null, settings.ManualMode, true, reason);
                return;
            }
            if (!settings.Paused)
            {
                string path = WinUtil.WindowProcessPath(fg, out _);
                string proc = WinUtil.ProcessNameFromPath(path);
                var rule = settings.Rules.FirstOrDefault(r => r.Enabled && r.Process.Equals(proc, StringComparison.OrdinalIgnoreCase));
                if (rule != null)
                {
                    Apply(fg, rule, rule.Mode, false, reason == "focus" || reason == "start" ? "rule" : reason, path);
                    return;
                }
            }
            Release(reason);
        }

        /// <summary>Panic: free the cursor now. The window stays free until it loses focus and gets it back.</summary>
        public bool Panic(string reason = "panic")
        {
            bool was = State.Locked;
            if (was) suspendedHwnd = State.Hwnd;
            manualHwnd = IntPtr.Zero;
            Release(reason);
            Native.ClipCursor(IntPtr.Zero); // always, even if the clip wasn't ours
            return was;
        }

        /// <summary>"Lock to this monitor now" hotkey: toggles a lock on the foreground window, no rule needed.</summary>
        public bool ToggleLockNow()
        {
            if (State.Locked) { Panic("hotkey"); return false; }
            var fg = Foreground();
            if (fg == IntPtr.Zero || fg == Native.GetShellWindow() || Native.IsIconic(fg)) return false;
            Native.GetWindowThreadProcessId(fg, out uint pid);
            if (pid == ownPid) return false;
            string cls = Native.ClassOf(fg);
            if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "Progman" || cls == "WorkerW") return false;
            suspendedHwnd = IntPtr.Zero;
            manualHwnd = fg;
            Apply(fg, null, settings.ManualMode, true, "hotkey");
            return State.Locked;
        }

        /// <summary>Settings or rules changed: decide again.</summary>
        public void Refresh() { if (!disposed) Evaluate("settings"); }

        // ---- applying ----------------------------------------------------------------------------------

        /// <summary>The rectangle to confine the cursor to for a window, in physical pixels.</summary>
        public Rectangle TargetRect(IntPtr hwnd, CageMode mode)
        {
            Rectangle r = Rectangle.Empty;
            if (mode == CageMode.Window)
            {
                if (Native.GetClientRect(hwnd, out var cr) && cr.Right > cr.Left && cr.Bottom > cr.Top)
                {
                    var p = new Native.POINT(0, 0);
                    Native.ClientToScreen(hwnd, ref p);
                    r = new Rectangle(p.X, p.Y, cr.Right - cr.Left, cr.Bottom - cr.Top);
                }
                else if (Native.GetWindowRect(hwnd, out var wr)) r = Native.Rect(wr);
            }
            else
            {
                var hmon = Native.MonitorFromWindow(hwnd, 2 /*MONITOR_DEFAULTTONEAREST*/);
                var mi = new Native.MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(Native.MONITORINFOEX)) };
                if (Native.GetMonitorInfo(hmon, ref mi)) r = Native.Rect(mi.rcMonitor);
            }
            // never ask for more than the desktop
            var virt = new Rectangle(Native.GetSystemMetrics(76), Native.GetSystemMetrics(77), Native.GetSystemMetrics(78), Native.GetSystemMetrics(79));
            if (!virt.IsEmpty) r = Rectangle.Intersect(r, virt);
            return r;
        }

        void Apply(IntPtr hwnd, Rule rule, CageMode mode, bool manual, string reason, string path = null)
        {
            var rect = TargetRect(hwnd, mode);
            Trace?.Invoke($"apply {mode} {rect} manual={manual}");
            if (rect.Width < 8 || rect.Height < 8) { Release(reason); return; }

            var old = State.Clone();
            bool same = old.Locked && old.Hwnd == hwnd && old.Mode == mode && old.Manual == manual;
            var rc = Native.R(rect);
            Native.ClipCursor(ref rc);

            if (same && old.Rect == rect) return;
            if (path == null) path = WinUtil.WindowProcessPath(hwnd, out _);
            string proc = WinUtil.ProcessNameFromPath(path);
            State = new CageState
            {
                Locked = true,
                Hwnd = hwnd,
                Process = proc,
                ExePath = path ?? "",
                AppName = rule != null ? rule.Label : WinUtil.FriendlyAppName(path, proc),
                Mode = mode,
                Rect = rect,
                Manual = manual,
                Reapplied = same ? old.Reapplied : 0,
                Since = same ? old.Since : DateTime.Now,
                Reason = same ? old.Reason : reason,
            };
            recheck.Interval = Math.Max(50, settings.RecheckMs);
            recheck.Start();
            SetKeyboardHook(settings.ReleaseOnWinKey);
            if (!same) Changed?.Invoke(old, State.Clone());
        }

        void Release(string reason)
        {
            recheck.Stop();
            SetKeyboardHook(false);
            if (!State.Locked) return;
            var old = State.Clone();
            Native.ClipCursor(IntPtr.Zero);
            State = new CageState { Locked = false, Reason = reason, Since = DateTime.Now, AppName = old.AppName, Process = old.Process, ExePath = old.ExePath };
            Changed?.Invoke(old, State.Clone());
        }

        /// <summary>Runs every ~250 ms, and only while a lock is active.</summary>
        void Recheck()
        {
            if (disposed || !State.Locked) { recheck.Stop(); return; }
            try
            {
                var fg = Foreground();
                if (fg != State.Hwnd || !Native.IsWindow(State.Hwnd) || Native.IsIconic(State.Hwnd)) { Evaluate("focus"); return; }

                var want = TargetRect(State.Hwnd, State.Mode);
                if (want.Width < 8 || want.Height < 8) { Release("window gone"); return; }
                if (want != State.Rect)
                {
                    // the game window moved / resized or the monitor layout changed
                    var rc = Native.R(want);
                    Native.ClipCursor(ref rc);
                    State.Rect = want;
                    Changed?.Invoke(State.Clone(), State.Clone());
                    return;
                }
                Native.GetClipCursor(out var cur);
                var have = Native.Rect(cur);
                if (have == want) return;
                // Be polite: if the game clipped the cursor even tighter (e.g. to its own window), leave that alone.
                if (want.Contains(have) && have.Width > 0 && have.Height > 0) return;
                var r2 = Native.R(want);
                Native.ClipCursor(ref r2);
                State.Reapplied++;
                Reapplied?.Invoke();
            }
            catch { SafeRelease(); }
        }

        // ---- Win key -----------------------------------------------------------------------------------

        void SetKeyboardHook(bool on)
        {
            if (on && kbHook == IntPtr.Zero)
                kbHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, keyboardProc, Native.GetModuleHandle(null), 0);
            else if (!on && kbHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(kbHook);
                kbHook = IntPtr.Zero;
            }
        }

        /// <summary>Low-level keyboard hook, installed only while the cursor is locked. Watches for Win; never blocks a key.</summary>
        IntPtr OnKeyboard(int code, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (code >= 0 && (wParam == (IntPtr)Native.WM_KEYDOWN || wParam == (IntPtr)Native.WM_SYSKEYDOWN))
                {
                    var k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    if ((k.vkCode == 0x5B || k.vkCode == 0x5C) && State.Locked)
                    {
                        // Leave the hook quickly; release right after.
                        var h = kbHook;
                        BeginRelease("win");
                        return Native.CallNextHookEx(h, code, wParam, lParam);
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(kbHook, code, wParam, lParam);
        }

        void BeginRelease(string reason)
        {
            // Free the cursor immediately (cheap), then update state outside the hook callback.
            Native.ClipCursor(IntPtr.Zero);
            var t = new Timer { Interval = 1 };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); if (State.Locked) Panic(reason); };
            t.Start();
        }

        // ---- safety ------------------------------------------------------------------------------------

        /// <summary>Never leave the cursor confined: used on errors, exit and crashes.</summary>
        public static void SafeRelease()
        {
            try { Native.ClipCursor(IntPtr.Zero); } catch { }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            recheck.Stop();
            recheck.Dispose();
            followUp.Dispose();
            idle.Dispose();
            SetKeyboardHook(false);
            if (fgHook != IntPtr.Zero) Native.UnhookWinEvent(fgHook);
            if (minHook != IntPtr.Zero) Native.UnhookWinEvent(minHook);
            fgHook = minHook = IntPtr.Zero;
            SafeRelease();
            State = new CageState();
        }
    }
}
