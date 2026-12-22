using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace CursorCage
{
    internal struct Hotkey
    {
        public Keys Key;
        public bool Ctrl, Alt, Shift, Win;

        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

        public bool IsEmpty => Key == Keys.None;
        public uint Modifiers => (Ctrl ? MOD_CONTROL : 0) | (Alt ? MOD_ALT : 0) | (Shift ? MOD_SHIFT : 0) | (Win ? MOD_WIN : 0);

        public static bool TryParse(string s, out Hotkey hk)
        {
            hk = default;
            if (string.IsNullOrWhiteSpace(s)) return false;
            foreach (var part in s.Split('+'))
            {
                var p = part.Trim();
                if (p.Length == 0) continue;
                switch (p.ToLowerInvariant())
                {
                    case "ctrl": case "control": hk.Ctrl = true; continue;
                    case "alt": hk.Alt = true; continue;
                    case "shift": hk.Shift = true; continue;
                    case "win": case "windows": hk.Win = true; continue;
                }
                if (p.Length == 1 && char.IsDigit(p[0])) { hk.Key = Keys.D0 + (p[0] - '0'); continue; }
                if (KeyNames.TryGetValue(p, out var named)) { hk.Key = named; continue; }
                if (Enum.TryParse(p, true, out Keys k)) { hk.Key = k; continue; }
                return false;
            }
            return !hk.IsEmpty;
        }

        static readonly Dictionary<string, Keys> KeyNames = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
        {
            { "PgUp", Keys.PageUp }, { "PgDn", Keys.PageDown }, { "Esc", Keys.Escape }, { "Del", Keys.Delete },
            { "Ins", Keys.Insert }, { "`", Keys.Oemtilde }, { "-", Keys.OemMinus }, { "=", Keys.Oemplus },
            { "[", Keys.OemOpenBrackets }, { "]", Keys.OemCloseBrackets }, { ";", Keys.OemSemicolon },
            { "'", Keys.OemQuotes }, { ",", Keys.Oemcomma }, { ".", Keys.OemPeriod }, { "/", Keys.OemQuestion },
            { "\\", Keys.OemPipe }, { "Num0", Keys.NumPad0 }, { "Num1", Keys.NumPad1 }, { "Num2", Keys.NumPad2 },
            { "Num3", Keys.NumPad3 }, { "Num4", Keys.NumPad4 }, { "Num5", Keys.NumPad5 }, { "Num6", Keys.NumPad6 },
            { "Num7", Keys.NumPad7 }, { "Num8", Keys.NumPad8 }, { "Num9", Keys.NumPad9 },
        };

        public static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num" + (k - Keys.NumPad0);
            foreach (var kv in KeyNames) if (kv.Value == k && kv.Key.Length > 1 && !kv.Key.StartsWith("Num")) return kv.Key;
            foreach (var kv in KeyNames) if (kv.Value == k) return kv.Key;
            switch (k)
            {
                case Keys.Return: return "Enter";
                case Keys.Next: return "PgDn";
                case Keys.Prior: return "PgUp";
                case Keys.Capital: return "CapsLock";
                case Keys.Cancel: return "Pause";
                case Keys.Scroll: return "ScrollLock";
            }
            return k.ToString();
        }

        public string[] Parts()
        {
            var l = new List<string>();
            if (Ctrl) l.Add("Ctrl");
            if (Alt) l.Add("Alt");
            if (Shift) l.Add("Shift");
            if (Win) l.Add("Win");
            if (!IsEmpty) l.Add(KeyName(Key));
            return l.ToArray();
        }

        public override string ToString() => string.Join("+", Parts());

        public static bool IsModifierKey(Keys k) =>
            k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin ||
            k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.LShiftKey || k == Keys.RShiftKey ||
            k == Keys.LMenu || k == Keys.RMenu;
    }

    /// <summary>Hidden window that owns all RegisterHotKey registrations.</summary>
    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        readonly Dictionary<int, Action> actions = new Dictionary<int, Action>();
        int nextId = 1;

        public HotkeyWindow() { CreateHandle(new CreateParams { Caption = "CursorCageHotkeys" }); }

        /// <summary>Registers a hotkey; returns false when another program already owns the combination.</summary>
        public bool Register(Hotkey hk, Action action)
        {
            int id = nextId++;
            if (!Native.RegisterHotKey(Handle, id, hk.Modifiers | Hotkey.MOD_NOREPEAT, (uint)hk.Key)) return false;
            actions[id] = action;
            // With Ctrl held, the Pause key arrives as VK_CANCEL (Ctrl+Break), so register that too.
            if (hk.Key == Keys.Pause && hk.Ctrl)
            {
                int id2 = nextId++;
                if (Native.RegisterHotKey(Handle, id2, hk.Modifiers | Hotkey.MOD_NOREPEAT, (uint)Keys.Cancel)) actions[id2] = action;
            }
            return true;
        }

        public void UnregisterAll()
        {
            foreach (var id in actions.Keys) Native.UnregisterHotKey(Handle, id);
            actions.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && actions.TryGetValue(m.WParam.ToInt32(), out var a))
            {
                try { a(); } catch { }
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose() { UnregisterAll(); DestroyHandle(); }
    }
}
