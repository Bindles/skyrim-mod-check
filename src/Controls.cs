using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    public static class Draw
    {
        public const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        public const TextFormatFlags SingleLeft = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        public const TextFormatFlags SingleLeftNoEllipsis = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        public const TextFormatFlags SingleRight = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        public static readonly Font IconGlyph = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        public static readonly Font IconGlyphSmall = new Font("Segoe UI", 7.2f, FontStyle.Bold);
        public static readonly Font BigGlyph = new Font("Segoe UI", 20f, FontStyle.Bold);
        public static readonly Font NumberSmall = new Font("Segoe UI", 8.3f, FontStyle.Bold);

        public static int Measure(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            Size sz = TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), 10000), Wrap);
            return sz.Height;
        }

        public static int MeasureSingle(string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            Size sz = TextRenderer.MeasureText(text, font, new Size(10000, 1000), SingleLeftNoEllipsis);
            return sz.Width;
        }

        public static void Text(Graphics g, string text, Font font, Color color, Rectangle rect)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextRenderer.DrawText(g, text, font, rect, color, Wrap);
        }

        public static void Text(Graphics g, string text, Font font, Color color, int x, int y, int width, int height)
        {
            Text(g, text, font, color, new Rectangle(x, y, width, height));
        }

        public static void Single(Graphics g, string text, Font font, Color color, Rectangle rect, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextRenderer.DrawText(g, text, font, rect, color, flags);
        }

        public static void Single(Graphics g, string text, Font font, Color color, int x, int y, int width, int height, TextFormatFlags flags)
        {
            Single(g, text, font, color, new Rectangle(x, y, width, height), flags);
        }

        public static Size MeasurePill(string text, Font font, int height)
        {
            int w = MeasureSingle(text, font) + 20;
            return new Size(w, height);
        }

        public static Rectangle DrawPill(Graphics g, string text, Font font, Color fg, Color bg, Color border, int x, int y, int height)
        {
            int w = MeasureSingle(text, font) + 20;
            Rectangle r = new Rectangle(x, y, w, height);
            Theme.FillRound(g, r, height / 2, bg);
            Theme.StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), height / 2, border, 1f);
            Single(g, text, font, fg, new Rectangle(r.X + 2, r.Y, r.Width - 4, r.Height), Center);
            return r;
        }

        public static void GlyphCircle(Graphics g, int x, int y, int size, Color fill, string glyph, Color glyphColor)
        {
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillEllipse(b, x, y, size, size);
            }
            Font f = size >= 40 ? BigGlyph : (size >= 22 ? IconGlyph : IconGlyphSmall);
            Single(g, glyph, f, glyphColor, new Rectangle(x, y - 1, size, size), Center);
        }

        public static void NumberCircle(Graphics g, int x, int y, int size, string number, Color fill, Color fg, Font font)
        {
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillEllipse(b, x, y, size, size);
            }
            Single(g, number, font, fg, new Rectangle(x, y - 1, size, size), Center);
        }

        public static void BrandShield(Graphics g, float x, float y, float s, bool withCheck)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.StartFigure();
                p.AddLine(x + 0.5f * s, y, x + 0.93f * s, y + 0.12f * s);
                p.AddLine(x + 0.93f * s, y + 0.12f * s, x + 0.93f * s, y + 0.5f * s);
                p.AddBezier(x + 0.93f * s, y + 0.5f * s, x + 0.92f * s, y + 0.75f * s, x + 0.73f * s, y + 0.91f * s, x + 0.5f * s, y + s);
                p.AddBezier(x + 0.5f * s, y + s, x + 0.27f * s, y + 0.91f * s, x + 0.08f * s, y + 0.75f * s, x + 0.07f * s, y + 0.5f * s);
                p.AddLine(x + 0.07f * s, y + 0.5f * s, x + 0.07f * s, y + 0.12f * s);
                p.CloseFigure();

                using (LinearGradientBrush b = new LinearGradientBrush(new PointF(x, y), new PointF(x + s, y + s), Color.FromArgb(246, 203, 97), Color.FromArgb(197, 143, 20)))
                {
                    g.FillPath(b, p);
                }
                using (Pen pen = new Pen(Color.FromArgb(111, 77, 11), Math.Max(1.6f, s * 0.028f)))
                {
                    g.DrawPath(pen, p);
                }
            }
            if (withCheck)
            {
                using (Pen cp = new Pen(Color.FromArgb(20, 32, 45), Math.Max(2.2f, s * 0.115f)))
                {
                    cp.StartCap = LineCap.Round;
                    cp.EndCap = LineCap.Round;
                    cp.LineJoin = LineJoin.Round;
                    g.DrawLines(cp, new PointF[]
                    {
                        new PointF(x + 0.28f * s, y + 0.5f * s),
                        new PointF(x + 0.44f * s, y + 0.65f * s),
                        new PointF(x + 0.72f * s, y + 0.35f * s)
                    });
                }
            }
        }

        public static void Hairline(Graphics g, int x, int y, int width, Color color)
        {
            using (Pen p = new Pen(color, 1f))
            {
                g.DrawLine(p, x, y, x + width, y);
            }
        }
    }

    public enum ButtonKind
    {
        Primary,
        Secondary,
        Danger
    }

    public class RoundedButton : Button
    {
        private bool _hover;
        private bool _down;
        public ButtonKind Kind = ButtonKind.Secondary;

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { _down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { _down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Min(11, Math.Max(4, Height / 2 - 2));

            Color fill, fg, border;
            if (Kind == ButtonKind.Primary)
            {
                if (!Enabled) { fill = Color.FromArgb(233, 224, 203); fg = Color.FromArgb(152, 141, 118); border = Color.FromArgb(221, 212, 193); }
                else if (_down) { fill = Theme.GoldPressed; fg = Theme.Text; border = Color.FromArgb(176, 128, 15); }
                else if (_hover) { fill = Theme.GoldHover; fg = Theme.Text; border = Color.FromArgb(196, 145, 26); }
                else { fill = Theme.Gold; fg = Theme.Text; border = Color.FromArgb(191, 141, 24); }
            }
            else if (Kind == ButtonKind.Danger)
            {
                if (!Enabled) { fill = Color.FromArgb(232, 220, 216); fg = Color.FromArgb(165, 145, 140); border = Color.FromArgb(221, 205, 201); }
                else if (_down) { fill = Color.FromArgb(139, 27, 21); fg = Color.White; border = Color.FromArgb(112, 21, 16); }
                else if (_hover) { fill = Color.FromArgb(198, 48, 38); fg = Color.White; border = Color.FromArgb(145, 29, 23); }
                else { fill = Theme.Red; fg = Color.White; border = Color.FromArgb(133, 26, 20); }
            }
            else
            {
                if (!Enabled) { fill = Color.FromArgb(244, 241, 235); fg = Color.FromArgb(171, 165, 154); border = Color.FromArgb(228, 222, 212); }
                else if (_down) { fill = Color.FromArgb(239, 234, 224); fg = Theme.Text; border = Color.FromArgb(198, 187, 170); }
                else if (_hover) { fill = Color.White; fg = Theme.Text; border = Color.FromArgb(196, 184, 165); }
                else { fill = Color.White; fg = Theme.Text; border = Color.FromArgb(216, 208, 196); }
            }

            Theme.FillRound(g, r, radius, fill);
            Theme.StrokeRound(g, new Rectangle(1, 1, Width - 3, Height - 3), Math.Max(2, radius - 1), border, 1.3f);

            if (Focused && ShowFocusCues && Enabled)
            {
                Theme.StrokeRound(g, new Rectangle(4, 4, Width - 9, Height - 9), Math.Max(2, radius - 2), Color.FromArgb(120, 90, 42), 1f);
            }

            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), fg, Draw.Center);
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public class HeaderPanel : Control
    {
        public HeaderPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.Top;
            Height = 82;
            BackColor = Theme.HeaderTop;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), Theme.HeaderTop, Theme.HeaderBottom, 0f))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            // Soft decorative rings at the right edge.
            using (Pen ring = new Pen(Color.FromArgb(13, 255, 255, 255), 1.2f))
            {
                int cx = Width - 150;
                int cy = Height / 2;
                for (int i = 0; i < 3; i++)
                {
                    int rad = 46 + i * 34;
                    g.DrawEllipse(ring, cx - rad, cy - rad, rad * 2, rad * 2);
                }
            }

            Draw.BrandShield(g, 28f, 19f, 44f, true);

            Draw.Single(g, "Skyrim Mod Check", Theme.HeaderTitle, Color.White, new Rectangle(86, 12, 520, 36), Draw.SingleLeftNoEllipsis);
            Draw.Single(g, "Mod checker for Skyrim Special Edition  \u2022  Buffy fixes with your yes", Theme.HeaderSub, Color.FromArgb(186, 200, 214), new Rectangle(88, 49, 600, 20), Draw.SingleLeftNoEllipsis);

            string pillText = "FIXES NEED YOUR YES  \u2022  BACKUP FIRST";
            int tw = Draw.MeasureSingle(pillText, Theme.HeaderPill);
            int pw = tw + 42;
            int ph = 28;
            int px = Width - 28 - pw;
            int py = (Height - ph) / 2;
            if (px > 620)
            {
                Rectangle pr = new Rectangle(px, py, pw, ph);
                Theme.FillRound(g, pr, ph / 2, Color.FromArgb(38, 58, 77));
                Theme.StrokeRound(g, new Rectangle(pr.X, pr.Y, pr.Width - 1, pr.Height - 1), ph / 2, Color.FromArgb(72, 97, 121), 1f);
                using (SolidBrush db = new SolidBrush(Color.FromArgb(110, 209, 158)))
                {
                    g.FillEllipse(db, px + 13, py + 10, 8, 8);
                }
                Draw.Single(g, pillText, Theme.HeaderPill, Color.FromArgb(220, 232, 242), new Rectangle(px + 27, py, pw - 32, ph), Draw.SingleLeftNoEllipsis);
            }
        }
    }

    public class CommandBar : BufferedPanel
    {
        public CommandBar()
        {
            Dock = DockStyle.Top;
            Height = 76;
            BackColor = Theme.CommandBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Draw.Hairline(e.Graphics, 0, Height - 1, Width, Theme.CardBorder);
        }
    }

    public static class AppIcon
    {
        public static Icon Create()
        {
            try
            {
                Bitmap bmp = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.FromArgb(22, 35, 48));
                    Draw.BrandShield(g, 4f, 3f, 24f, true);
                }
                IntPtr h = bmp.GetHicon();
                return Icon.FromHandle(h);
            }
            catch
            {
                return null;
            }
        }
    }

    public class ProblemEventArgs : EventArgs
    {
        public Problem Problem { get; set; }
    }

    public abstract class CardBase : Control
    {
        public const int Pad = 24;
        private struct FixHit
        {
            public Problem Problem;
            public Rectangle Rect;
        }
        private readonly List<FixHit> _fixHits = new List<FixHit>();
        public event EventHandler<ProblemEventArgs> FixRequested;

        protected CardBase()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
        }

        public abstract int ComputeHeight(int width);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, 16, Color.White);
            Theme.StrokeRound(g, r, 16, Theme.CardBorder, 1f);
            PaintCard(g, Width);
        }

        protected abstract void PaintCard(Graphics g, int width);

        protected void ClearFixHits()
        {
            _fixHits.Clear();
        }

        protected void AddFixHit(Problem p, Rectangle rect)
        {
            FixHit h = new FixHit();
            h.Problem = p;
            h.Rect = rect;
            _fixHits.Add(h);
        }

        private Problem FixAt(Point pt)
        {
            for (int i = _fixHits.Count - 1; i >= 0; i--)
            {
                if (_fixHits[i].Rect.Contains(pt)) return _fixHits[i].Problem;
            }
            return null;
        }

        protected virtual bool HandleCardClick(Point pt)
        {
            return false;
        }

        protected virtual bool IsInteractiveAt(Point pt)
        {
            return false;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (HandleCardClick(e.Location)) return;
            Problem p = FixAt(e.Location);
            if (p != null)
            {
                EventHandler<ProblemEventArgs> h = FixRequested;
                if (h != null)
                {
                    ProblemEventArgs args = new ProblemEventArgs();
                    args.Problem = p;
                    h(this, args);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hand = IsInteractiveAt(e.Location) || FixAt(e.Location) != null;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        protected void PaintCardHeader(Graphics g, int width, string number, string title, string subtitle, string pillText, string pillKind)
        {
            Draw.NumberCircle(g, Pad, 21, 34, number, Theme.GoldSoft, Theme.GoldDark, Theme.SectionNumber);
            int titleX = Pad + 46;
            Color fg, bg, border;
            CardDraw.PillColors(pillKind, out fg, out bg, out border);
            int pillW = pillText.Length == 0 ? 0 : Draw.MeasurePill(pillText, Theme.Pill, 24).Width;
            int textW = width - Pad - titleX - (pillText.Length == 0 ? 0 : pillW + 16);
            Draw.Single(g, title, Theme.SectionTitle, Theme.Text, new Rectangle(titleX, 16, Math.Max(80, textW), 25), Draw.SingleLeft);
            Draw.Single(g, subtitle, Theme.SectionSub, Theme.Muted, new Rectangle(titleX, 42, Math.Max(80, textW), 19), Draw.SingleLeft);
            if (pillText.Length > 0)
            {
                int px = width - Pad - pillW;
                Draw.DrawPill(g, pillText, Theme.Pill, fg, bg, border, px, 23, 24);
            }
            Draw.Hairline(g, Pad, 72, width - Pad * 2, Theme.Hairline);
        }
    }

    public static class CardDraw
    {
        public const int ContentTop = 86;

        public static void PillColors(string kind, out Color fg, out Color bg, out Color border)
        {
            if (kind == "ok") { fg = Theme.GreenText; bg = Theme.GreenBg; border = Theme.GreenBorder; }
            else if (kind == "bad") { fg = Theme.RedText; bg = Theme.RedBg; border = Theme.RedBorder; }
            else if (kind == "warn") { fg = Theme.AmberText; bg = Theme.AmberBg; border = Theme.AmberBorder; }
            else if (kind == "info") { fg = Theme.BlueText; bg = Theme.BlueBg; border = Theme.BlueBorder; }
            else { fg = Theme.TextSoft; bg = Theme.NeutralBg; border = Theme.CardBorder; }
        }

        public static int MeasureIconBox(string title, string body, Font bodyFont, int width)
        {
            int boxW = width - CardBase.Pad * 2;
            int textW = boxW - 16 - 24 - 12 - 18;
            int titleH = Draw.Measure(title, Theme.BoxTitle, textW);
            int bodyH = string.IsNullOrEmpty(body) ? 0 : 3 + Draw.Measure(body, bodyFont, textW);
            return 14 + titleH + bodyH + 14;
        }

        public static void DrawIconBox(Graphics g, Rectangle box, string kind, string glyph, string title, string body, Font bodyFont)
        {
            Color fg, bg, border;
            PillColors(kind, out fg, out bg, out border);
            Theme.Box(g, box, 11, bg, border);
            int iconSize = 24;
            int ix = box.X + 15;
            int iy = box.Y + 14;
            if (kind == "ok")
            {
                Draw.GlyphCircle(g, ix, iy, iconSize, Theme.Green, glyph, Color.White);
            }
            else if (kind == "bad")
            {
                Draw.GlyphCircle(g, ix, iy, iconSize, Theme.Red, glyph, Color.White);
            }
            else if (kind == "warn")
            {
                Draw.GlyphCircle(g, ix, iy, iconSize, Theme.Amber, glyph, Color.White);
            }
            else
            {
                Draw.GlyphCircle(g, ix, iy, iconSize, Theme.Blue, glyph, Color.White);
            }
            int tx = ix + iconSize + 12;
            int tw = box.Right - 18 - tx;
            int y = box.Y + 14;
            int th = Draw.Measure(title, Theme.BoxTitle, tw);
            Draw.Text(g, title, Theme.BoxTitle, fg, tx, y, tw, th + 2);
            y += th + 3;
            if (!string.IsNullOrEmpty(body))
            {
                int bh = Draw.Measure(body, bodyFont, tw);
                Draw.Text(g, body, bodyFont, Theme.TextSoft, tx, y, tw, bh + 2);
            }
        }

        public const int FixButtonHeight = 28;

        public static int FixButtonWidth
        {
            get { return Draw.MeasureSingle("Fix with Buffy", Theme.FixButton) + 42; }
        }

        public static Rectangle DrawFixButton(Graphics g, int x, int y)
        {
            int w = FixButtonWidth;
            Rectangle r = new Rectangle(x, y, w, FixButtonHeight);
            Theme.FillRound(g, r, 10, Theme.GoldSoft);
            Theme.StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), 10, Color.FromArgb(222, 190, 124), 1f);
            Draw.BrandShield(g, x + 9f, y + 7f, 14f, false);
            Draw.Single(g, "Fix with Buffy", Theme.FixButton, Theme.GoldDark, new Rectangle(x + 28, y, w - 34, FixButtonHeight), Draw.SingleLeftNoEllipsis);
            return r;
        }

        public static int MeasureBlock(Problem p, int width)
        {
            int textW = width - 36;
            int titleH = Draw.Measure(p.Title, Theme.ProblemTitle, textW);
            int detailH = Draw.Measure(p.Detail, Theme.ProblemSmall, textW);
            int fixH = Draw.Measure("Fix: " + p.Fix, Theme.ProblemBody, textW);
            return Math.Max(24, titleH) + 3 + detailH + 4 + fixH + 8 + FixButtonHeight + 2;
        }

        public static int DrawBlock(Graphics g, Problem p, int x, int y, int width, Action<Problem, Rectangle> onFix)
        {
            int textX = x + 36;
            int textW = width - 36;
            Color sev = Theme.SeverityColor(p.Severity);
            string glyph = p.Severity == Severity.Note ? "i" : "!";
            Draw.GlyphCircle(g, x, y + 1, 24, sev, glyph, Color.White);
            int cy = y;
            int th = Draw.Measure(p.Title, Theme.ProblemTitle, textW);
            Draw.Text(g, p.Title, Theme.ProblemTitle, Theme.Text, textX, cy, textW, th + 2);
            cy += Math.Max(24, th) + 3;
            int dh = Draw.Measure(p.Detail, Theme.ProblemSmall, textW);
            if (dh > 0)
            {
                Draw.Text(g, p.Detail, Theme.ProblemSmall, Theme.Muted, textX, cy, textW, dh + 2);
                cy += dh + 4;
            }
            string fix = "Fix: " + p.Fix;
            int fh = Draw.Measure(fix, Theme.ProblemBody, textW);
            Draw.Text(g, fix, Theme.ProblemBody, Theme.TextSoft, textX, cy, textW, fh + 2);
            cy += fh + 8;
            Rectangle br = DrawFixButton(g, textX, cy);
            if (onFix != null) onFix(p, br);
            cy += FixButtonHeight + 2;
            return cy - y;
        }

        public static int MeasureBlocks(List<Problem> problems, int width, int gap)
        {
            int total = 0;
            for (int i = 0; i < problems.Count; i++)
            {
                total += MeasureBlock(problems[i], width);
                if (i < problems.Count - 1) total += gap;
            }
            return total;
        }

        public static int DrawBlocks(Graphics g, List<Problem> problems, int x, int y, int width, int gap, Action<Problem, Rectangle> onFix)
        {
            for (int i = 0; i < problems.Count; i++)
            {
                int h = DrawBlock(g, problems[i], x, y, width, onFix);
                y += h;
                if (i < problems.Count - 1) y += gap;
            }
            return y;
        }
    }
}
