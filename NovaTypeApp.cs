using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NovaType
{
    /// <summary>
    /// Silky-smooth layered floating pill (WS_EX_LAYERED + UpdateLayeredWindow for TRUE per-pixel anti-aliasing,
    /// zero jagged borders, zero focus stealing via WS_EX_NOACTIVATE, edge dock collapse to tiny සිං tab).
    /// </summary>
    public class NovaTypeForm : Form
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x, y; public POINT(int x, int y) { this.x = x; this.y = y; } }
        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int cx, cy; public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteObject(IntPtr hObject);

        private readonly KeyboardHook _hook;
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem _miToggle;
        private readonly ToolStripMenuItem _miMode;
        private readonly ToolStripMenuItem _miStartup;
        private const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string APP_NAME = "NovaType";

        private bool _isMinimizedTab = false;
        private Point _expandedPos;
        private bool _dragging = false;
        private Point _dragStartScreen;
        private Point _dragStartForm;
        private bool _dragMoved = false;

        // Expanded pill geometry (includes 6px soft shadow padding on each side)
        private const int PAD = 4;
        private const int EXP_W = 308;
        private const int EXP_H = 44;
        private const int MIN_W = 60;
        private const int MIN_H = 38;

        private readonly Rectangle _rcToggle = new Rectangle(112, 10, 56, 24);
        private readonly Rectangle _rcMode = new Rectangle(173, 10, 68, 24);
        private readonly Rectangle _rcMin = new Rectangle(250, 10, 22, 24);
        private readonly Rectangle _rcClose = new Rectangle(274, 10, 22, 24);

        private int _hoverZone = -1;

        public NovaTypeForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(EXP_W, EXP_H);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _expandedPos = new Point(wa.Right - EXP_W - 20, wa.Top + 140);
            Location = _expandedPos;

            _hook = new KeyboardHook();
            _hook.StateChanged += () =>
            {
                if (IsHandleCreated)
                    BeginInvoke(new Action(RefreshVisuals));
            };
            _hook.Start();

            var menu = new ContextMenuStrip();
            _miToggle = new ToolStripMenuItem("Enable Sinhala  (Ctrl+Shift+S)", null, (s, e) => ToggleEnabled());
            _miMode = new ToolStripMenuItem("Mode: Unicode  (Ctrl+Shift+U)", null, (s, e) => ToggleMode());
            var miGuide = new ToolStripMenuItem("Vowel Shortcut Guide", null, (s, e) =>
            {
                MessageBox.Show(
                    "NovaType Singlish Quick Guide\n\n" +
                    "• a = අ   |  aa = ආ   |  ae = ඇ   |  aae / aee = ඈ\n" +
                    "• i = ඉ   |  ii = ඊ    |  u = උ    |  uu = ඌ\n" +
                    "• e = එ   |  ee / E = ඒ (e.g. eeka = ඒක, mee = මේ)\n" +
                    "• o = ඔ   |  oo / O = ඕ (e.g. kooma = කෝම)\n" +
                    "• ai = ඓ  |  au = ඖ    |  x / ng = ං\n" +
                    "• k/g/t/d/p/b + r + vowel = රකාරාංශය (prashna = ප්‍රශ්න)\n\n" +
                    "Hotkeys:\n" +
                    "• Ctrl + Shift + S : Toggle ON / OFF\n" +
                    "• Ctrl + Shift + U : Switch UNICODE / FM Abhaya",
                    "NovaType v2.0 — Guide",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            });
            var miShow = new ToolStripMenuItem("Show Floating Pill", null, (s, e) => { _isMinimizedTab = false; ApplyModeSize(); Show(); RenderLayered(); });
            var miMin = new ToolStripMenuItem("Dock to Edge (සිං)", null, (s, e) => { _isMinimizedTab = true; ApplyModeSize(); Show(); RenderLayered(); });
            _miStartup = new ToolStripMenuItem("Run on Windows Startup", null, (s, e) => ToggleStartup());
            _miStartup.Checked = IsStartupEnabled();
            var miExit = new ToolStripMenuItem("Exit NovaType", null, (s, e) => Application.Exit());

            menu.Items.Add(_miToggle);
            menu.Items.Add(_miMode);
            menu.Items.Add(miGuide);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miShow);
            menu.Items.Add(miMin);
            menu.Items.Add(_miStartup);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _trayIcon = new NotifyIcon
            {
                Text = "NovaType v2.0 — Sinhala Singlish (Ctrl+Shift+S)",
                ContextMenuStrip = menu,
                Icon = CreateTrayIcon(false),
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) =>
            {
                if (!Visible) Show();
                _isMinimizedTab = !_isMinimizedTab;
                ApplyModeSize();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshVisuals();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_LAYERED;
                return cp;
            }
        }

        private void ApplyModeSize()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (_isMinimizedTab)
            {
                _expandedPos = Location;
                Size = new Size(MIN_W, MIN_H);
                Location = new Point(wa.Right - MIN_W - 4, Math.Max(wa.Top + 10, Math.Min(wa.Bottom - MIN_H - 10, _expandedPos.Y + 3)));
            }
            else
            {
                Size = new Size(EXP_W, EXP_H);
                int x = Math.Max(wa.Left + 4, Math.Min(wa.Right - EXP_W - 4, _expandedPos.X));
                int y = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - EXP_H - 4, _expandedPos.Y));
                Location = new Point(x, y);
            }
            RenderLayered();
        }

        private void ToggleEnabled()
        {
            _hook.Enabled = !_hook.Enabled;
            _hook.ResetBuffer();
            RefreshVisuals();
        }

        private static bool IsStartupEnabled()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RUN_KEY, false))
                {
                    return key != null && key.GetValue(APP_NAME) != null;
                }
            }
            catch { return false; }
        }

        private void ToggleStartup()
        {
            try
            {
                bool enable = !IsStartupEnabled();
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RUN_KEY, true))
                {
                    if (key != null)
                    {
                        if (enable) key.SetValue(APP_NAME, "\"" + Application.ExecutablePath + "\"");
                        else key.DeleteValue(APP_NAME, false);
                    }
                }
                _miStartup.Checked = enable;
            }
            catch { }
        }

        private void ToggleMode()
        {
            _hook.Mode = (_hook.Mode == OutputMode.Unicode) ? OutputMode.FmAbhaya : OutputMode.Unicode;
            _hook.ResetBuffer();
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            _miToggle.Text = (_hook.Enabled ? "Disable Sinhala" : "Enable Sinhala") + "  (Ctrl+Shift+S)";
            _miMode.Text = "Mode: " + (_hook.Mode == OutputMode.Unicode ? "Unicode" : "FM Abhaya") + "  (Ctrl+Shift+U)";
            _trayIcon.Text = "NovaType (" + (_hook.Enabled ? "ON" : "OFF") + " · " + (_hook.Mode == OutputMode.Unicode ? "UNI" : "FM") + ")";
            var old = _trayIcon.Icon;
            _trayIcon.Icon = CreateTrayIcon(_hook.Enabled);
            if (old != null) old.Dispose();
            RenderLayered();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragMoved = false;
            _dragStartScreen = Cursor.Position;
            _dragStartForm = Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Point cur = Cursor.Position;
                int dx = cur.X - _dragStartScreen.X;
                int dy = cur.Y - _dragStartScreen.Y;
                if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3) _dragMoved = true;
                if (_dragMoved)
                {
                    Location = new Point(_dragStartForm.X + dx, _dragStartForm.Y + dy);
                    if (!_isMinimizedTab) _expandedPos = Location;
                    RenderLayered();
                }
                return;
            }

            int hz = -1;
            if (!_isMinimizedTab)
            {
                if (_rcToggle.Contains(e.Location)) hz = 0;
                else if (_rcMode.Contains(e.Location)) hz = 1;
                else if (_rcMin.Contains(e.Location)) hz = 2;
                else if (_rcClose.Contains(e.Location)) hz = 3;
            }
            if (hz != _hoverZone)
            {
                _hoverZone = hz;
                Cursor = (hz >= 0 || _isMinimizedTab) ? Cursors.Hand : Cursors.SizeAll;
                RenderLayered();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right)
            {
                _trayIcon.ContextMenuStrip.Show(Cursor.Position);
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            bool wasDrag = _dragMoved;
            _dragging = false;
            _dragMoved = false;
            if (wasDrag) return;

            if (_isMinimizedTab)
            {
                _isMinimizedTab = false;
                ApplyModeSize();
                return;
            }

            if (_rcToggle.Contains(e.Location)) ToggleEnabled();
            else if (_rcMode.Contains(e.Location)) ToggleMode();
            else if (_rcMin.Contains(e.Location)) { _isMinimizedTab = true; ApplyModeSize(); }
            else if (_rcClose.Contains(e.Location)) Hide();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverZone != -1)
            {
                _hoverZone = -1;
                RenderLayered();
            }
        }

        private void RenderLayered()
        {
            if (!IsHandleCreated) return;
            using (var bmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);

                    Rectangle body = new Rectangle(PAD, PAD, Width - PAD * 2 - 1, Height - PAD * 2 - 1);
                    int radius = body.Height / 2;

                    // Soft ambient outer shadow
                    for (int s = 3; s >= 1; s--)
                    {
                        Rectangle sr = new Rectangle(body.X - s + 1, body.Y - s + 2, body.Width + s * 2 - 2, body.Height + s * 2 - 2);
                        using (var sp = CreateRoundedRect(sr, radius + s))
                        using (var sb = new SolidBrush(Color.FromArgb(24 - s * 5, 0, 0, 0)))
                            g.FillPath(sb, sp);
                    }

                    // Sleek Obsidian Gradient Fill (#0f172a -> #090e1a)
                    using (var bp = CreateRoundedRect(body, radius))
                    using (var lgb = new LinearGradientBrush(body, Color.FromArgb(246, 17, 25, 42), Color.FromArgb(246, 10, 15, 28), 90f))
                    {
                        g.FillPath(lgb, bp);

                        // Subtle inner top sheen
                        Rectangle shine = new Rectangle(body.X + 1, body.Y + 1, body.Width - 2, body.Height / 2);
                        using (var sp2 = CreateRoundedRect(shine, radius - 1))
                        using (var sb2 = new LinearGradientBrush(shine, Color.FromArgb(22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                            g.FillPath(sb2, sp2);

                        // Razor crisp hairline border
                        Color bCol = _hook.Enabled ? Color.FromArgb(170, 16, 185, 129) : Color.FromArgb(120, 148, 163, 184);
                        using (var pen = new Pen(bCol, 1.0f))
                            g.DrawPath(pen, bp);
                    }

                    if (_isMinimizedTab)
                    {
                        Color dotCol = _hook.Enabled ? Color.FromArgb(16, 185, 129) : Color.FromArgb(148, 163, 184);
                        if (_hook.Enabled)
                        {
                            using (var glow = new SolidBrush(Color.FromArgb(70, 16, 185, 129)))
                                g.FillEllipse(glow, body.X + 7, body.Y + 9, 12, 12);
                        }
                        using (var db = new SolidBrush(dotCol))
                            g.FillEllipse(db, body.X + 9.5f, body.Y + 11.5f, 7f, 7f);

                        using (var f = new Font("Nirmala UI", 9.5f, FontStyle.Bold))
                        using (var tb = new SolidBrush(Color.FromArgb(248, 250, 252)))
                        {
                            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                            g.DrawString("සිං", f, tb, new RectangleF(body.X + 18, body.Y, body.Width - 22, body.Height), sf);
                        }
                    }
                    else
                    {
                        // 6-dot minimalist grip handle
                        using (var gb = new SolidBrush(Color.FromArgb(90, 148, 163, 184)))
                        {
                            for (int row = 0; row < 3; row++)
                                for (int col = 0; col < 2; col++)
                                    g.FillEllipse(gb, 16 + col * 4, 15 + row * 5, 2.2f, 2.2f);
                        }

                        // Status dot with subtle glow when active
                        Color statusCol = _hook.Enabled ? Color.FromArgb(16, 185, 129) : Color.FromArgb(100, 116, 139);
                        if (_hook.Enabled)
                        {
                            using (var glow = new SolidBrush(Color.FromArgb(65, 16, 185, 129)))
                                g.FillEllipse(glow, 26, 15, 14, 14);
                        }
                        using (var sb = new SolidBrush(statusCol))
                            g.FillEllipse(sb, 29.5f, 18.5f, 7f, 7f);

                        // Brand Title: NovaType
                        using (var fBrand = new Font("Segoe UI", 9.0f, FontStyle.Bold))
                        using (var tb = new SolidBrush(Color.FromArgb(248, 250, 252)))
                        {
                            var sf = new StringFormat { LineAlignment = StringAlignment.Center };
                            g.DrawString("NovaType", fBrand, tb, new RectangleF(41, body.Y, 64, body.Height), sf);
                        }

                        // Hairline divider left
                        using (var dv = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
                        {
                            g.DrawLine(dv, 106, 14, 106, 30);
                            g.DrawLine(dv, 246, 14, 246, 30);
                        }

                        // ON / OFF Pill
                        Color togTop = _hook.Enabled
                            ? (_hoverZone == 0 ? Color.FromArgb(16, 185, 129) : Color.FromArgb(5, 150, 105))
                            : (_hoverZone == 0 ? Color.FromArgb(71, 85, 105) : Color.FromArgb(51, 65, 85));
                        Color togBot = _hook.Enabled ? Color.FromArgb(4, 120, 87) : Color.FromArgb(30, 41, 59);
                        DrawGradientPill(g, _rcToggle, togTop, togBot, _hook.Enabled ? "ON" : "OFF", 7.8f);

                        // UNICODE / FM ABH Pill (Navy Cobalt)
                        Color mTop = _hoverZone == 1 ? Color.FromArgb(37, 99, 235) : Color.FromArgb(29, 78, 216);
                        Color mBot = Color.FromArgb(11, 61, 145);
                        DrawGradientPill(g, _rcMode, mTop, mBot, _hook.Mode == OutputMode.Unicode ? "UNICODE" : "FM ABH", 7.0f);

                        // Crisp Vector Minimize Icon (—)
                        DrawVectorBtnBg(g, _rcMin, _hoverZone == 2);
                        using (var pen = new Pen(_hoverZone == 2 ? Color.White : Color.FromArgb(203, 213, 225), 1.6f))
                        {
                            pen.StartCap = LineCap.Round;
                            pen.EndCap = LineCap.Round;
                            g.DrawLine(pen, _rcMin.X + 6, _rcMin.Y + 12, _rcMin.Right - 6, _rcMin.Y + 12);
                        }

                        // Crisp Vector Close Icon (×)
                        DrawVectorBtnBg(g, _rcClose, _hoverZone == 3);
                        using (var pen = new Pen(_hoverZone == 3 ? Color.White : Color.FromArgb(203, 213, 225), 1.5f))
                        {
                            pen.StartCap = LineCap.Round;
                            pen.EndCap = LineCap.Round;
                            g.DrawLine(pen, _rcClose.X + 7, _rcClose.Y + 8, _rcClose.Right - 7, _rcClose.Bottom - 8);
                            g.DrawLine(pen, _rcClose.Right - 7, _rcClose.Y + 8, _rcClose.X + 7, _rcClose.Bottom - 8);
                        }
                    }
                }

                // Push 32bpp ARGB bitmap straight to DWM via UpdateLayeredWindow
                IntPtr screenDc = GetDC(IntPtr.Zero);
                IntPtr memDc = CreateCompatibleDC(screenDc);
                IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                IntPtr oldBitmap = SelectObject(memDc, hBitmap);
                try
                {
                    POINT ptDst = new POINT(Location.X, Location.Y);
                    SIZE size = new SIZE(Width, Height);
                    POINT ptSrc = new POINT(0, 0);
                    BLENDFUNCTION blend = new BLENDFUNCTION
                    {
                        BlendOp = AC_SRC_OVER,
                        BlendFlags = 0,
                        SourceConstantAlpha = 255,
                        AlphaFormat = AC_SRC_ALPHA
                    };
                    UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, memDc, ref ptSrc, 0, ref blend, ULW_ALPHA);
                }
                finally
                {
                    SelectObject(memDc, oldBitmap);
                    DeleteObject(hBitmap);
                    DeleteDC(memDc);
                    ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        private static void DrawGradientPill(Graphics g, Rectangle rc, Color cTop, Color cBot, string text, float fontSize)
        {
            using (var p = CreateRoundedRect(rc, rc.Height / 2))
            using (var br = new LinearGradientBrush(rc, cTop, cBot, 90f))
            using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 0.8f))
            using (var f = new Font("Segoe UI", fontSize, FontStyle.Bold))
            using (var tb = new SolidBrush(Color.White))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(text, f, tb, new RectangleF(rc.X, rc.Y + 0.5f, rc.Width, rc.Height), sf);
            }
        }

        private static void DrawVectorBtnBg(Graphics g, Rectangle rc, bool hover)
        {
            if (!hover) return;
            using (var p = CreateRoundedRect(rc, 6))
            using (var hb = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                g.FillPath(hb, p);
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Icon CreateTrayIcon(bool active)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                using (var br = new SolidBrush(active ? Color.FromArgb(5, 150, 105) : Color.FromArgb(11, 61, 145)))
                    g.FillEllipse(br, 1, 1, 30, 30);
                using (var f = new Font("Nirmala UI", 12f, FontStyle.Bold))
                using (var tb = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("සිං", f, tb, new RectangleF(0, 0, 32, 32), sf);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_hook != null) _hook.Dispose();
                if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            }
            base.Dispose(disposing);
        }

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--test")
            {
                string[] samples = {
                    "e", "ee", "E", "e\\", "eka", "eeka", "me", "mee", "thee", "gee", "kee", "dee", "wee", "nee", "see",
                    "i", "ii", "I", "kii", "gii", "u", "uu", "U", "duu", "muu",
                    "o", "oo", "O", "o\\", "kooma", "ko", "koo",
                    "a", "aa", "ae", "aae", "aee", "na", "naa", "nae", "naee", "nathi", "bae", "baee",
                    "ai", "au", "x", "lxka", "ganga", "sinhala", "ayubowan", "kohomada", "prashna", "kriya", "sri"
                };
                foreach (var w in samples)
                {
                    Console.WriteLine(w.PadRight(10) + " => UNI: " + SinglishEngine.Convert(w, OutputMode.Unicode) + " | FM: " + SinglishEngine.Convert(w, OutputMode.FmAbhaya));
                }
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "NovaType_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new NovaTypeForm());
            }
        }
    }
}
