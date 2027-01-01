using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NovaTypeInstaller
{
    public class InstallerForm : Form
    {
        private const int W = 680;
        private const int H = 420;
        private const int LEFT_W = 240;

        // Custom window drag
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        // Windows 11 rounded corners + shadow
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        // Executive Palette (90-8-2 discipline: Deep Navy Sidebar + Pure White Right Panel)
        private static readonly Color NavyTop = Color.FromArgb(4, 13, 33);       // #040d21
        private static readonly Color NavyMid = Color.FromArgb(8, 28, 66);       // #081c42
        private static readonly Color NavyBot = Color.FromArgb(11, 61, 145);     // #0b3d91
        private static readonly Color Accent = Color.FromArgb(11, 61, 145);      // #0b3d91
        private static readonly Color AccentHover = Color.FromArgb(29, 78, 216); // #1d4ed8
        private static readonly Color Emerald = Color.FromArgb(16, 185, 129);    // #10b981
        private static readonly Color EmeraldDark = Color.FromArgb(5, 150, 105); // #059669
        private static readonly Color EmeraldBg = Color.FromArgb(236, 253, 245); // #ecfdf5

        private static readonly Color Surface = Color.FromArgb(255, 255, 255);   // #ffffff
        private static readonly Color Well = Color.FromArgb(248, 250, 252);      // #f8fafc
        private static readonly Color WellHover = Color.FromArgb(241, 245, 249); // #f1f5f9
        private static readonly Color Border = Color.FromArgb(226, 232, 240);    // #e2e8f0
        private static readonly Color BorderStrong = Color.FromArgb(203, 213, 225); // #cbd5e1
        private static readonly Color Ink = Color.FromArgb(15, 23, 42);          // #0f172a
        private static readonly Color InkBody = Color.FromArgb(51, 65, 85);      // #334155
        private static readonly Color InkMuted = Color.FromArgb(100, 116, 139);  // #64748b

        private enum Stage { Config, Installing, Done }
        private Stage _stage = Stage.Config;

        private string _installDir;
        private bool _optDesktop = true;
        private bool _optStartup = true;
        private bool _optStartMenu = true;
        private int _progress = 0;
        private int _targetProgress = 0;
        private string _statusText = "Preparing installation...";
        private string _errorText = null;
        private int _hoverId = -1; // 1=min, 2=close, 3=browse, 4=chkDesk, 5=chkStart, 6=chkMenu, 7=primary, 8=secondary

        // Hitboxes (Right panel x = 240..680, content padding = 32px -> x = 272..648, w = 376)
        private readonly Rectangle _rcMin = new Rectangle(608, 12, 28, 26);
        private readonly Rectangle _rcClose = new Rectangle(640, 12, 28, 26);

        private readonly Rectangle _rcPathBox = new Rectangle(272, 132, 290, 36);
        private readonly Rectangle _rcBrowse = new Rectangle(570, 132, 78, 36);

        private readonly Rectangle _rcChkDesk = new Rectangle(272, 200, 376, 36);
        private readonly Rectangle _rcChkStart = new Rectangle(272, 240, 376, 36);
        private readonly Rectangle _rcChkMenu = new Rectangle(272, 280, 376, 36);

        private readonly Rectangle _rcPrimary = new Rectangle(478, 360, 170, 38);
        private readonly Rectangle _rcDoneLaunch = new Rectangle(486, 360, 162, 38);
        private readonly Rectangle _rcDoneClose = new Rectangle(388, 360, 88, 38);

        private System.Windows.Forms.Timer _animTimer;

        public InstallerForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            DoubleBuffered = true;
            Text = "NovaType Setup";
            BackColor = Surface;

            _installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "NovaType");

            // Use the PE-embedded icon safely (avoids GDI+ PNG-ICO static noise bug)
            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += (s, e) =>
            {
                if (_progress < _targetProgress)
                {
                    _progress = Math.Min(_targetProgress, _progress + 3);
                    Invalidate();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int val = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref val, sizeof(int));
            }
            catch
            {
                using (var p = RoundRect(new Rectangle(0, 0, Width, Height), 12))
                    Region = new Region(p);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (HitTest(e.Location) == -1)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTest(e.Location);
            if (h != _hoverId)
            {
                _hoverId = h;
                Cursor = (h >= 1) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverId != -1)
            {
                _hoverId = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);

            if (h == 1) { WindowState = FormWindowState.Minimized; return; }
            if (h == 2) { Application.Exit(); return; }

            if (_stage == Stage.Config)
            {
                if (h == 3)
                {
                    using (var fbd = new FolderBrowserDialog
                    {
                        Description = "Select install location for NovaType",
                        SelectedPath = _installDir
                    })
                    {
                        if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                        {
                            _installDir = fbd.SelectedPath;
                            if (!_installDir.EndsWith("NovaType", StringComparison.OrdinalIgnoreCase))
                                _installDir = Path.Combine(_installDir, "NovaType");
                            Invalidate();
                        }
                    }
                }
                else if (h == 4) { _optDesktop = !_optDesktop; Invalidate(); }
                else if (h == 5) { _optStartup = !_optStartup; Invalidate(); }
                else if (h == 6) { _optStartMenu = !_optStartMenu; Invalidate(); }
                else if (h == 7) { StartInstall(); }
            }
            else if (_stage == Stage.Done)
            {
                if (h == 7)
                {
                    try
                    {
                        string exe = Path.Combine(_installDir, "NovaType.exe");
                        if (File.Exists(exe))
                            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = _installDir, UseShellExecute = true });
                    }
                    catch { }
                    Application.Exit();
                }
                else if (h == 8)
                {
                    Application.Exit();
                }
            }
        }

        private int HitTest(Point pt)
        {
            if (_rcMin.Contains(pt)) return 1;
            if (_rcClose.Contains(pt)) return 2;
            if (_stage == Stage.Config)
            {
                if (_rcBrowse.Contains(pt)) return 3;
                if (_rcChkDesk.Contains(pt)) return 4;
                if (_rcChkStart.Contains(pt)) return 5;
                if (_rcChkMenu.Contains(pt)) return 6;
                if (_rcPrimary.Contains(pt)) return 7;
            }
            else if (_stage == Stage.Done)
            {
                if (_rcDoneLaunch.Contains(pt)) return 7;
                if (_rcDoneClose.Contains(pt)) return 8;
            }
            return -1;
        }

        private void StartInstall()
        {
            _stage = Stage.Installing;
            _progress = 6;
            _targetProgress = 18;
            _statusText = "Checking running instances...";
            _errorText = null;
            _animTimer.Start();
            Invalidate();

            Task.Run(() =>
            {
                try
                {
                    foreach (var proc in Process.GetProcessesByName("NovaType"))
                    {
                        try { proc.Kill(); proc.WaitForExit(1500); } catch { }
                    }
                    System.Threading.Thread.Sleep(260);

                    UpdateStatus(44, "Extracting NovaType engine files...");
                    Directory.CreateDirectory(_installDir);
                    string targetExe = Path.Combine(_installDir, Removal.App);
                    string targetIco = Path.Combine(_installDir, Removal.Icon);
                    string selfCopy = Path.Combine(_installDir, Removal.Uninstaller);

                    ExtractResource("NovaType.exe", targetExe);
                    ExtractResource("novatype.ico", targetIco);
                    try
                    {
                        string currentExe = Application.ExecutablePath;
                        if (!string.Equals(currentExe, selfCopy, StringComparison.OrdinalIgnoreCase))
                            File.Copy(currentExe, selfCopy, true);
                    }
                    catch { }
                    System.Threading.Thread.Sleep(240);

                    UpdateStatus(72, "Creating selected shortcuts...");
                    if (_optDesktop)
                    {
                        string desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NovaType.lnk");
                        CreateShortcut(desk, targetExe, _installDir, targetIco, "NovaType — Fast Offline Sinhala Singlish (Ctrl+Shift+S)");
                    }
                    if (_optStartMenu)
                    {
                        string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NovaType.lnk");
                        CreateShortcut(sm, targetExe, _installDir, targetIco, "NovaType — Fast Offline Sinhala Singlish (Ctrl+Shift+S)");
                    }
                    System.Threading.Thread.Sleep(200);

                    UpdateStatus(90, "Registering startup & uninstall info...");
                    using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (runKey != null)
                        {
                            if (_optStartup) runKey.SetValue("NovaType", "\"" + targetExe + "\"");
                            else runKey.DeleteValue("NovaType", false);
                        }
                    }

                    using (var unKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NovaType"))
                    {
                        if (unKey != null)
                        {
                            unKey.SetValue("DisplayName", "NovaType");
                            unKey.SetValue("DisplayVersion", "2.0.2");
                            unKey.SetValue("Publisher", "Novagen");
                            unKey.SetValue("DisplayIcon", targetIco);
                            unKey.SetValue("InstallLocation", _installDir);
                            unKey.SetValue("UninstallString", "\"" + selfCopy + "\" --uninstall");
                            unKey.SetValue("QuietUninstallString", "\"" + selfCopy + "\" --uninstall --quiet");
                            unKey.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                            unKey.SetValue("EstimatedSize", 200, RegistryValueKind.DWord);
                            unKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                            unKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        }
                    }
                    System.Threading.Thread.Sleep(220);

                    UpdateStatus(100, "Installation complete.");
                    System.Threading.Thread.Sleep(350);

                    BeginInvoke(new Action(() =>
                    {
                        _progress = 100;
                        _stage = Stage.Done;
                        _animTimer.Stop();
                        Invalidate();
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        _errorText = ex.Message;
                        _statusText = "Install failed: " + ex.Message;
                        _animTimer.Stop();
                        Invalidate();
                    }));
                }
            });
        }

        private void UpdateStatus(int targetPct, string msg)
        {
            BeginInvoke(new Action(() =>
            {
                _targetProgress = targetPct;
                _statusText = msg;
                Invalidate();
            }));
        }

        private static void ExtractResource(string name, string destPath)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("Missing embedded resource: " + name);
                using (var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write))
                    s.CopyTo(fs);
            }
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string workDir, string iconPath, string desc)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(t);
            dynamic sc = shell.CreateShortcut(lnkPath);
            sc.TargetPath = targetPath;
            sc.WorkingDirectory = workDir;
            sc.IconLocation = iconPath;
            sc.Description = desc;
            sc.Save();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // --- LEFT SIDEBAR (Deep Executive Navy Gradient) ---
            Rectangle leftRect = new Rectangle(0, 0, LEFT_W, H);
            using (var lgb = new LinearGradientBrush(leftRect, NavyTop, NavyBot, 120f))
            {
                var cb = new ColorBlend
                {
                    Colors = new[] { NavyTop, NavyMid, NavyBot },
                    Positions = new[] { 0f, 0.58f, 1f }
                };
                lgb.InterpolationColors = cb;
                g.FillRectangle(lgb, leftRect);
            }

            // Soft subtle ambient light behind the vector brand icon (NO harsh grid lines)
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(20, 12, 200, 175);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(48, 96, 165, 250);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 96, 165, 250) };
                    g.FillPath(pgb, gp);
                }
            }

            // --- RIGHT PANEL (Crisp Pure White) ---
            Rectangle rightRect = new Rectangle(LEFT_W, 0, W - LEFT_W, H);
            using (var wb = new SolidBrush(Surface))
                g.FillRectangle(wb, rightRect);

            // Crisp hairline border dividing left & right
            using (var div = new Pen(Color.FromArgb(30, 15, 23, 42), 1f))
                g.DrawLine(div, LEFT_W, 0, LEFT_W, H);

            // Crisp outer hairline border
            using (var ob = new Pen(BorderStrong, 1f))
                g.DrawRectangle(ob, 0, 0, W - 1, H - 1);

            // Draw Left Brand Content
            DrawLeftBrand(g);

            // Draw Window Controls on White Right Panel
            DrawWinBtn(g, _rcMin, _hoverId == 1, false);
            DrawWinBtn(g, _rcClose, _hoverId == 2, true);

            // Draw Active Stage
            if (_stage == Stage.Config)
                DrawConfigStage(g);
            else if (_stage == Stage.Installing)
                DrawInstallingStage(g);
            else
                DrawDoneStage(g);
        }

        private void DrawLeftBrand(Graphics g)
        {
            // Vector Brand Badge (crisp at every DPI — zero ICO decoding artifacts!)
            Rectangle badge = new Rectangle(84, 54, 72, 72);
            using (var shadow = RoundRect(new Rectangle(84, 58, 72, 72), 18))
            using (var sb = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillPath(sb, shadow);

            using (var bp = RoundRect(badge, 18))
            using (var bGrad = new LinearGradientBrush(badge, Color.FromArgb(20, 46, 102), Color.FromArgb(10, 24, 56), 135f))
            using (var bPen = new Pen(Color.FromArgb(95, 255, 255, 255), 1.2f))
            {
                g.FillPath(bGrad, bp);
                g.DrawPath(bPen, bp);
            }

            // Inner specular top highlight inside icon
            using (var hi = RoundRect(new Rectangle(86, 56, 68, 32), 16))
            using (var hb = new LinearGradientBrush(new Rectangle(86, 56, 68, 32), Color.FromArgb(40, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                g.FillPath(hb, hi);

            // Crisp Sinhala glyph "සිං" inside icon
            using (var fGlyph = new Font("Nirmala UI", 24f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("සිං", fGlyph, Brushes.White, new RectangleF(badge.X, badge.Y + 2, badge.Width, badge.Height), sf);
            }

            // Small glowing emerald live dot on top-right corner of badge
            using (var ring = new SolidBrush(NavyMid))
                g.FillEllipse(ring, 140, 50, 18, 18);
            using (var dot = new SolidBrush(Emerald))
                g.FillEllipse(dot, 143, 53, 12, 12);

            // Title & Tagline
            using (var fBrand = new Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fTag = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fVer = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString("NovaType", fBrand, Brushes.White, new RectangleF(16, 142, LEFT_W - 32, 30), sf);
                using (var sb = new SolidBrush(Color.FromArgb(191, 219, 254)))
                    g.DrawString("Sinhala Singlish Engine", fTag, sb, new RectangleF(16, 174, LEFT_W - 32, 20), sf);

                // Subtle hairline divider
                using (var sep = new Pen(Color.FromArgb(45, 255, 255, 255), 1f))
                    g.DrawLine(sep, 32, 212, LEFT_W - 32, 212);

                DrawFeatureRow(g, 32, 234, "100% Offline & Lightweight");
                DrawFeatureRow(g, 32, 264, "Unicode & FM Abhaya");
                DrawFeatureRow(g, 32, 294, "Global Hotkey  Ctrl+Shift+S");
                DrawFeatureRow(g, 32, 324, "Collapsible Edge Tab (සිං)");

                // Clean enterprise footer
                using (var sep = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
                    g.DrawLine(sep, 32, 368, LEFT_W - 32, 368);
                using (var fb = new SolidBrush(Color.FromArgb(148, 197, 255)))
                    g.DrawString("NOVAGEN  •  VERSION 2.0.2", fVer, fb, new RectangleF(16, 381, LEFT_W - 32, 20), sf);
            }
        }

        private void DrawFeatureRow(Graphics g, int x, int y, string text)
        {
            // Minimal emerald check circle
            using (var bg = new SolidBrush(Color.FromArgb(45, 16, 185, 129)))
                g.FillEllipse(bg, x, y + 2, 14, 14);
            using (var pen = new Pen(Color.FromArgb(110, 231, 183), 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[] { new Point(x + 4, y + 9), new Point(x + 6, y + 11), new Point(x + 10, y + 6) });
            }

            using (var f = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(Color.FromArgb(241, 245, 249)))
                g.DrawString(text, f, tb, x + 22, y);
        }

        private void DrawWinBtn(Graphics g, Rectangle rc, bool hover, bool isClose)
        {
            if (hover)
            {
                using (var p = RoundRect(rc, 6))
                using (var hb = new SolidBrush(isClose ? Color.FromArgb(254, 226, 226) : WellHover))
                    g.FillPath(hb, p);
            }
            Color stroke = hover ? (isClose ? Color.FromArgb(220, 38, 38) : Ink) : InkMuted;
            using (var pen = new Pen(stroke, 1.4f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (!isClose)
                    g.DrawLine(pen, rc.X + 9, rc.Y + 13, rc.Right - 9, rc.Y + 13);
                else
                {
                    g.DrawLine(pen, rc.X + 9, rc.Y + 8, rc.Right - 9, rc.Bottom - 8);
                    g.DrawLine(pen, rc.Right - 9, rc.Y + 8, rc.X + 9, rc.Bottom - 8);
                }
            }
        }

        private void DrawConfigStage(Graphics g)
        {
            using (var fH = new Font("Segoe UI", 21f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fLbl = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                using (var ib = new SolidBrush(Ink))
                    g.DrawString("Install NovaType", fH, ib, 272, 44);
                using (var sb = new SolidBrush(InkMuted))
                    g.DrawString("Configure installation options to continue.", fSub, sb, 272, 74);

                using (var lb = new SolidBrush(InkBody))
                    g.DrawString("INSTALL LOCATION", fLbl, lb, 272, 110);
            }

            // Single-line path input well (NEVER wraps onto 2 lines)
            using (var p = RoundRect(_rcPathBox, 7))
            using (var br = new SolidBrush(Well))
            using (var pen = new Pen(BorderStrong, 1f))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
            }
            using (var fP = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(InkBody))
            {
                var sf = new StringFormat
                {
                    LineAlignment = StringAlignment.Center,
                    FormatFlags = StringFormatFlags.NoWrap,
                    Trimming = StringTrimming.EllipsisPath
                };
                g.DrawString(_installDir, fP, tb,
                    new RectangleF(_rcPathBox.X + 10, _rcPathBox.Y, _rcPathBox.Width - 20, _rcPathBox.Height), sf);
            }

            // Outlined Browse button
            using (var p = RoundRect(_rcBrowse, 7))
            using (var br = new SolidBrush(_hoverId == 3 ? WellHover : Surface))
            using (var pen = new Pen(_hoverId == 3 ? Color.FromArgb(148, 163, 184) : BorderStrong, 1f))
            using (var f = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(Ink))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Browse...", f, tb, _rcBrowse, sf);
            }

            // Section label for options
            using (var fLbl = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var lb = new SolidBrush(InkBody))
                g.DrawString("OPTIONS", fLbl, lb, 272, 182);

            DrawCheckbox(g, _rcChkDesk, _optDesktop, _hoverId == 4, "Create a Desktop shortcut");
            DrawCheckbox(g, _rcChkStart, _optStartup, _hoverId == 5, "Run automatically when Windows starts");
            DrawCheckbox(g, _rcChkMenu, _optStartMenu, _hoverId == 6, "Add shortcut to Start Menu");

            // Crisp Bottom Footer Strip
            DrawFooterBar(g, "Version 2.0.2  •  < 1 MB disk space");

            // Solid Executive Navy CTA Button
            DrawSolidButton(g, _rcPrimary, _hoverId == 7 ? AccentHover : Accent, "Install NovaType", 12.5f);
        }

        private void DrawInstallingStage(Graphics g)
        {
            using (var fH = new Font("Segoe UI", 21f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fPct = new Font("Segoe UI", 28f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                using (var ib = new SolidBrush(Ink))
                    g.DrawString(_errorText == null ? "Installing NovaType..." : "Installation Error", fH, ib, 272, 92);
                using (var sb = new SolidBrush(_errorText == null ? InkMuted : Color.FromArgb(220, 38, 38)))
                    g.DrawString(_statusText, fSub, sb, new RectangleF(272, 124, 376, 40));

                using (var pb = new SolidBrush(Accent))
                    g.DrawString(_progress + "%", fPct, pb, 272, 180);
            }

            // Clean hairline progress bar
            Rectangle track = new Rectangle(272, 228, 376, 8);
            using (var tp = RoundRect(track, 4))
            using (var tb = new SolidBrush(Border))
                g.FillPath(tb, tp);

            int fw = Math.Max(8, (int)((track.Width * Math.Min(100, _progress)) / 100.0));
            Rectangle fill = new Rectangle(track.X, track.Y, fw, track.Height);
            using (var fp = RoundRect(fill, 4))
            using (var fb = new SolidBrush(Accent))
                g.FillPath(fb, fp);

            // Recessed info well
            Rectangle info = new Rectangle(272, 260, 376, 54);
            using (var ip = RoundRect(info, 8))
            using (var ib = new SolidBrush(Well))
            using (var pen = new Pen(Border, 1f))
            {
                g.FillPath(ib, ip);
                g.DrawPath(pen, ip);
            }
            using (var f = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(InkMuted))
            {
                var sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisPath };
                g.DrawString("Destination: " + _installDir, f, tb, new RectangleF(286, 260, 348, 54), sf);
            }

            DrawFooterBar(g, "Please wait while setup finishes...");
        }

        private void DrawDoneStage(Graphics g)
        {
            // Clean emerald check ring
            using (var br = new SolidBrush(EmeraldBg))
                g.FillEllipse(br, 272, 58, 52, 52);
            using (var br2 = new SolidBrush(EmeraldDark))
                g.FillEllipse(br2, 281, 67, 34, 34);
            using (var pen = new Pen(Color.White, 2.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[] { new Point(290, 84), new Point(296, 90), new Point(306, 78) });
            }

            using (var fH = new Font("Segoe UI", 21f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                using (var ib = new SolidBrush(Ink))
                    g.DrawString("NovaType is installed", fH, ib, 272, 126);
                using (var sb = new SolidBrush(InkMuted))
                    g.DrawString("Ready to use across all Windows applications.", fSub, sb, 272, 156);
            }

            // Shortcut reference card on crisp Well background
            Rectangle card = new Rectangle(272, 198, 376, 92);
            using (var cp = RoundRect(card, 8))
            using (var cb = new SolidBrush(Well))
            using (var pen = new Pen(Border, 1f))
            {
                g.FillPath(cb, cp);
                g.DrawPath(pen, cp);
            }

            DrawShortcutRow(g, 288, 214, "Ctrl + Shift + S", "Toggle Sinhala ON / OFF anywhere");
            using (var sep = new Pen(Border, 1f))
                g.DrawLine(sep, 288, 244, 632, 244);
            DrawShortcutRow(g, 288, 255, "Ctrl + Shift + U", "Switch Unicode / FM Abhaya");

            DrawFooterBar(g, "Setup complete.");

            // Secondary Close button
            using (var p = RoundRect(_rcDoneClose, 7))
            using (var br = new SolidBrush(_hoverId == 8 ? WellHover : Surface))
            using (var pen = new Pen(BorderStrong, 1f))
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(Ink))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Close", f, tb, _rcDoneClose, sf);
            }

            DrawSolidButton(g, _rcDoneLaunch, _hoverId == 7 ? AccentHover : Accent, "Launch NovaType", 12.5f);
        }

        private void DrawShortcutRow(Graphics g, int x, int y, string keys, string desc)
        {
            Rectangle pill = new Rectangle(x, y, 112, 22);
            using (var pp = RoundRect(pill, 5))
            using (var pb = new SolidBrush(Surface))
            using (var pen = new Pen(BorderStrong, 1f))
            {
                g.FillPath(pb, pp);
                g.DrawPath(pen, pp);
            }
            using (var fK = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var kb = new SolidBrush(Accent))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(keys, fK, kb, pill, sf);
            }
            using (var fD = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var db = new SolidBrush(InkBody))
            {
                var sf = new StringFormat { LineAlignment = StringAlignment.Center };
                g.DrawString(desc, fD, db, new RectangleF(x + 124, y, 220, 22), sf);
            }
        }

        private void DrawFooterBar(Graphics g, string meta)
        {
            using (var sep = new Pen(Border, 1f))
                g.DrawLine(sep, LEFT_W + 1, 344, W - 1, 344);
            using (var f = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var mb = new SolidBrush(InkMuted))
            {
                var sf = new StringFormat { LineAlignment = StringAlignment.Center };
                g.DrawString(meta, f, mb, new RectangleF(272, 360, 200, 38), sf);
            }
        }

        private void DrawCheckbox(Graphics g, Rectangle rc, bool checkedState, bool hover, string label)
        {
            if (hover)
            {
                using (var hp = RoundRect(rc, 6))
                using (var hb = new SolidBrush(Well))
                    g.FillPath(hb, hp);
            }

            Rectangle box = new Rectangle(rc.X + 8, rc.Y + 9, 18, 18);
            using (var bp = RoundRect(box, 5))
            {
                if (checkedState)
                {
                    using (var cb = new SolidBrush(Accent))
                        g.FillPath(cb, bp);
                    using (var pen = new Pen(Color.White, 2.0f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;
                        g.DrawLines(pen, new[]
                        {
                            new Point(box.X + 4, box.Y + 9),
                            new Point(box.X + 8, box.Y + 13),
                            new Point(box.X + 14, box.Y + 5)
                        });
                    }
                }
                else
                {
                    using (var cb = new SolidBrush(Surface))
                        g.FillPath(cb, bp);
                    using (var pen = new Pen(BorderStrong, 1.3f))
                        g.DrawPath(pen, bp);
                }
            }

            using (var f = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(checkedState ? Ink : InkBody))
            {
                var sf = new StringFormat { LineAlignment = StringAlignment.Center };
                g.DrawString(label, f, tb, new RectangleF(rc.X + 36, rc.Y, rc.Width - 42, rc.Height), sf);
            }
        }

        private static void DrawSolidButton(Graphics g, Rectangle rc, Color bg, string text, float fontSize)
        {
            using (var p = RoundRect(rc, 7))
            using (var br = new SolidBrush(bg))
            using (var f = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.FillPath(br, p);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(text, f, Brushes.White, rc, sf);
            }
        }

        private static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            int d = rad * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void RunUninstall(bool quiet)
        {
            if (!quiet && MessageBox.Show(
                "Remove NovaType and all shortcuts from your computer?",
                "Uninstall NovaType",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                // Resolve the real install location (supports custom Browse... folders)
                string dir = null;
                try
                {
                    using (var uk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NovaType", false))
                        if (uk != null) dir = uk.GetValue("InstallLocation") as string;
                }
                catch { }
                if (string.IsNullOrWhiteSpace(dir))
                {
                    string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                    dir = (!string.IsNullOrWhiteSpace(exeDir) && File.Exists(Path.Combine(exeDir, "NovaType.exe")))
                        ? exeDir
                        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "NovaType");
                }

                // 1. Stop any running NovaType instance
                foreach (var proc in Process.GetProcessesByName("NovaType"))
                    try { proc.Kill(); proc.WaitForExit(2000); } catch { }

                // 2. Remove NovaType's own files. This comes before the registry, so a failure can be tried again
                //    from Installed apps
                dir = Path.GetFullPath(dir);
                bool othersLeft = Removal.DeleteFiles(dir);

                // 3. Remove Desktop & Start Menu shortcuts
                string desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NovaType.lnk");
                string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NovaType.lnk");
                if (File.Exists(desk)) File.Delete(desk);
                if (File.Exists(sm)) File.Delete(sm);

                // 4. Remove Startup & Installed Apps registry entries
                using (var rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (rk != null) rk.DeleteValue("NovaType", false);
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NovaType", false);

                if (!quiet)
                    MessageBox.Show(
                        othersLeft
                            ? "NovaType has been uninstalled.\n\nThis folder also holds files that are not part of NovaType, so it was kept:\n" + dir
                            : "NovaType has been cleanly uninstalled.",
                        "NovaType", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // 5. Last, because this program stays open while the message is on screen
                Removal.DeleteUninstallerAfterExit(dir);
            }
            catch (Exception ex)
            {
                if (!quiet)
                    MessageBox.Show("Uninstall error: " + ex.Message, "NovaType", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--uninstall")
            {
                bool quiet = args.Length > 1 && args[1] == "--quiet";
                RunUninstall(quiet);
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm());
        }
    }
}
