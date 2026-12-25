using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SkyrimModCheck
{
    public static class ReportBuilder
    {
        public static string Build(CheckResult r)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SKYRIM MOD CHECK REPORT");
            sb.AppendLine("Stability check for Skyrim Special Edition (Buffy fix helper in the app)");
            sb.AppendLine("Checked: " + Util.FormatDateTime(r.CheckedAt));
            sb.AppendLine();
            if (r.Pass)
            {
                sb.AppendLine("RESULT: PASS - Everything looks fine");
                sb.AppendLine("No load-order, save, or mod-file problems were found.");
            }
            else
            {
                sb.AppendLine("RESULT: " + r.ProblemCount + " " + Util.Plural(r.ProblemCount, "problem") + " found");
                sb.AppendLine("Buffy can fix these with you in the app. Nothing on this PC has been changed.");
            }
            sb.AppendLine();
            sb.AppendLine("FOLDERS CHECKED");
            sb.AppendLine("  Game folder:       " + Safe(r.Paths.GameFolder));
            sb.AppendLine("  Plugins.txt:       " + Safe(r.Paths.PluginsTxt) + (r.PluginsFileExists ? "" : "  [not found]"));
            sb.AppendLine("  Saves folder:      " + Safe(r.Paths.SavesFolder) + (r.SavesFolderExists ? "" : "  [not found]"));
            sb.AppendLine("  ContentCatalog:    " + Safe(r.Paths.ContentCatalog) + (r.Catalog.Exists ? "" : "  [not found]"));
            sb.AppendLine();
            sb.AppendLine("The check only read files. It did not change, move, or delete any game, mod, or save file.");
            sb.AppendLine("Buffy fixes files only inside the app, after your yes and after making a backup.");
            sb.AppendLine();

            if (!r.Pass)
            {
                sb.AppendLine("WHAT TO DO FIRST");
                sb.AppendLine("-----------------");
                for (int i = 0; i < r.Problems.Count; i++)
                {
                    Problem p = r.Problems[i];
                    sb.AppendLine((i + 1) + ". [" + p.Tag + "] " + p.Title);
                    if (!string.IsNullOrEmpty(p.Detail)) sb.AppendLine(Util.Indent("Why: " + p.Detail, "   "));
                    if (!string.IsNullOrEmpty(p.Fix)) sb.AppendLine(Util.Indent("Smallest safe fix: " + p.Fix, "   "));
                    sb.AppendLine();
                }
                if (!string.IsNullOrEmpty(r.PluginRemovalWarning))
                {
                    sb.AppendLine("PLUGIN REMOVAL WARNING");
                    sb.AppendLine("  " + r.PluginRemovalWarning);
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("SUMMARY");
                sb.AppendLine("  Everything looks fine. No action is needed.");
                sb.AppendLine();
            }

            AppendPlugins(sb, r);
            AppendOrder(sb, r);
            AppendSaves(sb, r);
            AppendModFiles(sb, r);

            sb.AppendLine("NOTES");
            sb.AppendLine("  - PASS means these checks found no problems. It cannot prove that every mod combination will run without a crash.");
            sb.AppendLine("  - Saves were read from their headers and plugin lists. The in-game state was not changed or tested.");
            sb.AppendLine("  - A save that already crashed once can still be the likely bad save even when the current order now matches.");
            sb.AppendLine("  - Send this report to Bear Bear if you want help. It contains folder paths and file names, but no passwords.");
            return sb.ToString();
        }

        private static string Safe(string s)
        {
            return string.IsNullOrEmpty(s) ? "(not set)" : s;
        }

        private static string CountWord(int count, string singular, string pluralUpper)
        {
            return count + " " + (count == 1 ? singular : pluralUpper);
        }

        private static void AppendProblemList(StringBuilder sb, CheckResult r, string section, string heading)
        {
            List<Problem> list = r.ProblemsFor(section);
            if (list.Count == 0) return;
            sb.AppendLine(heading);
            for (int i = 0; i < list.Count; i++)
            {
                Problem p = list[i];
                sb.AppendLine("  " + (i + 1) + ". [" + p.Tag + "] " + p.Title);
                if (!string.IsNullOrEmpty(p.Detail)) sb.AppendLine(Util.Indent("Why: " + p.Detail, "     "));
                if (!string.IsNullOrEmpty(p.Fix)) sb.AppendLine(Util.Indent("Smallest safe fix: " + p.Fix, "     "));
                sb.AppendLine();
            }
        }

        private static void AppendPlugins(StringBuilder sb, CheckResult r)
        {
            List<Problem> problems = r.ProblemsFor("plugins");
            sb.AppendLine("======================================================================");
            sb.AppendLine("1. PLUGINS AND LOAD ORDER - " + (problems.Count == 0 ? "PASS" : CountWord(problems.Count, "PROBLEM", "PROBLEMS")));
            sb.AppendLine("======================================================================");
            PluginSummary ps = r.Plugins;
            sb.AppendLine("Enabled mods in Plugins.txt: " + ps.EnabledModCount + " (" + ps.FullModCount + " normal, " + ps.LightModCount + " light); turned off: " + ps.DisabledCount + ".");
            if (r.DataFolderExists)
            {
                sb.AppendLine("Base game and Creation Club files present: " + ps.OfficialPresentCount + ".");
                sb.AppendLine("Active plugins checked: " + ps.ActiveTotalCount + ".");
            }
            if (problems.Count == 0 && r.DataFolderExists)
            {
                sb.AppendLine("All enabled plugin files are in Data. Every master file is present and loads before the plugin that needs it.");
            }
            else if (!r.DataFolderExists)
            {
                sb.AppendLine("Plugin files were not checked because the game folder was not found.");
            }
            sb.AppendLine();
            if (problems.Count > 0)
            {
                sb.AppendLine("Problems:");
                foreach (Problem p in problems)
                {
                    sb.AppendLine("  - [" + p.Tag + "] " + p.Title);
                    if (!string.IsNullOrEmpty(p.Detail)) sb.AppendLine(Util.Indent("Why: " + p.Detail, "      "));
                    if (!string.IsNullOrEmpty(p.Fix)) sb.AppendLine(Util.Indent("Smallest safe fix: " + p.Fix, "      "));
                }
                sb.AppendLine();
            }
            if (ps.CurrentFullNames.Count > 0 || ps.CurrentLightNames.Count > 0)
            {
                sb.AppendLine("Current enabled mod plugins:");
                sb.AppendLine("  Normal (" + ps.CurrentFullNames.Count + "): " + string.Join(" > ", ps.CurrentFullNames.ToArray()));
                sb.AppendLine("  Light (" + ps.CurrentLightNames.Count + "): " + string.Join(" > ", ps.CurrentLightNames.ToArray()));
                sb.AppendLine();
            }
        }

        private static void AppendOrder(StringBuilder sb, CheckResult r)
        {
            List<Problem> problems = r.ProblemsFor("order");
            bool mismatch = problems.Count > 0;
            sb.AppendLine("======================================================================");
            sb.AppendLine("2. CREATIONS LOAD ORDER - " + (mismatch ? problems.Count + " " + Util.Plural(problems.Count, "MISMATCH", "MISMATCHES") : "MATCH"));
            sb.AppendLine("======================================================================");
            if (r.Order.NoSaves)
            {
                sb.AppendLine("No saves were found to compare with Plugins.txt.");
            }
            else
            {
                List<string> labels = new List<string>();
                foreach (SaveInfo s in r.Order.ComparedSaves) labels.Add(s.DisplayName);
                sb.AppendLine("Newest saves checked (" + labels.Count + "): " + string.Join("; ", labels.ToArray()) + ".");
                sb.AppendLine("Current Plugins.txt order - normal plugins (" + r.Plugins.CurrentFullNames.Count + "):");
                sb.AppendLine("  " + r.Order.CurrentFullLine);
                sb.AppendLine("Current Plugins.txt order - light plugins (" + r.Plugins.CurrentLightNames.Count + "):");
                sb.AppendLine("  " + r.Order.CurrentLightLine);
                sb.AppendLine();
                if (!mismatch)
                {
                    sb.AppendLine("MATCH: The newest saves use the same plugin order as the current Plugins.txt.");
                }
                else
                {
                    sb.AppendLine("MISMATCH: At least one newest save was made with a different plugin order than Plugins.txt.");
                    sb.AppendLine("This is the prompt that says \"different Creations Load Order\". Clicking Current can crash the game.");
                    sb.AppendLine();
                    foreach (Problem p in problems)
                    {
                        sb.AppendLine("  - " + p.Title);
                        sb.AppendLine(Util.Indent("Why: " + p.Detail, "      "));
                        sb.AppendLine(Util.Indent("Smallest safe fix: " + p.Fix, "      "));
                        sb.AppendLine();
                    }
                }
                if (!string.IsNullOrEmpty(r.Order.SetDifferenceNote))
                {
                    sb.AppendLine(r.Order.SetDifferenceNote);
                }
            }
            sb.AppendLine();
        }

        private static void AppendSaves(StringBuilder sb, CheckResult r)
        {
            List<Problem> problems = r.ProblemsFor("saves");
            sb.AppendLine("======================================================================");
            sb.AppendLine("3. SAVES - " + (problems.Count == 0 ? "PASS" : CountWord(problems.Count, "PROBLEM", "PROBLEMS")));
            sb.AppendLine("======================================================================");
            sb.AppendLine("Saves folder: " + Safe(r.Paths.SavesFolder));
            sb.AppendLine("Save files found: " + r.Saves.Count);
            sb.AppendLine();

            if (problems.Count > 0)
            {
                sb.AppendLine("Save problems:");
                foreach (Problem p in problems)
                {
                    sb.AppendLine("  - [" + p.Tag + "] " + p.Title);
                    if (!string.IsNullOrEmpty(p.Detail)) sb.AppendLine(Util.Indent("Why: " + p.Detail, "      "));
                    if (!string.IsNullOrEmpty(p.Fix)) sb.AppendLine(Util.Indent("Smallest safe fix: " + p.Fix, "      "));
                    sb.AppendLine();
                }
            }
            else if (r.Saves.Count > 0)
            {
                sb.AppendLine("No save problems found.");
                sb.AppendLine();
            }

            if (r.Saves.Count > 0)
            {
                sb.AppendLine("NEWEST SAVES");
                sb.AppendLine("------------");
                foreach (SaveInfo s in r.Saves.Take(10))
                {
                    sb.AppendLine(SaveLine(s));
                }
                sb.AppendLine();

                List<SaveInfo> flagged = r.Saves.Where(s => s.Flagged).ToList();
                sb.AppendLine("FLAGGED SAVES (ALL AGES)");
                sb.AppendLine("------------------------");
                if (flagged.Count == 0)
                {
                    sb.AppendLine("  None.");
                }
                else
                {
                    foreach (SaveInfo s in flagged)
                    {
                        sb.AppendLine("  - " + SaveLine(s));
                    }
                }
                sb.AppendLine();

                sb.AppendLine("ALL SAVES (NEWEST FIRST)");
                sb.AppendLine("------------------------");
                int n = 1;
                foreach (SaveInfo s in r.Saves)
                {
                    sb.AppendLine("  " + (n++).ToString().PadLeft(2) + ". " + SaveLine(s) + "  [" + s.FileName + "]");
                }
                sb.AppendLine();
            }
            else if (r.SavesFolderExists)
            {
                sb.AppendLine("No .ess save files were found in the Saves folder.");
                sb.AppendLine();
            }
        }

        private static string SaveLine(SaveInfo s)
        {
            string when = s.SavedAt == DateTime.MinValue ? "Unknown date" : Util.FormatDateTime(s.SavedAt);
            string loc = string.IsNullOrEmpty(s.Location) ? "Unknown location" : s.Location;
            return s.DisplayName + " | Lvl " + s.Level + " | " + when + " | " + loc + " | " + s.StatusLabel + ": " + s.StatusNote;
        }

        private static void AppendModFiles(StringBuilder sb, CheckResult r)
        {
            List<Problem> problems = r.ProblemsFor("modfiles");
            sb.AppendLine("======================================================================");
            sb.AppendLine("4. MOD FILES - " + (problems.Count == 0 ? "PASS" : CountWord(problems.Count, "PROBLEM", "PROBLEMS")));
            sb.AppendLine("======================================================================");
            sb.AppendLine("Data files: " + r.DataFileCount + " | Mods folder files: " + r.ModsFolderFileCount + " | Creations folder files: " + r.CreationsFolderFileCount + ".");
            sb.AppendLine();

            sb.AppendLine("NEWEST CHANGED FILES IN DATA AND MOD FOLDERS (TOP 12)");
            sb.AppendLine("-----------------------------------------------------");
            if (r.RecentFiles.Count == 0)
            {
                sb.AppendLine("  No files found.");
            }
            else
            {
                foreach (RecentFile f in r.RecentFiles.Take(12))
                {
                    sb.AppendLine("  " + Util.FormatDateTime(f.Modified).PadRight(27) + Util.FormatBytes(f.Size).PadLeft(10) + "   " + f.RelativePath);
                }
            }
            sb.AppendLine();

            AppendProblemList(sb, r, "modfiles", "Empty, partial, leftover, or catalogue problems:");

            sb.AppendLine("CONTENT CATALOGUE");
            sb.AppendLine("-----------------");
            if (!r.Catalog.Exists)
            {
                sb.AppendLine("  ContentCatalog.txt was not found. Catalogue remnants were not checked.");
            }
            else if (!r.Catalog.Parsed)
            {
                sb.AppendLine("  ContentCatalog.txt could not be parsed: " + r.Catalog.ParseError);
            }
            else
            {
                sb.AppendLine("  Entries: " + r.Catalog.TotalEntries + " total | " + r.Catalog.FullyInstalled + " fully present | " + r.Catalog.Partial + " partial (files left in Data) | " + r.Catalog.AllMissing + " with no files in Data.");
                sb.AppendLine("  ContentCatalog.txt keeps records of old downloads. Missing entries with no files in Data are normal.");
                sb.AppendLine("  Only entries with files still left in Data are counted as leftovers.");
                if (r.PartialCatalogEntries.Count > 0)
                {
                    sb.AppendLine("  Leftover catalogue entries:");
                    foreach (CatalogEntry e in r.PartialCatalogEntries)
                    {
                        List<string> present = e.Files.Where(f => r.LeftoverCatalogFiles.Any(x => x.Equals(f, StringComparison.OrdinalIgnoreCase))).ToList();
                        sb.AppendLine("    - " + e.Title + " -> leftover: " + string.Join(", ", present.ToArray()));
                    }
                }
            }
            sb.AppendLine();

            if (r.PartialFiles.Count == 0)
            {
                sb.AppendLine("No zero-byte, partial, or broken mod or save files were found.");
                sb.AppendLine();
            }
        }
    }
}
