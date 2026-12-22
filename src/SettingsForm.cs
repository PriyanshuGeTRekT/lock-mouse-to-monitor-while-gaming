using System;
using System.Drawing;
using System.Windows.Forms;

namespace CursorCage
{
    internal sealed class SettingsForm : CanvasForm
    {
        readonly AppController app;
        string capturing;         // "panic" or "locknow"
        string capturePreview;

        const float W = 560, Pad = 16, RowH = 62;

        public SettingsForm(AppController app)
        {
            this.app = app;
            DragHeight = 48;
            ShowInTaskbar = true;
            Icon = Theme.LoadIcon(32);
            KeyPreview = true;
            Text = "CursorCage settings";
            app.StateChanged += OnState;
        }

        void OnState() { if (!IsDisposed) Invalidate(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) app.StateChanged -= OnState;
            base.Dispose(disposing);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopCapture();
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); StopCapture(); }

        public void ShowAndActivate()
        {
            if (!Visible)
            {
                var pt = Cursor.Position;
                UiScale = Native.DpiScaleAt(pt);
                var ps = PixelSize;
                var wa = Screen.FromPoint(pt).WorkingArea;
                Location = new Point(wa.Left + (wa.Width - ps.Width) / 2 + (int)(40 * UiScale), wa.Top + Math.Max(0, (wa.Height - ps.Height) / 2));
                ClientSize = ps;
                Show();
                ApplySize();
            }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        public override SizeF LogicalSize => new SizeF(W, 56 + 26 + RowH * 3 + 22 + 26 + RowH * 4 + 18 + 88 + 16);

        protected override void Render(Graphics g)
        {
            var s = app.Settings;
            DrawTitleBar(g, "Settings", "CursorCage", false, Hide);
            float y = 56;
            SectionLabel(g, "Hotkeys", Pad + 2, y, 200);
            y += 26;
            Theme.Fill(g, new RectangleF(Pad, y, W - 2 * Pad, RowH * 3), 12, Theme.Card);
            HotkeyRow(g, y, "Release the cursor (panic)", "Works everywhere, even while the game has focus", "panic", s.PanicHotkey);
            Divider(g, y + RowH);
            y += RowH;
            HotkeyRow(g, y, "Lock the app in front now / unlock", "For apps without a rule. Ends when you switch away", "locknow", s.LockNowHotkey);
            Divider(g, y + RowH);
            y += RowH;
            Label(g, y, "Hotkey lock keeps the cursor in", "Each game in your list has its own choice");
            Segmented(g, new RectangleF(W - Pad - 16 - 236, y + (RowH - 32) / 2, 236, 32), "mm", s.ManualMode == CageMode.Monitor,
                "Whole monitor", "Window", v => { s.ManualMode = v ? CageMode.Monitor : CageMode.Window; app.Commit(); });
            y += RowH + 22;

            SectionLabel(g, "Behaviour", Pad + 2, y, 200);
            y += 26;
            Theme.Fill(g, new RectangleF(Pad, y, W - 2 * Pad, RowH * 4), 12, Theme.Card);
            ToggleRow(g, y, "Release when I press the Win key", "Start menu and Win shortcuts just work", "win", s.ReleaseOnWinKey,
                v => { s.ReleaseOnWinKey = v; app.Commit(); });
            Divider(g, y + RowH);
            y += RowH;
            ToggleRow(g, y, "Show a toast when the cursor locks", "Small click-through popup that never takes focus", "toast", s.ShowToasts,
                v => { s.ShowToasts = v; app.Commit(); });
            Divider(g, y + RowH);
            y += RowH;
            Label(g, y, "Re-check the lock every", "Only while locked; re-applies a reset lock");
            var opts = new[] { 100, 250, 500 };
            var sr = new RectangleF(W - Pad - 16 - 210, y + (RowH - 32) / 2, 210, 32);
            Theme.Fill(g, sr, 8, Color.FromArgb(0x22, 0x26, 0x42));
            Theme.Stroke(g, sr, 8, Color.FromArgb(0x34, 0x39, 0x5E));
            for (int i = 0; i < opts.Length; i++)
            {
                int v = opts[i];
                var r = new RectangleF(sr.X + 3 + i * 68, sr.Y + 3, 68, 26);
                bool on = s.RecheckMs == v;
                string key = "rc" + v;
                if (on) Theme.FillGradient(g, r, 6, Theme.Accent, Theme.Accent2, 0f);
                else if (IsHover(key)) Theme.Fill(g, r, 6, Theme.CardHover);
                Theme.Text(g, v + " ms", Theme.Ui(11.5f, true), on ? Color.White : IsHover(key) ? Theme.Fg : Theme.SubText, r, StringAlignment.Center, StringAlignment.Center, false);
                AddHit(r, key, () => { s.RecheckMs = v; app.Commit(); });
            }
            Divider(g, y + RowH);
            y += RowH;
            bool st = Startup.IsEnabled;
            ToggleRow(g, y, "Start with Windows", "Runs quietly in the tray after you sign in", "startup", st, v => Startup.Set(v));
            y += RowH + 18;

            var info = new RectangleF(Pad, y, W - 2 * Pad, 88);
            Theme.Fill(g, info, 12, Color.FromArgb(0x15, 0x18, 0x2B));
            Theme.Stroke(g, info, 12, Color.FromArgb(0x26, 0x2A, 0x48));
            Theme.Glyph(g, Theme.GShield, 18, Theme.Ok, new RectangleF(info.X + 14, info.Y + 14, 24, 24));
            Theme.Text(g, "Locks with the standard Windows ClipCursor API", Theme.Ui(12.5f, true), Theme.Fg, new RectangleF(info.X + 48, info.Y + 12, info.Width - 60, 20));
            Theme.Text(g, "No injection or memory reads. Win-key release uses a keyboard hook.", Theme.Ui(11.5f), Theme.SubText, new RectangleF(info.X + 48, info.Y + 34, info.Width - 60, 18));
            Theme.Text(g, "Settings: " + WinUtil.PublicPath(Settings.FilePath), Theme.Ui(11), Theme.Faint, new RectangleF(info.X + 48, info.Y + 56, info.Width - 60, 18));
        }

        void Label(Graphics g, float y, string title, string sub)
        {
            Theme.Text(g, title, Theme.Ui(13, true), Theme.Fg, new RectangleF(Pad + 18, y + 11, 280, 22));
            Theme.Text(g, sub, Theme.Ui(11.5f), Theme.SubText, new RectangleF(Pad + 18, y + 33, 290, 18));
        }

        void Divider(Graphics g, float y)
        {
            using (var p = new Pen(Color.FromArgb(0x26, 0x2A, 0x48), 1f)) g.DrawLine(p, Pad + 16, y, W - Pad - 16, y);
        }

        void ToggleRow(Graphics g, float y, string title, string sub, string key, bool on, Action<bool> set)
        {
            Label(g, y, title, sub);
            var tg = new RectangleF(W - Pad - 16 - 44, y + (RowH - 22) / 2, 44, 22);
            Theme.Toggle(g, tg, on, IsHover(key));
            AddHit(new RectangleF(Pad + 6, y + 4, W - 2 * Pad - 12, RowH - 8), key, () => { set(!on); Invalidate(); });
        }

        void Segmented(Graphics g, RectangleF sr, string key, bool first, string a, string b, Action<bool> set)
        {
            Theme.Fill(g, sr, 8, Color.FromArgb(0x22, 0x26, 0x42));
            Theme.Stroke(g, sr, 8, Color.FromArgb(0x34, 0x39, 0x5E));
            float hw = (sr.Width - 6) / 2;
            var ra = new RectangleF(sr.X + 3, sr.Y + 3, hw, sr.Height - 6);
            var rb = new RectangleF(sr.X + 3 + hw, sr.Y + 3, hw, sr.Height - 6);
            void One(RectangleF r, bool on, string text, string k, bool val)
            {
                if (on) Theme.FillGradient(g, r, 6, Theme.Accent, Theme.Accent2, 0f);
                else if (IsHover(k)) Theme.Fill(g, r, 6, Theme.CardHover);
                Theme.Text(g, text, Theme.Ui(11.5f, true), on ? Color.White : IsHover(k) ? Theme.Fg : Theme.SubText, r, StringAlignment.Center, StringAlignment.Center, false);
                AddHit(r, k, () => set(val));
            }
            One(ra, first, a, key + "_a", true);
            One(rb, !first, b, key + "_b", false);
        }

        void HotkeyRow(Graphics g, float y, string title, string sub, string owner, string value)
        {
            Label(g, y, title, sub);
            var box = new RectangleF(W - Pad - 16 - 200, y + (RowH - 34) / 2, 200, 34);
            bool cap = capturing == owner;
            Theme.Fill(g, box, 8, cap ? Color.FromArgb(0x16, 0x2C, 0x3C) : IsHover("hk_" + owner) ? Theme.CardHover : Color.FromArgb(0x22, 0x26, 0x42));
            Theme.Stroke(g, box, 8, cap ? Theme.Accent : Color.FromArgb(0x34, 0x39, 0x5E), cap ? 1.5f : 1f);
            if (cap)
                Theme.Text(g, capturePreview ?? "Press the new keys\u2026", Theme.Ui(12, true), Theme.AccentSoft, box, StringAlignment.Center, StringAlignment.Center, false);
            else if (Hotkey.TryParse(value, out var hk))
            {
                var parts = hk.Parts();
                float w = 0;
                using (var tmp = new Bitmap(1, 1)) using (var mg = Graphics.FromImage(tmp)) w = Theme.Keycaps(mg, parts, 0, -100, 24, 11.5f);
                Theme.Keycaps(g, parts, box.X + (box.Width - w) / 2, box.Y + 5, 24, 11.5f, true);
            }
            else Theme.Text(g, "Click to set", Theme.Ui(12), Theme.SubText, box, StringAlignment.Center, StringAlignment.Center, false);
            if (app.FailedHotkeys.Contains(owner) && !cap)
                Theme.Text(g, "In use by another app", Theme.Ui(11, true), Theme.Danger, new RectangleF(box.X - 150, box.Y, 142, box.Height), StringAlignment.Far);
            AddHit(box, "hk_" + owner, () => { if (cap) StopCapture(); else StartCapture(owner); });
        }

        // ---- hotkey recording -----------------------------------------------------------------------

        void StartCapture(string owner)
        {
            capturing = owner;
            capturePreview = null;
            app.SuspendHotkeys(true);
            Invalidate();
        }

        void StopCapture()
        {
            if (capturing == null) return;
            capturing = null;
            capturePreview = null;
            app.SuspendHotkeys(false);
            Invalidate();
        }

        static bool WinDown => (Native.GetKeyState(0x5B) & 0x8000) != 0 || (Native.GetKeyState(0x5C) & 0x8000) != 0;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (capturing == null)
            {
                if (keyData == Keys.Escape) { Hide(); return true; }
                return base.ProcessCmdKey(ref msg, keyData);
            }
            var key = keyData & Keys.KeyCode;
            var mods = keyData & Keys.Modifiers;
            if (key == Keys.Cancel) key = Keys.Pause; // Ctrl+Pause arrives as Ctrl+Break
            var hk = new Hotkey { Ctrl = (mods & Keys.Control) != 0, Alt = (mods & Keys.Alt) != 0, Shift = (mods & Keys.Shift) != 0, Win = WinDown };
            if (mods == Keys.None && !hk.Win)
            {
                if (key == Keys.Escape) { StopCapture(); return true; }
                if (key == Keys.Back || key == Keys.Delete) { var o = capturing; StopCapture(); Assign(o, ""); return true; }
            }
            if (Hotkey.IsModifierKey(key))
            {
                capturePreview = string.Join(" + ", hk.Parts()) + " + \u2026";
                Invalidate();
                return true;
            }
            bool special = (key >= Keys.F1 && key <= Keys.F24) || key == Keys.Pause || key == Keys.Scroll;
            if (hk.Modifiers == 0 && !special)
            {
                capturePreview = "Add Ctrl / Alt / Shift";
                Invalidate();
                return true;
            }
            hk.Key = key;
            var owner = capturing;
            StopCapture();
            Assign(owner, hk.ToString());
            return true;
        }

        void Assign(string owner, string value)
        {
            var s = app.Settings;
            if (!string.IsNullOrEmpty(value))
            {
                if (owner != "panic" && Same(s.PanicHotkey, value)) s.PanicHotkey = "";
                if (owner != "locknow" && Same(s.LockNowHotkey, value)) s.LockNowHotkey = "";
            }
            if (owner == "panic") s.PanicHotkey = value; else s.LockNowHotkey = value;
            s.Save();
            app.RegisterHotkeys();
            app.Commit();
        }

        static bool Same(string a, string b) =>
            Hotkey.TryParse(a, out var x) && Hotkey.TryParse(b, out var y) && x.ToString() == y.ToString();
    }
}
