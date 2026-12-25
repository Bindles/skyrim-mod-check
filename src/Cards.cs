using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    // ======================================================================
    // Top summary card
    // ======================================================================

    public class SummaryCard : CardBase
    {
        private readonly CheckResult _result;
        private readonly bool _busy;
        private const int SummaryPad = 26;
        private const int SummaryGap = 16;

        public SummaryCard(CheckResult result, bool busy)
        {
            _result = result;
            _busy = busy;
        }

        private bool HasResult
        {
            get { return _result != null && !_busy; }
        }

        private string PassNote()
        {
            CheckResult r = _result;
            string s = "Checked " + r.Plugins.EnabledModCount + " enabled " + Util.Plural(r.Plugins.EnabledModCount, "mod") +
                ", " + r.Saves.Count + " " + Util.Plural(r.Saves.Count, "save") +
                ", and " + r.DataFileCount + " Data " + Util.Plural(r.DataFileCount, "file") + ".";
            int notes = r.Saves.Count(x => x.StatusKind == "note");
            if (notes > 0)
            {
                s += " " + notes + " " + Util.Plural(notes, "save") + (notes == 1 ? " has" : " have") + " harmless notes below.";
            }
            return s;
        }

        private int HeaderLayout(Graphics g, int width)
        {
            int pad = SummaryPad;
            int circleX = pad;
            int circleY = pad + 4;
            int circleSize = 52;
            int rx = circleX + circleSize + 18;
            int rw = width - pad - rx;

            if (!HasResult)
            {
                string waitHeadline = _busy ? "Checking your mods..." : "Check did not finish";
                string waitSub = _busy
                    ? "Reading plugin headers, save headers, and mod file dates. Your files are never changed."
                    : "Click Check my mods to try again. Your files were not changed.";
                int top = pad;
                int waitHeadH = Math.Max(36, Draw.Measure(waitHeadline, Theme.SummaryHeadline, rw));
                int waitSubH = Draw.Measure(waitSub, Theme.SummarySub, rw);
                int waitBottom = top + waitHeadH + 4 + waitSubH;
                if (g != null)
                {
                    using (SolidBrush b = new SolidBrush(Theme.GoldSoft))
                    {
                        g.FillEllipse(b, circleX, circleY, circleSize, circleSize);
                    }
                    using (Pen p = new Pen(Color.FromArgb(233, 204, 139), 1f))
                    {
                        g.DrawEllipse(p, circleX, circleY, circleSize - 1, circleSize - 1);
                    }
                    Draw.GlyphCircle(g, circleX, circleY, circleSize, Theme.GoldSoft, _busy ? "..." : "!", Theme.GoldDark);
                    using (Pen p = new Pen(Color.FromArgb(233, 204, 139), 1f))
                    {
                        // Redraw a soft outline over the fill for a finished look.
                        g.DrawEllipse(p, circleX, circleY, circleSize - 1, circleSize - 1);
                    }
                    Draw.Text(g, waitHeadline, Theme.SummaryHeadline, Theme.Text, rx, top, rw, waitHeadH + 2);
                    Draw.Text(g, waitSub, Theme.SummarySub, Theme.TextSoft, rx, top + waitHeadH + 4, rw, waitSubH + 2);
                }
                return Math.Max(waitBottom, circleY + circleSize);
            }

            bool pass = _result.Pass;
            int count = _result.ProblemCount;
            string tag = pass ? "RESULT: PASS" : "RESULT: " + count + " " + (count == 1 ? "PROBLEM" : "PROBLEMS");
            string headline = pass ? "Everything looks fine" : count + " " + Util.Plural(count, "problem") + " found";
            string subline = pass
                ? "No load-order, save, or mod-file problems were found."
                : "Buffy can fix these with you. Nothing changes until you click Yes.";
            int tagH = 22;
            int headY = pad + tagH + 2;
            int headH = Math.Max(36, Draw.Measure(headline, Theme.SummaryHeadline, rw));
            int subH = Draw.Measure(subline, Theme.SummarySub, rw);
            int bottom = headY + headH + 2 + subH;

            if (g != null)
            {
                Color bg = pass ? Theme.GreenBg : Theme.RedBg;
                Color fg = pass ? Theme.Green : Theme.Red;
                Color border = pass ? Theme.GreenBorder : Theme.RedBorder;
                using (SolidBrush b = new SolidBrush(bg))
                {
                    g.FillEllipse(b, circleX, circleY, circleSize, circleSize);
                }
                using (Pen p = new Pen(border, 1.4f))
                {
                    g.DrawEllipse(p, circleX + 1, circleY + 1, circleSize - 3, circleSize - 3);
                }
                Draw.Single(g, pass ? "\u2713" : "!", Draw.BigGlyph, fg, new Rectangle(circleX, circleY - 2, circleSize, circleSize), Draw.Center);

                Color pfg, pbg, pborder;
                CardDraw.PillColors(pass ? "ok" : "bad", out pfg, out pbg, out pborder);
                Draw.DrawPill(g, tag, Theme.SummaryTag, pfg, pbg, pborder, rx, pad, tagH);
                Draw.Text(g, headline, Theme.SummaryHeadline, Theme.Text, rx, headY, rw, headH + 2);
                Draw.Text(g, subline, Theme.SummarySub, Theme.TextSoft, rx, headY + headH + 2, rw, subH + 2);
            }
            return Math.Max(bottom, circleY + circleSize);
        }

        private static int SummaryProblemHeight(Problem p, int width)
        {
            int pad = SummaryPad;
            int pillW = Draw.MeasurePill(p.Tag, Theme.PillTiny, 20).Width;
            int titleX = pad + 32 + pillW + 10;
            int titleW = width - pad - titleX;
            int fixW = width - pad - (pad + 32);
            int titleH = Draw.Measure(p.Title, Theme.SummaryTitle, titleW);
            int fixH = Draw.Measure("Fix: " + p.Fix, Theme.SummaryFix, fixW);
            return Math.Max(20, titleH) + 3 + fixH + 8 + CardDraw.FixButtonHeight + 2;
        }

        private void PaintSummaryProblem(Graphics g, Problem p, int number, int width, int y)
        {
            int pad = SummaryPad;
            Color sev = Theme.SeverityColor(p.Severity);
            Draw.NumberCircle(g, pad, y, 24, number.ToString(), sev, Color.White, Draw.NumberSmall);

            string kind = p.Severity == Severity.Critical ? "bad" : (p.Severity == Severity.Warning ? "warn" : "info");
            Color fg, bg, border;
            CardDraw.PillColors(kind, out fg, out bg, out border);
            Rectangle pill = Draw.DrawPill(g, p.Tag, Theme.PillTiny, fg, bg, border, pad + 32, y, 20);

            int titleX = pill.Right + 10;
            int titleW = width - pad - titleX;
            int titleH = Math.Max(20, Draw.Measure(p.Title, Theme.SummaryTitle, titleW));
            Draw.Text(g, p.Title, Theme.SummaryTitle, Theme.Text, titleX, y, titleW, titleH + 2);

            int fixW = width - pad - (pad + 32);
            string fix = "Fix: " + p.Fix;
            int fixH = Draw.Measure(fix, Theme.SummaryFix, fixW);
            Draw.Text(g, fix, Theme.SummaryFix, Theme.TextSoft, pad + 32, y + titleH + 3, fixW, fixH + 2);
            Rectangle br = CardDraw.DrawFixButton(g, pad + 32, y + titleH + 3 + fixH + 8);
            AddFixHit(p, br);
        }

        public override int ComputeHeight(int width)
        {
            int headerBottom = HeaderLayout(null, width);
            if (!HasResult) return headerBottom + 26;

            int inner = width - SummaryPad * 2;
            if (_result.Pass)
            {
                int noteH = Draw.Measure(PassNote(), Theme.RowSmall, inner);
                return headerBottom + SummaryGap + noteH + 24;
            }

            int y = headerBottom + SummaryGap;
            y += 20;
            int shown = Math.Min(6, _result.Problems.Count);
            for (int i = 0; i < shown; i++)
            {
                y += SummaryProblemHeight(_result.Problems[i], width);
                if (i < shown - 1) y += 14;
            }
            if (_result.Problems.Count > shown)
            {
                y += 8 + 18;
            }
            if (!string.IsNullOrEmpty(_result.PluginRemovalWarning))
            {
                string wt = _result.PluginRemovalWarning;
                int tw = inner - 16 - 24 - 10 - 16;
                int th = Draw.Measure(wt, Theme.SummaryFix, tw);
                y += 4 + 14 + th + 14;
            }
            return y + SummaryPad;
        }

        protected override void PaintCard(Graphics g, int width)
        {
            ClearFixHits();
            int headerBottom = HeaderLayout(g, width);
            if (!HasResult) return;

            int pad = SummaryPad;
            int inner = width - pad * 2;
            int sepY = headerBottom + 6;
            Draw.Hairline(g, pad, sepY, inner, Theme.Hairline);
            int y = headerBottom + SummaryGap;

            if (_result.Pass)
            {
                string note = PassNote();
                int nh = Draw.Measure(note, Theme.RowSmall, inner);
                Draw.Text(g, note, Theme.RowSmall, Theme.Muted, pad, y, inner, nh + 2);
                return;
            }

            Draw.Single(g, "WHAT TO DO FIRST", Theme.ListLabel, Theme.Muted, new Rectangle(pad, y, inner, 16), Draw.SingleLeftNoEllipsis);
            y += 20;

            int shown = Math.Min(6, _result.Problems.Count);
            for (int i = 0; i < shown; i++)
            {
                Problem p = _result.Problems[i];
                PaintSummaryProblem(g, p, i + 1, width, y);
                y += SummaryProblemHeight(p, width);
                if (i < shown - 1) y += 14;
            }
            if (_result.Problems.Count > shown)
            {
                int extra = _result.Problems.Count - shown;
                y += 8;
                Draw.Single(g, "+" + extra + " more " + Util.Plural(extra, "problem") + " in the sections below.", Theme.RowSmall, Theme.Muted, new Rectangle(pad + 32, y, inner - 32, 18), Draw.SingleLeftNoEllipsis);
                y += 18;
            }
            if (!string.IsNullOrEmpty(_result.PluginRemovalWarning))
            {
                y += 4;
                string wt = _result.PluginRemovalWarning;
                int boxW = inner;
                int tw = boxW - 16 - 24 - 10 - 16;
                int th = Draw.Measure(wt, Theme.SummaryFix, tw);
                Rectangle box = new Rectangle(pad, y, boxW, 14 + th + 14);
                Theme.Box(g, box, 11, Theme.AmberBg, Theme.AmberBorder);
                Draw.GlyphCircle(g, box.X + 15, box.Y + 14, 24, Theme.Amber, "!", Color.White);
                Draw.Text(g, wt, Theme.SummaryFix, Theme.AmberText, box.X + 15 + 24 + 10, box.Y + 14, tw, th + 2);
                y += box.Height;
            }
        }
    }

    // ======================================================================
    // 1. Plugins and load order
    // ======================================================================

    public class PluginsCard : CardBase
    {
        private readonly CheckResult _result;

        public PluginsCard(CheckResult result)
        {
            _result = result;
        }

        private List<Problem> Problems()
        {
            return _result.ProblemsFor("plugins");
        }

        public override int ComputeHeight(int width)
        {
            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;
            List<Problem> problems = Problems();

            if (problems.Count == 0)
            {
                string title = "Plugins and masters look good";
                string body = _result.Plugins.EnabledModCount + " enabled mods checked. Every enabled file is in Data, and every master loads first.";
                y += CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                y += 14;
            }
            else
            {
                y += CardDraw.MeasureBlocks(problems, inner, 14);
                y += 14;
            }

            if (_result.DataFolderExists && _result.PluginsFileExists)
            {
                PluginSummary s = _result.Plugins;
                string line1 = "Enabled mods in Plugins.txt: " + s.EnabledModCount + " (" + s.FullModCount + " normal, " + s.LightModCount + " light); turned off: " + s.DisabledCount + ".";
                string line2 = "Base game and Creation Club files present: " + s.OfficialPresentCount + ". Active plugins checked: " + s.ActiveTotalCount + ".";
                y += Draw.Measure(line1, Theme.RowBody, inner) + 3 + Draw.Measure(line2, Theme.RowSmall, inner);
            }
            return y + 22;
        }

        protected override void PaintCard(Graphics g, int width)
        {
            ClearFixHits();
            List<Problem> problems = Problems();
            string pill = problems.Count == 0 ? "PASS" : (problems.Count == 1 ? "1 PROBLEM" : problems.Count + " PROBLEMS");
            PaintCardHeader(g, width, "1", "Plugins and load order", "Enabled files, masters, and load positions", pill, problems.Count == 0 ? "ok" : "bad");

            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;

            if (problems.Count == 0)
            {
                string title = "Plugins and masters look good";
                string body = _result.Plugins.EnabledModCount + " enabled mods checked. Every enabled file is in Data, and every master loads first.";
                int boxH = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, boxH), "ok", "\u2713", title, body, Theme.BoxBody);
                y += boxH + 14;
            }
            else
            {
                y = CardDraw.DrawBlocks(g, problems, Pad, y, inner, 14, AddFixHit);
                y += 14;
            }

            if (_result.DataFolderExists && _result.PluginsFileExists)
            {
                PluginSummary s = _result.Plugins;
                string line1 = "Enabled mods in Plugins.txt: " + s.EnabledModCount + " (" + s.FullModCount + " normal, " + s.LightModCount + " light); turned off: " + s.DisabledCount + ".";
                string line2 = "Base game and Creation Club files present: " + s.OfficialPresentCount + ". Active plugins checked: " + s.ActiveTotalCount + ".";
                int h1 = Draw.Measure(line1, Theme.RowBody, inner);
                int h2 = Draw.Measure(line2, Theme.RowSmall, inner);
                Draw.Text(g, line1, Theme.RowBody, Theme.TextSoft, Pad, y, inner, h1 + 2);
                Draw.Text(g, line2, Theme.RowSmall, Theme.Muted, Pad, y + h1 + 3, inner, h2 + 2);
            }
        }
    }

    // ======================================================================
    // 2. Creations load order
    // ======================================================================

    public class OrderCard : CardBase
    {
        private readonly CheckResult _result;

        public OrderCard(CheckResult result)
        {
            _result = result;
        }

        private int CurrentOrderHeight(int width, int inner)
        {
            int h = 20;
            if (!_result.Order.NoSaves)
            {
                PluginSummary ps = _result.Plugins;
                string full = "Normal (" + ps.CurrentFullNames.Count + "): " + _result.Order.CurrentFullLine;
                string light = "Light (" + ps.CurrentLightNames.Count + "): " + _result.Order.CurrentLightLine;
                h += Draw.Measure(full, Theme.RowSmall, inner) + 5;
                h += Draw.Measure(light, Theme.RowSmall, inner);
            }
            return h;
        }

        private int PaintCurrentOrder(Graphics g, int width, int y)
        {
            int inner = width - Pad * 2;
            Draw.Single(g, "CURRENT PLUGINS.TXT ORDER", Theme.SubHead, Theme.Muted, new Rectangle(Pad, y, inner, 16), Draw.SingleLeftNoEllipsis);
            y += 20;
            PluginSummary ps = _result.Plugins;
            string full = "Normal (" + ps.CurrentFullNames.Count + "): " + _result.Order.CurrentFullLine;
            string light = "Light (" + ps.CurrentLightNames.Count + "): " + _result.Order.CurrentLightLine;
            int fh = Draw.Measure(full, Theme.RowSmall, inner);
            int lh = Draw.Measure(light, Theme.RowSmall, inner);
            Draw.Text(g, full, Theme.RowSmall, Theme.TextSoft, Pad, y, inner, fh + 2);
            y += fh + 5;
            Draw.Text(g, light, Theme.RowSmall, Theme.TextSoft, Pad, y, inner, lh + 2);
            y += lh;
            return y;
        }

        private string SetDifferenceBody()
        {
            string note = _result.Order.SetDifferenceNote ?? "";
            string prefix = "Different mod list, same order: ";
            if (note.StartsWith(prefix, StringComparison.Ordinal)) note = note.Substring(prefix.Length);
            return note;
        }

        public override int ComputeHeight(int width)
        {
            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;
            OrderSummary o = _result.Order;

            if (o.NoSaves)
            {
                string title = "No saves found";
                string body = "There are no save files to compare. Load a save once, then click Check my mods again.";
                int boxH = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                return y + boxH + 22;
            }

            if (o.Mismatches.Count == 0)
            {
                List<string> names = o.ComparedSaves.Select(x => x.DisplayName).ToList();
                string title = "Newest saves match Plugins.txt";
                string body = "Checked the " + names.Count + " newest " + Util.Plural(names.Count, "save") + ": " + Util.JoinLimited(names, 5) + ".";
                y += CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width) + 12;
                if (!string.IsNullOrEmpty(o.SetDifferenceNote))
                {
                    y += CardDraw.MeasureIconBox("Different mod list, same order", SetDifferenceBody(), Theme.BoxBody, width) + 12;
                }
                y += 4;
                y += CurrentOrderHeight(width, inner);
                return y + 22;
            }

            string mt = "Creations load order mismatch";
            string mb = "Some newest saves were made with a different plugin order than Plugins.txt. That shows the \"different Creations Load Order\" prompt and can crash if you click Current.";
            y += CardDraw.MeasureIconBox(mt, mb, Theme.BoxBody, width) + 14;
            y += CardDraw.MeasureBlocks(_result.ProblemsFor("order"), inner, 14) + 14;
            y += CurrentOrderHeight(width, inner);
            return y + 22;
        }

        protected override void PaintCard(Graphics g, int width)
        {
            ClearFixHits();
            OrderSummary o = _result.Order;
            string pill;
            string pillKind;
            if (o.NoSaves)
            {
                pill = "NO SAVES";
                pillKind = "neutral";
            }
            else if (o.Mismatches.Count == 0)
            {
                pill = "MATCH";
                pillKind = "ok";
            }
            else
            {
                pill = o.Mismatches.Count + " " + (o.Mismatches.Count == 1 ? "MISMATCH" : "MISMATCHES");
                pillKind = "bad";
            }
            PaintCardHeader(g, width, "2", "Creations load order", "Newest saves compared with your current Plugins.txt", pill, pillKind);

            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;

            if (o.NoSaves)
            {
                string title = "No saves found";
                string body = "There are no save files to compare. Load a save once, then click Check my mods again.";
                int boxH = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, boxH), "info", "i", title, body, Theme.BoxBody);
                return;
            }

            if (o.Mismatches.Count == 0)
            {
                List<string> names = o.ComparedSaves.Select(x => x.DisplayName).ToList();
                string title = "Newest saves match Plugins.txt";
                string body = "Checked the " + names.Count + " newest " + Util.Plural(names.Count, "save") + ": " + Util.JoinLimited(names, 5) + ".";
                int boxH = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, boxH), "ok", "\u2713", title, body, Theme.BoxBody);
                y += boxH + 12;

                if (!string.IsNullOrEmpty(o.SetDifferenceNote))
                {
                    string nt = "Different mod list, same order";
                    string nb = SetDifferenceBody();
                    int nh = CardDraw.MeasureIconBox(nt, nb, Theme.BoxBody, width);
                    CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, nh), "info", "i", nt, nb, Theme.BoxBody);
                    y += nh + 12;
                }
                y += 4;
                PaintCurrentOrder(g, width, y);
                return;
            }

            string mt = "Creations load order mismatch";
            string mb = "Some newest saves were made with a different plugin order than Plugins.txt. That shows the \"different Creations Load Order\" prompt and can crash if you click Current.";
            int mh = CardDraw.MeasureIconBox(mt, mb, Theme.BoxBody, width);
            CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, mh), "bad", "!", mt, mb, Theme.BoxBody);
            y += mh + 14;
            y = CardDraw.DrawBlocks(g, _result.ProblemsFor("order"), Pad, y, inner, 14, AddFixHit);
            y += 14;
            PaintCurrentOrder(g, width, y);
        }
    }

    // ======================================================================
    // 3. Saves
    // ======================================================================

    public class SavesCard : CardBase
    {
        private readonly CheckResult _result;
        private bool _showAll;
        private Rectangle _toggleRect = Rectangle.Empty;
        private bool _hasToggle;
        public event EventHandler ToggleAllRequested;

        public SavesCard(CheckResult result)
        {
            _result = result;
            _showAll = false;
        }

        public void ToggleAll()
        {
            _showAll = !_showAll;
            Height = ComputeHeight(Width);
            Invalidate();
        }

        protected override bool HandleCardClick(Point pt)
        {
            if (_hasToggle && _toggleRect.Contains(pt))
            {
                EventHandler h = ToggleAllRequested;
                if (h != null) h(this, EventArgs.Empty);
                return true;
            }
            return false;
        }

        protected override bool IsInteractiveAt(Point pt)
        {
            return _hasToggle && _toggleRect.Contains(pt);
        }

        private void Columns(int width, out int x1, out int x2, out int x3, out int w1, out int w2, out int w3, out int w4)
        {
            int leftX = Pad + 12;
            int rightX = width - Pad - 12;
            int inner = rightX - leftX;
            w1 = Math.Min(190, Math.Max(150, inner * 20 / 100));
            w2 = 122;
            w3 = Math.Max(160, inner * 22 / 100);
            x1 = leftX;
            x2 = x1 + w1;
            x3 = x2 + w2;
            w4 = rightX - (x3 + w3);
        }

        private int RowHeight(SaveInfo s, int width)
        {
            int x1, x2, x3, w1, w2, w3, w4;
            Columns(width, out x1, out x2, out x3, out w1, out w2, out w3, out w4);
            string sub = s.Character + "  \u00b7  Level " + s.Level;
            int c1 = Draw.Measure(s.SaveLabel, Theme.RowTitle, w1 - 14) + 2 + Draw.Measure(sub, Theme.RowSmall, w1 - 14);
            int c2 = Draw.Measure(Util.FormatDate(s.SavedAt), Theme.RowBody, w2 - 10) + 2 + Draw.Measure(Util.FormatTime(s.SavedAt), Theme.RowSmall, w2 - 10);
            int c3 = Draw.Measure(s.Location, Theme.RowBody, w3 - 14);
            int pillW = Draw.MeasurePill(s.StatusLabel, Theme.PillTiny, 20).Width;
            int noteW = Math.Max(80, w4 - pillW - 10);
            int c4 = Math.Max(20, Draw.Measure(s.StatusNote, Theme.RowSmall, noteW));
            int content = Math.Max(Math.Max(c1, c2), Math.Max(c3, c4));
            return Math.Max(48, content + 18);
        }

        private static void SaveStatusColors(string kind, out Color fg, out Color bg, out Color border)
        {
            if (kind == "ok") { fg = Theme.GreenText; bg = Theme.GreenBg; border = Theme.GreenBorder; }
            else if (kind == "note") { fg = Theme.BlueText; bg = Theme.BlueBg; border = Theme.BlueBorder; }
            else if (kind == "order") { fg = Theme.AmberText; bg = Theme.AmberBg; border = Theme.AmberBorder; }
            else if (kind == "skipped") { fg = Theme.TextSoft; bg = Color.FromArgb(236, 238, 240); border = Color.FromArgb(214, 218, 222); }
            else { fg = Theme.RedText; bg = Theme.RedBg; border = Theme.RedBorder; }
        }

        private int OlderFlaggedHeight(int width, out string body)
        {
            List<SaveInfo> flagged = _result.OlderFlaggedSaves;
            List<string> lines = new List<string>();
            for (int i = 0; i < flagged.Count && i < 4; i++)
            {
                SaveInfo s = flagged[i];
                lines.Add(s.DisplayName + " (" + Util.FormatDate(s.SavedAt) + "): " + s.StatusLabel + " - " + s.StatusNote);
            }
            if (flagged.Count > 4) lines.Add("+" + (flagged.Count - 4) + " more older flagged saves.");
            body = string.Join("\n", lines.ToArray());
            return CardDraw.MeasureIconBox("Older flagged saves", body, Theme.RowSmall, width);
        }

        public override int ComputeHeight(int width)
        {
            int y = CardDraw.ContentTop;
            int inner = width - Pad * 2;
            List<Problem> problems = _result.ProblemsFor("saves");
            if (!_result.SavesFolderExists)
            {
                return y + CardDraw.MeasureBlocks(problems, inner, 14) + 22;
            }
            if (problems.Count > 0) y += CardDraw.MeasureBlocks(problems, inner, 14) + 14;
            if (_result.Saves.Count == 0)
            {
                string title = "No saves found";
                string body = "No .ess save files are in this folder. Load a save once, then click Check my mods again.";
                return y + CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width) + 22;
            }

            y += 28;
            List<SaveInfo> rows = _showAll ? _result.Saves : _result.NewestSaves;
            foreach (SaveInfo s in rows) y += RowHeight(s, width);

            if (!_showAll && _result.OlderFlaggedSaves.Count > 0)
            {
                string body;
                int boxH = OlderFlaggedHeight(width, out body);
                y += 10 + boxH;
            }

            if (_result.Saves.Count > _result.NewestSaves.Count)
            {
                y += 10 + 24;
            }
            return y + 20;
        }

        private void PaintRow(Graphics g, SaveInfo s, int width, int y)
        {
            int x1, x2, x3, w1, w2, w3, w4;
            Columns(width, out x1, out x2, out x3, out w1, out w2, out w3, out w4);
            int h = RowHeight(s, width);

            Color tint = Color.Empty;
            if (s.StatusKind == "bad" || s.StatusKind == "missing" || s.StatusKind == "unreadable") tint = Color.FromArgb(253, 243, 240);
            else if (s.StatusKind == "order") tint = Color.FromArgb(255, 248, 235);
            else if (s.StatusKind == "note") tint = Color.FromArgb(244, 248, 252);
            else if (s.StatusKind == "skipped") tint = Color.FromArgb(247, 247, 246);
            if (!tint.IsEmpty)
            {
                Theme.FillRound(g, new Rectangle(Pad, y, width - Pad * 2, h - 2), 9, tint);
            }

            int ty = y + 9;
            string sub = s.Character + "  \u00b7  Level " + s.Level;
            int h1 = Draw.Measure(s.SaveLabel, Theme.RowTitle, w1 - 14);
            Draw.Text(g, s.SaveLabel, Theme.RowTitle, Theme.Text, x1, ty, w1 - 12, h1 + 2);
            Draw.Text(g, sub, Theme.RowSmall, Theme.Muted, x1, ty + h1 + 2, w1 - 12, 18);

            int dh = Draw.Measure(Util.FormatDate(s.SavedAt), Theme.RowBody, w2 - 10);
            Draw.Text(g, Util.FormatDate(s.SavedAt), Theme.RowBody, Theme.TextSoft, x2, ty, w2 - 10, dh + 2);
            Draw.Text(g, Util.FormatTime(s.SavedAt), Theme.RowSmall, Theme.Muted, x2, ty + dh + 2, w2 - 10, 18);

            Draw.Text(g, s.Location, Theme.RowBody, Theme.TextSoft, x3, ty, w3 - 14, h - 14);

            Color fg, bg, border;
            SaveStatusColors(s.StatusKind, out fg, out bg, out border);
            int pillW = Draw.MeasurePill(s.StatusLabel, Theme.PillTiny, 20).Width;
            Draw.DrawPill(g, s.StatusLabel, Theme.PillTiny, fg, bg, border, x3 + w3, ty, 20);

            Color noteColor = Theme.TextSoft;
            if (s.StatusKind == "bad" || s.StatusKind == "missing" || s.StatusKind == "unreadable") noteColor = Theme.RedText;
            else if (s.StatusKind == "order") noteColor = Theme.AmberText;
            else if (s.StatusKind == "note") noteColor = Theme.BlueText;
            else if (s.StatusKind == "skipped") noteColor = Theme.Muted;
            Draw.Text(g, s.StatusNote, Theme.RowSmall, noteColor, x3 + w3 + pillW + 10, ty + 1, Math.Max(80, w4 - pillW - 10), h - 12);

            Draw.Hairline(g, Pad, y + h - 1, width - Pad * 2, Theme.Hairline);
        }

        protected override void PaintCard(Graphics g, int width)
        {
            ClearFixHits();
            List<Problem> problems = _result.ProblemsFor("saves");
            string pill;
            string kind;
            if (!_result.SavesFolderExists)
            {
                pill = problems.Count == 1 ? "1 PROBLEM" : problems.Count + " PROBLEMS";
                kind = "bad";
            }
            else if (_result.Saves.Count == 0)
            {
                pill = "NO SAVES";
                kind = "neutral";
            }
            else if (problems.Count == 0)
            {
                pill = "PASS";
                kind = "ok";
            }
            else
            {
                pill = problems.Count == 1 ? "1 PROBLEM" : problems.Count + " PROBLEMS";
                kind = "bad";
            }
            PaintCardHeader(g, width, "3", "Saves", "Newest saves, required mods, and save health", pill, kind);

            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;
            if (!_result.SavesFolderExists)
            {
                CardDraw.DrawBlocks(g, problems, Pad, y, inner, 14, AddFixHit);
                _hasToggle = false;
                _toggleRect = Rectangle.Empty;
                return;
            }
            if (problems.Count > 0)
            {
                y = CardDraw.DrawBlocks(g, problems, Pad, y, inner, 14, AddFixHit);
                y += 14;
            }
            if (_result.Saves.Count == 0)
            {
                string title = "No saves found";
                string body = "No .ess save files are in this folder. Load a save once, then click Check my mods again.";
                int boxH = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, boxH), "info", "i", title, body, Theme.BoxBody);
                _hasToggle = false;
                _toggleRect = Rectangle.Empty;
                return;
            }

            int x1, x2, x3, w1, w2, w3, w4;
            Columns(width, out x1, out x2, out x3, out w1, out w2, out w3, out w4);
            Draw.Single(g, "SAVE", Theme.TableHeader, Theme.Muted, new Rectangle(x1, y, w1 - 8, 20), Draw.SingleLeftNoEllipsis);
            Draw.Single(g, "DATE", Theme.TableHeader, Theme.Muted, new Rectangle(x2, y, w2 - 8, 20), Draw.SingleLeftNoEllipsis);
            Draw.Single(g, "LOCATION", Theme.TableHeader, Theme.Muted, new Rectangle(x3, y, w3 - 8, 20), Draw.SingleLeftNoEllipsis);
            Draw.Single(g, "STATUS", Theme.TableHeader, Theme.Muted, new Rectangle(x3 + w3, y, w4, 20), Draw.SingleLeftNoEllipsis);
            Draw.Hairline(g, Pad + 12, y + 23, width - Pad * 2 - 24, Theme.Hairline);
            y += 28;

            List<SaveInfo> rows = _showAll ? _result.Saves : _result.NewestSaves;
            foreach (SaveInfo s in rows)
            {
                PaintRow(g, s, width, y);
                y += RowHeight(s, width);
            }

            if (!_showAll && _result.OlderFlaggedSaves.Count > 0)
            {
                y += 10;
                string body;
                int boxH = OlderFlaggedHeight(width, out body);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, boxH), "warn", "!", "Older flagged saves", body, Theme.RowSmall);
                y += boxH;
            }

            _hasToggle = false;
            _toggleRect = Rectangle.Empty;
            if (_result.Saves.Count > _result.NewestSaves.Count)
            {
                y += 10;
                string text = _showAll ? "Show fewer saves" : "Show all " + _result.Saves.Count + " saves";
                int tw = Draw.MeasureSingle(text, Theme.Link);
                _toggleRect = new Rectangle(Pad + 12, y, tw + 26, 24);
                _hasToggle = true;
                using (Pen pen = new Pen(Theme.Blue, 1.7f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    float cx = _toggleRect.X + 6;
                    float cy = _toggleRect.Y + 12;
                    if (_showAll)
                    {
                        g.DrawLines(pen, new PointF[] { new PointF(cx - 4, cy + 2), new PointF(cx, cy - 2), new PointF(cx + 4, cy + 2) });
                    }
                    else
                    {
                        g.DrawLines(pen, new PointF[] { new PointF(cx - 4, cy - 2), new PointF(cx, cy + 2), new PointF(cx + 4, cy - 2) });
                    }
                }
                Draw.Single(g, text, Theme.Link, Theme.Blue, new Rectangle(_toggleRect.X + 16, _toggleRect.Y, tw + 8, 24), Draw.SingleLeftNoEllipsis);
            }
        }
    }

    // ======================================================================
    // 4. Mod files
    // ======================================================================

    public class ModFilesCard : CardBase
    {
        private readonly CheckResult _result;
        private const int RecentShown = 8;

        public ModFilesCard(CheckResult result)
        {
            _result = result;
        }

        private List<Problem> Problems()
        {
            return _result.ProblemsFor("modfiles");
        }

        private string CatalogText()
        {
            CatalogStats c = _result.Catalog;
            if (!c.Exists) return "ContentCatalog.txt was not found, so removed-mod remnants could not be checked.";
            if (!c.Parsed) return "ContentCatalog.txt could not be read. See the problem above.";
            string s = c.TotalEntries + " " + Util.Plural(c.TotalEntries, "entry", "entries") + ": " +
                c.FullyInstalled + " fully present, " + c.Partial + " partial with files still in Data, " + c.AllMissing + " with no files in Data.";
            s += " Old downloads with no files in Data are normal. Only files still in Data count as leftovers.";
            return s;
        }

        private string FoldersText()
        {
            return "Files scanned: Data " + _result.DataFileCount + " \u00b7 Mods " + _result.ModsFolderFileCount + " \u00b7 Creations " + _result.CreationsFolderFileCount + ".";
        }

        public override int ComputeHeight(int width)
        {
            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;
            List<Problem> problems = Problems();
            int shown = Math.Min(RecentShown, _result.RecentFiles.Count);

            y += 20;
            if (shown == 0)
            {
                y += Draw.Measure("No files found in Data, Mods, or Creations.", Theme.RowSmall, inner) + 6;
            }
            else
            {
                y += shown * 24 + 4;
            }

            if (problems.Count > 0)
            {
                y += 8;
                y += 20;
                y += CardDraw.MeasureBlocks(problems, inner, 12) + 12;
            }
            else
            {
                y += 4;
                string title = "No zero-byte, partial, or broken files found";
                string body = _result.Catalog.Exists ? "No leftover files from removed mods were found in Data." : "ContentCatalog.txt was not found, so catalogue remnants were not checked.";
                y += CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width) + 14;
            }

            y += 2;
            y += 20;
            y += Draw.Measure(CatalogText(), Theme.RowSmall, inner) + 6;
            y += Draw.Measure(FoldersText(), Theme.RowSmall, inner);
            return y + 22;
        }

        protected override void PaintCard(Graphics g, int width)
        {
            ClearFixHits();
            List<Problem> problems = Problems();
            string pill = problems.Count == 0 ? "PASS" : (problems.Count == 1 ? "1 PROBLEM" : problems.Count + " PROBLEMS");
            PaintCardHeader(g, width, "4", "Mod files", "Recent changes, partial files, and remnants in Data", pill, problems.Count == 0 ? "ok" : "bad");

            int inner = width - Pad * 2;
            int y = CardDraw.ContentTop;
            Draw.Single(g, "NEWEST CHANGED FILES IN DATA AND MOD FOLDERS", Theme.SubHead, Theme.Muted, new Rectangle(Pad, y, inner, 16), Draw.SingleLeftNoEllipsis);
            y += 20;

            int shown = Math.Min(RecentShown, _result.RecentFiles.Count);
            if (shown == 0)
            {
                string empty = "No files found in Data, Mods, or Creations.";
                int eh = Draw.Measure(empty, Theme.RowSmall, inner);
                Draw.Text(g, empty, Theme.RowSmall, Theme.TextSoft, Pad, y, inner, eh + 2);
                y += eh + 6;
            }
            else
            {
                int sizeW = 78;
                int dateW = 132;
                int pathW = inner - sizeW - dateW - 16;
                for (int i = 0; i < shown; i++)
                {
                    RecentFile f = _result.RecentFiles[i];
                    Draw.Single(g, f.RelativePath, Theme.RowBody, Theme.Text, new Rectangle(Pad, y, pathW, 24), Draw.SingleLeft);
                    Draw.Single(g, Util.FormatShortDateTime(f.Modified), Theme.RowSmall, Theme.Muted, new Rectangle(Pad + pathW + 8, y, dateW, 24), Draw.SingleLeftNoEllipsis);
                    Draw.Single(g, Util.FormatBytes(f.Size), Theme.RowSmall, Theme.Muted, new Rectangle(Pad + inner - sizeW, y, sizeW, 24), Draw.SingleRight);
                    y += 24;
                }
                y += 4;
            }

            if (problems.Count > 0)
            {
                y += 8;
                Draw.Single(g, "EMPTY, PARTIAL, AND LEFTOVER FILES", Theme.SubHead, Theme.Muted, new Rectangle(Pad, y, inner, 16), Draw.SingleLeftNoEllipsis);
                y += 20;
                y = CardDraw.DrawBlocks(g, problems, Pad, y, inner, 12, AddFixHit);
                y += 12;
            }
            else
            {
                y += 4;
                string title = "No zero-byte, partial, or broken files found";
                string body = _result.Catalog.Exists ? "No leftover files from removed mods were found in Data." : "ContentCatalog.txt was not found, so catalogue remnants were not checked.";
                int bh = CardDraw.MeasureIconBox(title, body, Theme.BoxBody, width);
                CardDraw.DrawIconBox(g, new Rectangle(Pad, y, inner, bh), "ok", "\u2713", title, body, Theme.BoxBody);
                y += bh + 14;
            }

            y += 2;
            Draw.Single(g, "CONTENT CATALOGUE", Theme.SubHead, Theme.Muted, new Rectangle(Pad, y, inner, 16), Draw.SingleLeftNoEllipsis);
            y += 20;
            string catalog = CatalogText();
            int ch = Draw.Measure(catalog, Theme.RowSmall, inner);
            Draw.Text(g, catalog, Theme.RowSmall, Theme.TextSoft, Pad, y, inner, ch + 2);
            y += ch + 6;
            string folders = FoldersText();
            int fh = Draw.Measure(folders, Theme.RowSmall, inner);
            Draw.Text(g, folders, Theme.RowSmall, Theme.Muted, Pad, y, inner, fh + 2);
        }
    }
}
