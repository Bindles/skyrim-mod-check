using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SkyrimModCheck
{
    public static class Util
    {
        public static readonly CultureInfo English = CultureInfo.InvariantCulture;

        public static string Plural(int count, string singular, string plural)
        {
            return count == 1 ? singular : plural;
        }

        public static string Plural(int count, string singular)
        {
            return count == 1 ? singular : singular + "s";
        }

        public static string JoinLimited(IList<string> names, int max)
        {
            if (names == null || names.Count == 0) return "";
            if (names.Count <= max) return string.Join(", ", names.ToArray());
            string first = string.Join(", ", names.Take(max).ToArray());
            return first + ", +" + (names.Count - max) + " more";
        }

        public static string JoinWithQuotes(IList<string> names, int max)
        {
            if (names == null || names.Count == 0) return "";
            List<string> quoted = new List<string>();
            int count = Math.Min(max, names.Count);
            for (int i = 0; i < count; i++)
            {
                quoted.Add("\"" + names[i] + "\"");
                if (i == count - 1) break;
            }
            string s = string.Join(", ", quoted.ToArray());
            if (names.Count > max) s += " and " + (names.Count - max) + " more";
            return s;
        }

        public static string FormatDate(DateTime dt)
        {
            return dt.ToString("MMM d, yyyy", English);
        }

        public static string FormatTime(DateTime dt)
        {
            return dt.ToString("h:mm tt", English);
        }

        public static string FormatDateTime(DateTime dt)
        {
            return dt.ToString("MMM d, yyyy 'at' h:mm tt", English);
        }

        public static string FormatShortDateTime(DateTime dt)
        {
            return dt.ToString("MMM d 'at' h:mm tt", English);
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes < 1024) return bytes.ToString("N0", English) + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024) return kb.ToString(kb < 10 ? "0.0" : "0", English) + " KB";
            double mb = kb / 1024.0;
            if (mb < 1024) return mb.ToString(mb < 10 ? "0.0" : "0", English) + " MB";
            double gb = mb / 1024.0;
            return gb.ToString("0.00", English) + " GB";
        }

        public static string TimeSpanWords(TimeSpan span)
        {
            double absMinutes = Math.Abs(span.TotalMinutes);
            if (absMinutes < 1) return "less than a minute";
            if (absMinutes < 60)
            {
                int m = (int)Math.Round(absMinutes);
                if (m >= 60) m = 59;
                return m + " " + Plural(m, "minute");
            }
            double absHours = absMinutes / 60.0;
            if (absHours < 24)
            {
                int h = (int)Math.Round(absHours);
                if (h >= 24) h = 23;
                return h + " " + Plural(h, "hour");
            }
            double absDays = absHours / 24.0;
            int d = (int)Math.Round(absDays);
            return d + " " + Plural(d, "day");
        }

        public static string Indent(string text, string indent)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.AppendLine();
                sb.Append(indent).Append(lines[i]);
            }
            return sb.ToString();
        }
    }
}
