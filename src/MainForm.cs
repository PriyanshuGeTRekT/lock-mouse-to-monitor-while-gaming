using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CursorCage
{
    internal sealed class MainForm : CanvasForm
    {
        readonly AppController app;
        readonly Timer clock;
        Rule armedDelete;
        DateTime armedAt;
        RectangleF addButton;
        /// <summary>Screenshot mode: a cage state to show instead of the live engine state.</summary>
        public CageState PreviewState;

        const float W = 700, Pad = 16, StatusH = 88, ViewH = 210, RuleH = 64, RuleGap = 8, KeysH = 64;

        public MainForm(AppController app)
        {
            this.app = app;
            DragHeight = 48;
            ShowInTaskbar = true;
            Icon = Theme.LoadIcon(32);
            KeyPreview = true;
            Text = "CursorCage";
            app.StateChanged += OnState;
            clock = new Timer { Interval = 1000 };
            clock.Tick += (s, e) => { if (armedDelete != null && (DateTime.Now - armedAt).TotalSeconds > 3) { armedDelete = null; Invalidate(); } };
        }

        CageState State => PreviewState ?? app.Engine.State;

        void OnState()
        {
            if (IsDisposed) return;
            ApplySize();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { app.RefreshMonitors(); clock.Start(); } else clock.Stop();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { app.StateChanged -= OnState; clock.Dispose(); }
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void ShowAndActivate()
        {
            if (!Visible)
            {
                var pt = Cursor.Position;
                UiScale = Native.DpiScaleAt(pt);
                var ps = PixelSize;
                var wa = Screen.FromPoint(pt).WorkingArea;
                Location = new Point(wa.Left + (wa.Width - ps.Width) / 2, wa.Top + Math.Max(0, (wa.Height - ps.Height) / 2));
                ClientSize = ps;
                Show();
                ApplySize();
            }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        float RulesH => app.Settings.Rules.Count == 0 ? 112 : app.Settings.Rules.Count * (RuleH + RuleGap) - RuleGap;
        public override SizeF LogicalSize => new SizeF(W, 56 + StatusH + 22 + 24 + ViewH + 22 + 36 + RulesH + 22 + KeysH + 16);

        protected override void Render(Graphics g)
        {
            DrawTitleBar(g, "CursorCage", "lock the mouse to your game", true, Hide, (Theme.GSettings, "tb_settings", app.ShowSettings));
            float y = 56;
            DrawStatus(g, new RectangleF(Pad, y, W - 2 * Pad, StatusH));
            y += StatusH + 22;

            SectionLabel(g, "Where the cursor can go", Pad + 2, y, 260);
            int n = app.Monitors.Count;
            Theme.Text(g, n == 1 ? "1 monitor connected" : $"{n} monitors connected", Theme.Ui(11.5f), Theme.Faint,
                new RectangleF(W - Pad - 220, y, 218, 18), StringAlignment.Far);
            y += 24;
            var card = new RectangleF(Pad, y, W - 2 * Pad, ViewH);
            Theme.Fill(g, card, 12, Theme.Card);
            CageView.Draw(g, RectangleF.Inflate(card, -18, -14), app.Monitors, State);
            y += ViewH + 22;

            SectionLabel(g, "Games & apps that lock the cursor", Pad + 2, y + 8, 300);
            var add = new RectangleF(W - Pad - 150, y, 150, 30);
            if (IsHover("add")) Theme.FillGradient(g, add, 8, Theme.Mix(Theme.Accent, Color.White, 0.12f), Theme.Mix(Theme.Accent2, Color.White, 0.12f), 0f);
            else Theme.FillGradient(g, add, 8, Theme.Accent, Theme.Accent2, 0f);
            Theme.Glyph(g, Theme.GAdd, 12, Color.White, new RectangleF(add.X + 10, add.Y, 18, add.Height));
            Theme.Text(g, "Add running app", Theme.Ui(12.5f, true), Color.White, new RectangleF(add.X + 32, add.Y, add.Width - 36, add.Height));
            AddHit(add, "add", PickRunning);
            addButton = add;
            var br = new RectangleF(add.X - 8 - 104, y, 104, 30);
            Theme.Fill(g, br, 8, IsHover("browse") ? Theme.CardHover : Theme.Chip);
            Theme.Stroke(g, br, 8, Color.FromArgb(0x38, 0x3D, 0x63));
            Theme.Glyph(g, Theme.GFolder, 12, Theme.SubText, new RectangleF(br.X + 8, br.Y, 20, br.Height));
            Theme.Text(g, "Browse .exe", Theme.Ui(12, true), Theme.Fg, new RectangleF(br.X + 30, br.Y, br.Width - 32, br.Height), ellipsis: false);
            AddHit(br, "browse", BrowseExe);
            y += 36;

            if (app.Settings.Rules.Count == 0)
            {
                var r = new RectangleF(Pad, y, W - 2 * Pad, 112);
                Theme.Fill(g, r, 12, Theme.Card);
                Theme.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 12, Color.FromArgb(0x2E, 0x33, 0x55));
                Theme.Glyph(g, Theme.GGame, 24, Theme.Accent, new RectangleF(r.X, r.Y + 14, r.Width, 32));
                Theme.Text(g, "No games yet", Theme.Ui(14, true), Theme.Fg, new RectangleF(r.X, r.Y + 50, r.Width, 22), StringAlignment.Center);
                Theme.Text(g, "Start your game, then click \u201CAdd running app\u201D. The cursor locks whenever it's in front.", Theme.Ui(12), Theme.SubText,
                    new RectangleF(r.X, r.Y + 72, r.Width, 20), StringAlignment.Center);
                AddHit(r, "add_empty", PickRunning);
                y += 112;
            }
            foreach (var rule in app.Settings.Rules.ToList())
            {
                DrawRule(g, rule, new RectangleF(Pad, y, W - 2 * Pad, RuleH));
                y += RuleH + RuleGap;
            }
            if (app.Settings.Rules.Count > 0) y -= RuleGap;
            y += 22;
            DrawKeys(g, new RectangleF(Pad, y, W - 2 * Pad, KeysH));
        }

        void DrawStatus(Graphics g, RectangleF r)
        {
            var s = State;
            bool locked = s.Locked, paused = app.Settings.Paused;
            Theme.Fill(g, r, 12, Theme.Card);
            if (locked) Theme.FillGradient(g, r, 12, Color.FromArgb(0x14, 0x33, 0x45), Color.FromArgb(0x1A, 0x1D, 0x33), 0f);
            var ic = new RectangleF(r.X + 18, r.Y + 18, 52, 52);
            if (locked) Theme.FillCircleGradient(g, ic, Theme.Accent, Theme.Accent2);
            else Theme.Circle(g, ic, Color.FromArgb(0x2C, 0x31, 0x55));
            Theme.Glyph(g, locked ? Theme.GLock : Theme.GUnlock, 21, locked ? Color.White : Theme.SubText, ic);

            string title, sub;
            if (locked)
            {
                title = "Locked to " + s.AppName;
                var mon = Monitors.ForRect(app.Monitors, s.Rect);
                string where = s.Mode == CageMode.Window
                    ? $"Inside the game window ({s.Rect.Width} \u00D7 {s.Rect.Height})"
                    : mon != null ? $"Monitor {mon.Number}  \u00B7  {mon.DisplayName}  \u00B7  {mon.Resolution}" : $"{s.Rect.Width} \u00D7 {s.Rect.Height}";
                sub = where + (s.Manual ? "  \u00B7  by hotkey" : "");
                if (s.Reapplied > 0) sub += $"  \u00B7  re-applied {s.Reapplied}\u00D7";
            }
            else
            {
                title = "Cursor is free";
                int n = app.ActiveRuleCount;
                sub = paused ? "Auto-lock is paused. The lock-now hotkey still works."
                    : n == 0 ? "Add a game below, or press " + Pretty(app.Settings.LockNowHotkey) + " in any app"
                    : $"Waiting for {(n == 1 ? "your game" : $"one of your {n} games")} to be in front";
            }
            float textW = r.Width - 90 - 230;
            Theme.Text(g, title, Theme.Ui(17, true), Theme.Fg, new RectangleF(r.X + 86, r.Y + 17, textW, 28));
            Theme.Text(g, sub, Theme.Ui(12), locked ? Theme.AccentSoft : Theme.SubText, new RectangleF(r.X + 86, r.Y + 46, textW, 20));

            // auto-lock toggle
            var tg = new RectangleF(r.Right - 18 - 44, r.Y + 22, 44, 22);
            Theme.Toggle(g, tg, !paused, IsHover("pause"));
            Theme.Text(g, paused ? "Auto-lock off" : "Auto-lock on", Theme.Ui(11, true), Theme.SubText, new RectangleF(tg.X - 30, tg.Bottom + 6, 104, 16), StringAlignment.Center);
            AddHit(RectangleF.Inflate(tg, 8, 10), "pause", () => app.SetPaused(!paused));

            if (locked)
            {
                var rel = new RectangleF(tg.X - 20 - 118, r.Y + (r.Height - 34) / 2, 118, 34);
                Theme.Fill(g, rel, 8, IsHover("release") ? Theme.CardHover : Theme.Chip);
                Theme.Stroke(g, rel, 8, Color.FromArgb(0x38, 0x3D, 0x63));
                Theme.Glyph(g, Theme.GUnlock, 13, Theme.Accent, new RectangleF(rel.X + 8, rel.Y, 22, rel.Height));
                Theme.Text(g, "Release now", Theme.Ui(12.5f, true), Theme.Fg, new RectangleF(rel.X + 32, rel.Y, rel.Width - 34, rel.Height), ellipsis: false);
                AddHit(rel, "release", app.ReleaseNow);
            }
        }

        void DrawRule(Graphics g, Rule rule, RectangleF r)
        {
            string k = rule.Id;
            bool en = rule.Enabled;
            bool active = State.Locked && !State.Manual && State.Process.Equals(rule.Process, StringComparison.OrdinalIgnoreCase);
            Theme.Fill(g, r, 12, Theme.Card);
            if (active) { Theme.FillGradient(g, r, 12, Color.FromArgb(0x15, 0x2E, 0x40), Theme.Card, 0f); Theme.Stroke(g, r, 12, Color.FromArgb(120, Theme.Accent), 1f); }
            Color fg = en ? Theme.Fg : Theme.Faint, sub = en ? Theme.SubText : Color.FromArgb(0x55, 0x5A, 0x7E);

            var ir = new RectangleF(r.X + 14, r.Y + (r.Height - 40) / 2, 40, 40);
            Theme.Fill(g, ir, 9, Color.FromArgb(0x24, 0x28, 0x45));
            var icon = WinUtil.AppIcon(rule.ExePath);
            if (icon != null)
            {
                if (!en) using (var ia = Dim()) g.DrawImage(icon, Rectangle.Round(RectangleF.Inflate(ir, -6, -6)), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, ia);
                else g.DrawImage(icon, RectangleF.Inflate(ir, -6, -6));
            }
            else Theme.Glyph(g, Theme.GGame, 16, sub, ir);

            float nameW = r.Width - 66 - 330;
            Theme.Text(g, rule.Label, Theme.Ui(14, true), fg, new RectangleF(r.X + 66, r.Y + 11, nameW, 22));
            string s2 = rule.ExeFile.ToLowerInvariant();
            if (active) s2 = "locked now  \u00B7  " + s2;
            Theme.Text(g, s2, Theme.Ui(11.5f, active), active ? Theme.Accent : sub, new RectangleF(r.X + 66, r.Y + 34, nameW, 18));

            // toggle + delete on the right
            float bx = r.Right - 14 - 40;
            var tg = new RectangleF(bx, r.Y + (r.Height - 22) / 2, 40, 22);
            Theme.Toggle(g, tg, en, IsHover("tg_" + k));
            AddHit(RectangleF.Inflate(tg, 6, 10), "tg_" + k, () => app.SetEnabled(rule, !en));

            bool armed = armedDelete == rule;
            bx -= 10 + (armed ? 64 : 32);
            var del = new RectangleF(bx, r.Y + (r.Height - 32) / 2, armed ? 64 : 32, 32);
            if (armed) { Theme.Fill(g, del, 8, Color.FromArgb(0xC4, 0x2B, 0x1C)); Theme.Text(g, "Remove", Theme.Ui(12, true), Color.White, del, StringAlignment.Center, StringAlignment.Center, false); }
            else
            {
                if (IsHover("del_" + k)) Theme.Fill(g, del, 8, Color.FromArgb(0x3A, 0x22, 0x2C));
                Theme.Glyph(g, Theme.GDelete, 13, IsHover("del_" + k) ? Theme.Danger : Theme.SubText, del);
            }
            AddHit(del, "del_" + k, () =>
            {
                if (armedDelete == rule) { armedDelete = null; app.DeleteRule(rule); }
                else { armedDelete = rule; armedAt = DateTime.Now; Invalidate(); }
            });

            // mode: whole monitor | game window
            bx -= 14 + 236;
            var seg = new RectangleF(bx, r.Y + (r.Height - 32) / 2, 236, 32);
            Theme.Fill(g, seg, 8, Color.FromArgb(0x22, 0x26, 0x42));
            Theme.Stroke(g, seg, 8, Color.FromArgb(0x34, 0x39, 0x5E));
            var a = new RectangleF(seg.X + 3, seg.Y + 3, 115, 26);
            var b = new RectangleF(seg.X + 118, seg.Y + 3, 115, 26);
            void Seg(RectangleF sr, CageMode m, string glyph, string text)
            {
                bool on = rule.Mode == m;
                string key = "m" + (int)m + "_" + k;
                if (on) { if (en) Theme.FillGradient(g, sr, 6, Theme.Accent, Theme.Accent2, 0f); else Theme.Fill(g, sr, 6, Color.FromArgb(0x3A, 0x40, 0x68)); }
                else if (IsHover(key)) Theme.Fill(g, sr, 6, Theme.CardHover);
                Color c = on ? Color.White : IsHover(key) ? Theme.Fg : Theme.SubText;
                Theme.Glyph(g, glyph, 11, c, new RectangleF(sr.X + 7, sr.Y, 16, sr.Height));
                Theme.Text(g, text, Theme.Ui(11.5f, true), c, new RectangleF(sr.X + 25, sr.Y, sr.Width - 27, sr.Height), ellipsis: false);
                AddHit(sr, key, () => app.SetMode(rule, m));
            }
            Seg(a, CageMode.Monitor, Theme.GMonitor, "Whole monitor");
            Seg(b, CageMode.Window, Theme.GWindow, "Game window");
        }

        static System.Drawing.Imaging.ImageAttributes Dim()
        {
            var ia = new System.Drawing.Imaging.ImageAttributes();
            var cm = new System.Drawing.Imaging.ColorMatrix(new[]
            {
                new float[] { .3f, .3f, .3f, 0, 0 }, new float[] { .3f, .3f, .3f, 0, 0 }, new float[] { .3f, .3f, .3f, 0, 0 },
                new float[] { 0, 0, 0, .55f, 0 }, new float[] { 0, 0, 0, 0, 1 },
            });
            ia.SetColorMatrix(cm);
            return ia;
        }

        void DrawKeys(Graphics g, RectangleF r)
        {
            Theme.Fill(g, r, 12, Theme.Card);
            float x = r.X + 18, y = r.Y + 10;
            void Block(string owner, string label, string hk, float width)
            {
                Theme.Text(g, label, Theme.Ui(11, true), Theme.Faint, new RectangleF(x, y, width, 16));
                if (Hotkey.TryParse(hk, out var h))
                {
                    float kw = Theme.Keycaps(g, h.Parts(), x, y + 20, 24, 11.5f, true);
                    if (app.FailedHotkeys.Contains(owner))
                        Theme.Text(g, "in use by another app", Theme.Ui(11, true), Theme.Danger, new RectangleF(x + kw + 8, y + 20, 140, 24));
                }
                else Theme.Text(g, "not set", Theme.Ui(12), Theme.SubText, new RectangleF(x, y + 20, width, 24));
                x += width;
            }
            Block("panic", "RELEASE NOW (PANIC)", app.Settings.PanicHotkey, 200);
            Block("locknow", "LOCK THIS APP NOW / UNLOCK", app.Settings.LockNowHotkey, 200);
            Theme.Text(g, "ALSO RELEASES", Theme.Ui(11, true), Theme.Faint, new RectangleF(x, y, 150, 16));
            float kx = x;
            kx += Theme.Keycap(g, "Alt", kx, y + 20, 24, 11.5f) ;
            Theme.Text(g, "+", Theme.Ui(11.5f), Theme.Faint, new RectangleF(kx, y + 20, 12, 24), StringAlignment.Center, StringAlignment.Center, false);
            kx += 12;
            kx += Theme.Keycap(g, "Tab", kx, y + 20, 24, 11.5f) + 8;
            if (app.Settings.ReleaseOnWinKey) Theme.Keycap(g, "Win", kx, y + 20, 24, 11.5f);

            var ch = new RectangleF(r.Right - 16 - 86, r.Y + (r.Height - 30) / 2, 86, 30);
            Theme.Fill(g, ch, 8, IsHover("keys") ? Theme.CardHover : Theme.Chip);
            Theme.Stroke(g, ch, 8, Color.FromArgb(0x38, 0x3D, 0x63));
            Theme.Glyph(g, Theme.GKeyboard, 12, Theme.SubText, new RectangleF(ch.X + 8, ch.Y, 20, ch.Height));
            Theme.Text(g, "Change", Theme.Ui(12, true), Theme.Fg, new RectangleF(ch.X + 32, ch.Y, ch.Width - 34, ch.Height), ellipsis: false);
            AddHit(ch, "keys", app.ShowSettings);
        }

        static string Pretty(string hk) => Hotkey.TryParse(hk, out var h) ? string.Join("+", h.Parts()) : hk;

        // ---- adding apps -----------------------------------------------------------------------------

        void PickRunning()
        {
            var apps = WinUtil.RunningApps();
            var picker = new AppPickerForm(apps, a => app.AddRule(a.ExePath, a.Process, a.Name));
            var pt = PointToScreen(new Point((int)((addButton.Right - AppPickerForm.LogicalW) * UiScale), (int)((addButton.Bottom + 6) * UiScale)));
            picker.ShowAt(pt, UiScale);
        }

        void BrowseExe()
        {
            using (var d = new OpenFileDialog
            {
                Title = "Pick the game's .exe",
                Filter = "Programs (*.exe)|*.exe",
                CheckFileExists = true,
                InitialDirectory = Directory.Exists(@"C:\Program Files (x86)\Steam\steamapps\common") ? @"C:\Program Files (x86)\Steam\steamapps\common" : "",
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string proc = Path.GetFileNameWithoutExtension(d.FileName);
                app.AddRule(d.FileName, proc, WinUtil.FriendlyAppName(d.FileName, proc));
            }
        }
    }
}
