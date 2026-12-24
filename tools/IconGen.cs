using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class IconGen
{
    [STAThread]
    private static void Main()
    {
        int size = 256;
        using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Rectangle r = new Rectangle(8, 8, 240, 240);
                using (GraphicsPath p = Round(r, 54))
                using (LinearGradientBrush b = new LinearGradientBrush(new Point(0, 0), new Point(256, 256), Color.FromArgb(33, 51, 70), Color.FromArgb(15, 25, 36)))
                {
                    g.FillPath(b, p);
                }
                using (GraphicsPath p = Round(new Rectangle(9, 9, 238, 238), 54))
                using (Pen pen = new Pen(Color.FromArgb(72, 98, 122), 3f))
                {
                    g.DrawPath(pen, p);
                }

                float x = 57f, y = 42f, s = 142f;
                using (GraphicsPath p = Shield(x, y, s))
                using (LinearGradientBrush b = new LinearGradientBrush(new PointF(x, y), new PointF(x + s, y + s), Color.FromArgb(250, 210, 110), Color.FromArgb(196, 140, 18)))
                {
                    g.FillPath(b, p);
                }
                using (GraphicsPath p = Shield(x, y, s))
                using (Pen pen = new Pen(Color.FromArgb(112, 78, 12), 5f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, p);
                }
                using (Pen cp = new Pen(Color.FromArgb(18, 30, 42), 16f))
                {
                    cp.StartCap = LineCap.Round;
                    cp.EndCap = LineCap.Round;
                    cp.LineJoin = LineJoin.Round;
                    g.DrawLines(cp, new PointF[]
                    {
                        new PointF(x + 0.27f * s, y + 0.50f * s),
                        new PointF(x + 0.44f * s, y + 0.67f * s),
                        new PointF(x + 0.74f * s, y + 0.34f * s)
                    });
                }
            }

            Directory.CreateDirectory("assets");
            bmp.Save("assets/app.png", ImageFormat.Png);

            byte[] png;
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                png = ms.ToArray();
            }

            using (FileStream fs = new FileStream("assets/app.ico", FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((ushort)0);
                w.Write((ushort)1);
                w.Write((ushort)1);
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((ushort)1);
                w.Write((ushort)32);
                w.Write((uint)png.Length);
                w.Write((uint)22);
                w.Write(png);
            }
            Console.WriteLine("icon written: " + png.Length + " bytes PNG inside ICO");
        }
    }

    private static GraphicsPath Round(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static GraphicsPath Shield(float x, float y, float s)
    {
        GraphicsPath p = new GraphicsPath();
        p.StartFigure();
        p.AddLine(x + 0.5f * s, y, x + 0.93f * s, y + 0.12f * s);
        p.AddLine(x + 0.93f * s, y + 0.12f * s, x + 0.93f * s, y + 0.5f * s);
        p.AddBezier(x + 0.93f * s, y + 0.5f * s, x + 0.92f * s, y + 0.75f * s, x + 0.73f * s, y + 0.91f * s, x + 0.5f * s, y + s);
        p.AddBezier(x + 0.5f * s, y + s, x + 0.27f * s, y + 0.91f * s, x + 0.08f * s, y + 0.75f * s, x + 0.07f * s, y + 0.5f * s);
        p.AddLine(x + 0.07f * s, y + 0.5f * s, x + 0.07f * s, y + 0.12f * s);
        p.CloseFigure();
        return p;
    }
}
