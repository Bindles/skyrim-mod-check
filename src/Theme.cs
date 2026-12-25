using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(244, 241, 234);
        public static readonly Color CommandBg = Color.FromArgb(251, 249, 245);
        public static readonly Color CardBorder = Color.FromArgb(227, 220, 208);
        public static readonly Color Hairline = Color.FromArgb(239, 234, 225);
        public static readonly Color HeaderTop = Color.FromArgb(19, 31, 43);
        public static readonly Color HeaderBottom = Color.FromArgb(30, 46, 62);

        public static readonly Color Text = Color.FromArgb(31, 41, 51);
        public static readonly Color TextSoft = Color.FromArgb(72, 84, 96);
        public static readonly Color Muted = Color.FromArgb(124, 134, 144);
        public static readonly Color Faint = Color.FromArgb(164, 171, 178);

        public static readonly Color Gold = Color.FromArgb(217, 163, 33);
        public static readonly Color GoldHover = Color.FromArgb(231, 179, 55);
        public static readonly Color GoldPressed = Color.FromArgb(197, 145, 22);
        public static readonly Color GoldDark = Color.FromArgb(122, 86, 12);
        public static readonly Color GoldSoft = Color.FromArgb(251, 242, 220);

        public static readonly Color Green = Color.FromArgb(29, 122, 76);
        public static readonly Color GreenText = Color.FromArgb(20, 83, 53);
        public static readonly Color GreenBg = Color.FromArgb(233, 246, 237);
        public static readonly Color GreenBorder = Color.FromArgb(184, 223, 198);

        public static readonly Color Red = Color.FromArgb(179, 38, 30);
        public static readonly Color RedText = Color.FromArgb(143, 29, 20);
        public static readonly Color RedBg = Color.FromArgb(253, 238, 235);
        public static readonly Color RedBorder = Color.FromArgb(243, 199, 192);

        public static readonly Color Amber = Color.FromArgb(162, 91, 0);
        public static readonly Color AmberText = Color.FromArgb(126, 72, 0);
        public static readonly Color AmberBg = Color.FromArgb(255, 246, 229);
        public static readonly Color AmberBorder = Color.FromArgb(239, 211, 155);

        public static readonly Color Blue = Color.FromArgb(43, 92, 138);
        public static readonly Color BlueText = Color.FromArgb(35, 78, 119);
        public static readonly Color BlueBg = Color.FromArgb(234, 242, 250);
        public static readonly Color BlueBorder = Color.FromArgb(201, 219, 235);

        public static readonly Color NeutralBg = Color.FromArgb(242, 240, 236);

        public static readonly Font HeaderTitle = new Font("Georgia", 19f, FontStyle.Bold);
        public static readonly Font HeaderSub = new Font("Segoe UI", 9.2f, FontStyle.Regular);
        public static readonly Font HeaderPill = new Font("Segoe UI", 8.1f, FontStyle.Bold);

        public static readonly Font ButtonPrimary = new Font("Segoe UI", 12.5f, FontStyle.Bold);
        public static readonly Font ButtonSecondary = new Font("Segoe UI", 9.7f, FontStyle.Bold);

        public static readonly Font SummaryTag = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        public static readonly Font SummaryHeadline = new Font("Segoe UI", 23f, FontStyle.Bold);
        public static readonly Font SummarySub = new Font("Segoe UI", 9.8f, FontStyle.Regular);
        public static readonly Font ListLabel = new Font("Segoe UI", 8.1f, FontStyle.Bold);
        public static readonly Font SummaryTitle = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font SummaryFix = new Font("Segoe UI", 9.2f, FontStyle.Regular);
        public static readonly Font WarningText = new Font("Segoe UI", 9.2f, FontStyle.Bold);

        public static readonly Font SectionNumber = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font SectionTitle = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        public static readonly Font SectionSub = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font Pill = new Font("Segoe UI", 8f, FontStyle.Bold);
        public static readonly Font PillTiny = new Font("Segoe UI", 7.5f, FontStyle.Bold);

        public static readonly Font BoxTitle = new Font("Segoe UI", 10.2f, FontStyle.Bold);
        public static readonly Font BoxBody = new Font("Segoe UI", 9.2f, FontStyle.Regular);
        public static readonly Font ProblemTitle = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font ProblemBody = new Font("Segoe UI", 9.1f, FontStyle.Regular);
        public static readonly Font ProblemSmall = new Font("Segoe UI", 8.9f, FontStyle.Regular);

        public static readonly Font TableHeader = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        public static readonly Font RowTitle = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font RowBody = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font RowSmall = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font RowTiny = new Font("Segoe UI", 8.1f, FontStyle.Regular);
        public static readonly Font SubHead = new Font("Segoe UI", 8f, FontStyle.Bold);
        public static readonly Font Link = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font FixButton = new Font("Segoe UI", 9f, FontStyle.Bold);

        public static readonly Font ChatTitle = new Font("Georgia", 18f, FontStyle.Bold);
        public static readonly Font ChatSub = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font ChatBubble = new Font("Segoe UI", 9.6f, FontStyle.Regular);
        public static readonly Font ChatBubbleBold = new Font("Segoe UI", 9.6f, FontStyle.Bold);
        public static readonly Font ChatRole = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        public static readonly Font ChatInput = new Font("Segoe UI", 10.2f, FontStyle.Regular);

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color color, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, p);
            }
        }

        public static void Box(Graphics g, Rectangle r, int radius, Color fill, Color border)
        {
            FillRound(g, r, radius, fill);
            StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), radius, border, 1f);
        }

        public static Color SeverityColor(Severity s)
        {
            if (s == Severity.Critical) return Red;
            if (s == Severity.Warning) return Amber;
            return Blue;
        }

        public static Color SeverityBg(Severity s)
        {
            if (s == Severity.Critical) return RedBg;
            if (s == Severity.Warning) return AmberBg;
            return BlueBg;
        }

        public static Color SeverityText(Severity s)
        {
            if (s == Severity.Critical) return RedText;
            if (s == Severity.Warning) return AmberText;
            return BlueText;
        }
    }
}
