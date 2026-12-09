using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// Programmatically renders the exact same blue squircle stopwatch icon as macOS make_icon.swift.
/// Encodes <=128px frames as 32-bit BGRA DIB (full GDI/Win32/.NET compatibility) and 256px as PNG.
/// </summary>
public static class MakeIcon
{
    public static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "GongkaoTimer.ico";
        int[] sizes = new[] { 16, 32, 48, 64, 128, 256 };
        var frames = new List<byte[]>();

        for (int i = 0; i < sizes.Length; i++)
        {
            int sz = sizes[i];
            using (var bmp = RenderBitmap(sz))
            {
                if (sz >= 256)
                    frames.Add(EncodePng(bmp));
                else
                    frames.Add(EncodeDib32(bmp));
            }
        }

        WriteIco(outPath, sizes, frames);
        Console.WriteLine("Generated icon at " + outPath);
    }

    private static Bitmap RenderBitmap(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            float s = size;
            float pad = s * 0.08f;
            var rect = new RectangleF(pad, pad, s - pad * 2f, s - pad * 2f);
            float corner = rect.Width * 0.225f;

            // 1. Rounded squircle background with blue gradient
            using (var bgPath = CreateRoundedRect(rect, corner))
            using (var grad = new LinearGradientBrush(
                new PointF(rect.Left, rect.Bottom),
                new PointF(rect.Right, rect.Top),
                Color.FromArgb(255, 31, 92, 219),
                Color.FromArgb(255, 61, 158, 245)))
            {
                g.FillPath(grad, bgPath);

                using (var borderPen = new Pen(Color.FromArgb(56, 255, 255, 255), Math.Max(1f, s * 0.014f)))
                {
                    g.DrawPath(borderPen, bgPath);
                }
            }

            float cx = s * 0.5f;
            float cy = s * 0.535f;
            float radius = s * 0.27f;

            // 2. Top crown button & stem
            float crownW = s * 0.13f;
            float crownH = s * 0.048f;
            var crownRect = new RectangleF(cx - crownW / 2f, cy - radius - s * 0.055f - crownH, crownW, crownH);
            using (var crownPath = CreateRoundedRect(crownRect, crownH * 0.45f))
            {
                g.FillPath(Brushes.White, crownPath);
            }

            float stemW = s * 0.045f;
            var stemRect = new RectangleF(cx - stemW / 2f, cy - radius - s * 0.015f - s * 0.045f, stemW, s * 0.045f);
            g.FillRectangle(Brushes.White, stemRect);

            // 3. Outer white stopwatch ring
            using (var ringPen = new Pen(Color.White, Math.Max(1.6f, s * 0.058f)))
            {
                g.DrawEllipse(ringPen, cx - radius, cy - radius, radius * 2f, radius * 2f);
            }

            // 4. Inner warm gold progress arc
            float innerR = radius * 0.72f;
            using (var arcPen = new Pen(Color.FromArgb(255, 252, 204, 64), Math.Max(1.3f, s * 0.042f)))
            {
                arcPen.StartCap = LineCap.Round;
                arcPen.EndCap = LineCap.Round;
                g.DrawArc(arcPen, cx - innerR, cy - innerR, innerR * 2f, innerR * 2f, -90f, 117f);
            }

            // 5. Clock hand pointing up-right + center dot
            using (var handPen = new Pen(Color.White, Math.Max(1.3f, s * 0.045f)))
            {
                handPen.StartCap = LineCap.Round;
                handPen.EndCap = LineCap.Round;
                g.DrawLine(handPen, cx, cy, cx + radius * 0.44f, cy - radius * 0.42f);
            }

            float dotR = s * 0.042f;
            g.FillEllipse(Brushes.White, cx - dotR, cy - dotR, dotR * 2f, dotR * 2f);
        }
        return bmp;
    }

    private static byte[] EncodePng(Bitmap bmp)
    {
        using (var ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
    }

    private static byte[] EncodeDib32(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        int xorStride = w * 4;
        int andStride = ((w + 31) / 32) * 4;
        int xorSize = xorStride * h;
        int andSize = andStride * h;

        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] pixels = new byte[Math.Abs(data.Stride) * h];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        int srcStride = Math.Abs(data.Stride);
        bmp.UnlockBits(data);

        using (var ms = new MemoryStream(40 + xorSize + andSize))
        using (var bw = new BinaryWriter(ms))
        {
            // BITMAPINFOHEADER (40 bytes)
            bw.Write(40);             // biSize
            bw.Write(w);              // biWidth
            bw.Write(h * 2);          // biHeight (XOR + AND)
            bw.Write((short)1);       // biPlanes
            bw.Write((short)32);      // biBitCount
            bw.Write(0);              // biCompression (BI_RGB)
            bw.Write(xorSize + andSize);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);
            bw.Write(0);

            // XOR bitmap bottom-up BGRA
            for (int y = h - 1; y >= 0; y--)
            {
                bw.Write(pixels, y * srcStride, xorStride);
            }

            // AND mask (all 0 since alpha channel handles transparency)
            bw.Write(new byte[andSize]);

            return ms.ToArray();
        }
    }

    private static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void WriteIco(string path, int[] sizes, List<byte[]> frames)
    {
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);

            int offset = 6 + sizes.Length * 16;
            for (int i = 0; i < sizes.Length; i++)
            {
                byte dim = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
                bw.Write(dim);
                bw.Write(dim);
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(frames[i].Length);
                bw.Write(offset);
                offset += frames[i].Length;
            }

            for (int i = 0; i < frames.Count; i++)
            {
                bw.Write(frames[i]);
            }
        }
    }
}
