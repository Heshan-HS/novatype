using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

public static class GenAssets
{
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

    private static Bitmap RenderIcon(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            int pad = Math.Max(1, size / 16);
            Rectangle rc = new Rectangle(pad, pad, size - pad * 2 - 1, size - pad * 2 - 1);
            int rad = Math.Max(3, size / 4);

            using (var path = RoundRect(rc, rad))
            using (var lgb = new LinearGradientBrush(rc, Color.FromArgb(11, 61, 145), Color.FromArgb(4, 13, 33), 135f))
            {
                g.FillPath(lgb, path);
                using (var pen = new Pen(Color.FromArgb(120, 96, 165, 250), Math.Max(1f, size / 32f)))
                    g.DrawPath(pen, path);
            }

            // Emerald live indicator dot (top right)
            if (size >= 24)
            {
                int dot = Math.Max(4, size / 6);
                int dx = rc.Right - dot - Math.Max(2, size / 12);
                int dy = rc.Top + Math.Max(2, size / 12);
                using (var db = new SolidBrush(Color.FromArgb(16, 185, 129)))
                    g.FillEllipse(db, dx, dy, dot, dot);
            }

            // Crisp Sinhala glyph "සිං"
            float fSize = size * 0.40f;
            using (var f = new Font("Nirmala UI", fSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var tb = new SolidBrush(Color.White))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("සිං", f, tb, new RectangleF(0, size * 0.04f, size, size), sf);
            }
        }
        return bmp;
    }

    private static void SaveIco(string outPath)
    {
        int[] sizes = { 16, 32, 48, 64, 256 };
        var pngs = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
        {
            using (var bmp = RenderIcon(sizes[i]))
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                pngs[i] = ms.ToArray();
            }
        }

        using (var fs = new FileStream(outPath, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0); // reserved
            bw.Write((ushort)1); // icon
            bw.Write((ushort)sizes.Length);

            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)pngs[i].Length);
                bw.Write((uint)offset);
                offset += pngs[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++)
                bw.Write(pngs[i]);
        }
    }

    private static void SaveWizardSide(string outPath)
    {
        // Inno Setup modern left banner: 164 x 314 24-bit BMP
        using (var bmp = new Bitmap(164, 314, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Rectangle full = new Rectangle(0, 0, 164, 314);
            using (var lgb = new LinearGradientBrush(full, Color.FromArgb(4, 13, 33), Color.FromArgb(11, 61, 145), 115f))
                g.FillRectangle(lgb, full);

            // Subtle architectural grid lines
            using (var gp = new Pen(Color.FromArgb(20, 255, 255, 255), 1f))
            {
                for (int y = 32; y < 314; y += 32) g.DrawLine(gp, 0, y, 164, y);
                for (int x = 32; x < 164; x += 32) g.DrawLine(gp, x, 0, x, 314);
            }

            // Right accent hairline
            using (var rp = new Pen(Color.FromArgb(120, 16, 185, 129), 2f))
                g.DrawLine(rp, 163, 0, 163, 314);

            // Icon centered near top
            using (var icon = RenderIcon(68))
                g.DrawImage(icon, (164 - 68) / 2, 54, 68, 68);

            // Title & tagline
            using (var fTitle = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fFoot = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var wb = new SolidBrush(Color.White))
            using (var sb = new SolidBrush(Color.FromArgb(203, 213, 225)))
            using (var eb = new SolidBrush(Color.FromArgb(52, 211, 153)))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("NovaType", fTitle, wb, new RectangleF(8, 136, 148, 26), sf);
                g.DrawString("Sinhala Singlish Engine\nUnicode & FM Abhaya\n100% Offline • Fast", fSub, sb, new RectangleF(8, 168, 148, 62), sf);
                g.DrawString("BY NOVAGEN", fFoot, eb, new RectangleF(8, 276, 148, 20), sf);
            }

            bmp.Save(outPath, ImageFormat.Bmp);
        }
    }

    private static void SaveWizardSmall(string outPath)
    {
        // Inno Setup top-right small icon: 55 x 55 BMP on white
        using (var bmp = new Bitmap(55, 55, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            using (var icon = RenderIcon(47))
                g.DrawImage(icon, 4, 4, 47, 47);
            bmp.Save(outPath, ImageFormat.Bmp);
        }
    }

    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        SaveIco(Path.Combine(dir, "novatype.ico"));
        SaveWizardSide(Path.Combine(dir, "wizard_side.bmp"));
        SaveWizardSmall(Path.Combine(dir, "wizard_small.bmp"));
        Console.WriteLine("ASSETS_GENERATED_OK");
    }
}
