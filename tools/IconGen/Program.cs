using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace IconGen;

/// <summary>
/// Generates the x-apk-viewer application icon: a Windows 10 accent-blue rounded
/// tile with a white isometric package glyph. Outputs a multi-resolution .ico
/// (PNG-compressed frames) and PNG previews.
/// </summary>
internal static class Program
{
    private static readonly int[] IconSizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

    private static void Main(string[] args)
    {
        string icoPath = args.Length > 0 ? args[0] : "app.ico";
        string previewPath = args.Length > 1 ? args[1] : "app-preview.png";

        using Bitmap master = Render(1024);
        var frames = new List<(int Size, byte[] Png)>();

        foreach (int size in IconSizes)
        {
            using Bitmap scaled = new(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(master, new Rectangle(0, 0, size, size));
            }

            using var ms = new MemoryStream();
            scaled.Save(ms, ImageFormat.Png);
            frames.Add((size, ms.ToArray()));
        }

        WriteIco(icoPath, frames);

        using Bitmap preview = Render(512);
        preview.Save(previewPath, ImageFormat.Png);

        Console.WriteLine($"ico: {Path.GetFullPath(icoPath)} ({new FileInfo(icoPath).Length} bytes)");
        Console.WriteLine($"png: {Path.GetFullPath(previewPath)}");
    }

    private static Bitmap Render(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        float s = size;

        // Rounded tile with the Windows 10 accent blue.
        float radius = s * 0.20f;
        using (var tile = RoundedRect(new RectangleF(0, 0, s, s), radius))
        using (var brush = new LinearGradientBrush(
                   new PointF(0, 0), new PointF(0, s),
                   Color.FromArgb(255, 16, 137, 232),
                   Color.FromArgb(255, 0, 90, 158)))
        {
            g.FillPath(brush, tile);
        }

        // One-pixel light rim keeps the tile readable on dark backgrounds.
        if (size >= 32)
        {
            using var rim = RoundedRect(new RectangleF(0.5f, 0.5f, s - 1f, s - 1f), radius - 0.5f);
            using var rimPen = new Pen(Color.FromArgb(60, 255, 255, 255), Math.Max(1f, s * 0.004f));
            g.DrawPath(rimPen, rim);
        }

        // Isometric package glyph.
        PointF pTop = new(0.50f * s, 0.245f * s);
        PointF pRight = new(0.775f * s, 0.375f * s);
        PointF pBottom = new(0.50f * s, 0.505f * s);
        PointF pLeft = new(0.225f * s, 0.375f * s);
        PointF pLeftDown = new(0.225f * s, 0.655f * s);
        PointF pBottomDown = new(0.50f * s, 0.785f * s);
        PointF pRightDown = new(0.775f * s, 0.655f * s);

        using (var leftFace = new GraphicsPath())
        using (var rightFace = new GraphicsPath())
        using (var topFace = new GraphicsPath())
        {
            leftFace.AddPolygon(new[] { pLeft, pBottom, pBottomDown, pLeftDown });
            rightFace.AddPolygon(new[] { pBottom, pRight, pRightDown, pBottomDown });
            topFace.AddPolygon(new[] { pTop, pRight, pBottom, pLeft });

            g.FillPath(new SolidBrush(Color.FromArgb(235, 255, 255, 255)), leftFace);
            g.FillPath(new SolidBrush(Color.FromArgb(178, 255, 255, 255)), rightFace);
            g.FillPath(new SolidBrush(Color.FromArgb(255, 255, 255, 255)), topFace);
        }

        // Seam on the front-left face, a subtle hint of a wrapped package.
        if (size >= 24)
        {
            PointF seamA = new(0.3625f * s, 0.44f * s);
            PointF seamB = new(0.3625f * s, 0.72f * s);
            using var seamPen = new Pen(Color.FromArgb(70, 0, 90, 158), Math.Max(1f, s * 0.018f));
            g.DrawLine(seamPen, seamA, seamB);
        }

        return bmp;
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void WriteIco(string path, List<(int Size, byte[] Png)> frames)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var w = new BinaryWriter(fs);

        w.Write((ushort)0);              // reserved
        w.Write((ushort)1);              // type: icon
        w.Write((ushort)frames.Count);   // image count

        int offset = 6 + frames.Count * 16;
        foreach ((int size, byte[] png) in frames)
        {
            w.Write((byte)(size >= 256 ? 0 : size)); // width (0 means 256)
            w.Write((byte)(size >= 256 ? 0 : size)); // height
            w.Write((byte)0);                        // palette count
            w.Write((byte)0);                        // reserved
            w.Write((ushort)1);                      // color planes
            w.Write((ushort)32);                     // bits per pixel
            w.Write(png.Length);
            w.Write(offset);
            offset += png.Length;
        }

        foreach ((_, byte[] png) in frames)
        {
            w.Write(png);
        }
    }
}
