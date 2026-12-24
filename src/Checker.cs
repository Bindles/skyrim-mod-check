using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace SkyrimModCheck
{
    /// <summary>
    /// Runs all checks using read-only file access.
    /// </summary>
    public static class Checker
    {
        public const int TopOrderSaveCount = 5;
        public const int NewestSaveRows = 8;

        private static readonly string[] BaseMasters = new string[]
        {
            "Skyrim.esm", "Update.esm", "Dawnguard.esm", "HearthFires.esm", "Dragonborn.esm"
        };

        private static readonly string[] PartialExtensions = new string[]
        {
            ".tmp", ".part", ".partial", ".crdownload", ".download"
        };

        private static readonly HashSet<string> StopTitleWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "for", "with", "from", "pack", "plus", "addon", "add", "new", "home", "house",
            "player", "family", "keep", "manor", "castle", "palace", "cottage", "village", "town", "fully",
            "restored", "rebuilt", "expanded", "better", "more", "edition", "special", "version", "collection",
            "armor", "armour", "clothes", "outfit", "outfits", "weapon", "weapons", "sword", "quest", "follower",
            "followers", "horse", "dogs", "dragon", "skyrim", "solstheim", "all", "aio", "optimized", "xbox",
            "mod", "mods", "your", "you", "this", "that", "very", "mini", "tiny", "quality", "texture",
            "textures", "retexture", "overhaul", "remastered", "complete", "ultimate", "deluxe", "bundle",
            "set", "kit", "tools", "relic", "loot", "business", "buy", "gift", "room", "fort", "best", "one"
        };

        private class OrderGroup
        {
            public OrderMismatch First;
            public List<SaveInfo> Saves = new List<SaveInfo>();
            public string Key;
        }

        private class RiskInfo
        {
            public SaveInfo Save;
            public int Score;
            public bool HasRecent;
            public bool AnyLocationMatch;
            public string EntryTitle;
            public DateTime FileTime;
            public TimeSpan Diff;
            public bool ChangedBefore;
            public bool OrderMismatch;
        }

        public static CheckResult Run(AppPaths paths)
        {
            CheckResult r = new CheckResult();
            r.CheckedAt = DateTime.Now;
            r.Paths = paths;

            r.DataFolderExists = SafeDirectoryExists(paths.DataFolder);
            r.PluginsFileExists = SafeFileExists(paths.PluginsTxt);
            r.SavesFolderExists = SafeDirectoryExists(paths.SavesFolder);

            if (!r.DataFolderExists)
            {
                AddProblem(r, Severity.Critical, "plugins", "FOLDER",
                    "Skyrim game folder not found",
                    "Could not find the Data folder at: " + (paths.DataFolder ?? "(not set)"),
                    "Click Folders... and choose your Skyrim Special Edition folder (the one that contains Data).");
            }
            if (!r.PluginsFileExists)
            {
                AddProblem(r, Severity.Critical, "plugins", "FOLDER",
                    "Plugins.txt not found",
                    "Could not find Plugins.txt at: " + (paths.PluginsTxt ?? "(not set)"),
                    "Run Skyrim once, or click Folders... and choose your Plugins.txt file.");
            }
            if (!r.SavesFolderExists)
            {
                AddProblem(r, Severity.Critical, "saves", "FOLDER",
                    "Saves folder not found",
                    "Could not find the Saves folder at: " + (paths.SavesFolder ?? "(not set)"),
                    "Click Folders... and choose your Skyrim Special Edition Saves folder.");
            }

            Dictionary<string, FileInfo> dataTop = ReadTopLevelFiles(paths.DataFolder);
            CheckPlugins(r, paths, dataTop);

            Dictionary<string, List<CatalogEntry>> catalogByFile;
            List<CatalogEntry> catalogEntries = ReadCatalog(r, paths, dataTop, out catalogByFile);

            List<SaveInfo> saves;
            if (r.SavesFolderExists)
            {
                saves = ParseSaves(r, paths.SavesFolder);
            }
            else
            {
                saves = new List<SaveInfo>();
            }
            r.Saves = saves;

            AnalyzeSaves(r, dataTop, catalogEntries, catalogByFile);
            CheckModFiles(r, paths, dataTop);
            FinalizeResult(r);
            return r;
        }

        private static void AddProblem(CheckResult r, Severity severity, string section, string tag, string title, string detail, string fix)
        {
            Problem p = new Problem();
            p.Severity = severity;
            p.Section = section;
            p.Tag = tag;
            p.Title = title;
            p.Detail = detail ?? "";
            p.Fix = fix ?? "";
            r.Problems.Add(p);
        }

        private static void FinalizeResult(CheckResult r)
        {
            r.ProblemCount = r.Problems.Count;
            r.Pass = r.ProblemCount == 0;
            if (r.Pass)
            {
                r.Headline = "PASS";
                r.Subheadline = "Everything looks fine";
            }
            else
            {
                r.Headline = r.ProblemCount + " " + Util.Plural(r.ProblemCount, "problem") + " found";
                r.Subheadline = "Do these small fixes first. Nothing on your PC has been changed.";
            }
        }

        // ------------------------------------------------------------------
        // Plugins and load order
        // ------------------------------------------------------------------

        private static void CheckPlugins(CheckResult r, AppPaths paths, Dictionary<string, FileInfo> dataTop)
        {
            PluginSummary s = r.Plugins;
            string readError;
            List<PluginsTxtEntry> entries = PluginParser.ReadPluginsTxt(paths.PluginsTxt, out readError);
            if (r.PluginsFileExists && readError.Length > 0)
            {
                AddProblem(r, Severity.Critical, "plugins", "PLUGINS.TXT",
                    "Plugins.txt could not be read",
                    readError,
                    "Open Skyrim once so it can rewrite the file, or check that Plugins.txt is not locked by another program.");
                return;
            }

            s.EnabledModCount = entries.Count(e => e.Enabled);
            s.DisabledCount = entries.Count(e => !e.Enabled);
            if (!r.DataFolderExists || !r.PluginsFileExists)
            {
                return;
            }

            foreach (string baseName in BaseMasters)
            {
                RegisterDisplay(s, baseName, baseName);
                s.AutoOfficialKeys.Add(baseName.ToLowerInvariant());
            }
            s.AutoOfficialKeys.Add("_resourcepack.esl");
            RegisterDisplay(s, "_ResourcePack.esl", "_ResourcePack.esl");

            List<string> ccc = new List<string>();
            if (SafeFileExists(paths.SkyrimCcc))
            {
                try
                {
                    foreach (string raw in File.ReadAllLines(paths.SkyrimCcc))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        ccc.Add(line);
                        RegisterDisplay(s, line, line);
                        s.AutoOfficialKeys.Add(line.ToLowerInvariant());
                    }
                }
                catch
                {
                }
            }

            foreach (KeyValuePair<string, FileInfo> kv in dataTop)
            {
                if (!PluginParser.IsPluginName(kv.Key)) continue;
                string key = kv.Key.ToLowerInvariant();
                if (key.StartsWith("cc") || key == "_resourcepack.esl")
                {
                    RegisterDisplay(s, key, kv.Value.Name);
                    s.AutoOfficialKeys.Add(key);
                }
            }

            foreach (string baseName in BaseMasters)
            {
                string key = baseName.ToLowerInvariant();
                if (!dataTop.ContainsKey(key))
                {
                    s.MissingOfficialNames.Add(key);
                    AddProblem(r, Severity.Critical, "plugins", "BASE MISSING",
                        "Base game file " + baseName + " is missing",
                        "Skyrim needs " + baseName + ", but it is not in Data.",
                        "In Steam, right-click Skyrim Special Edition, choose Properties, Installed Files, then Verify integrity of game files.");
                }
            }
            foreach (string cccName in ccc)
            {
                string key = cccName.ToLowerInvariant();
                if (!dataTop.ContainsKey(key) && !s.MissingOfficialNames.Contains(key))
                {
                    s.MissingOfficialNames.Add(key);
                    AddProblem(r, Severity.Critical, "plugins", "CREATION MISSING",
                        "Official Creation " + cccName + " is missing",
                        "Skyrim.ccc lists " + cccName + ", but its file is not in Data.",
                        "Open Skyrim and let Creations download it again, or use Verify integrity of game files in Steam.");
                }
            }

            foreach (PluginsTxtEntry entry in entries)
            {
                string key = entry.Name.ToLowerInvariant();
                string filePath = dataTop.ContainsKey(key)
                    ? dataTop[key].FullName
                    : Path.Combine(paths.DataFolder, entry.Name);
                PluginRow row = PluginParser.ParsePlugin(filePath, entry.Name, entry.Enabled);
                row.IsBase = BaseMasters.Any(b => b.Equals(entry.Name, StringComparison.OrdinalIgnoreCase));
                row.IsAutoOfficial = s.AutoOfficialKeys.Contains(key);
                s.Rows.Add(row);
                RegisterDisplay(s, entry.Name, entry.Name);
                if (entry.Enabled)
                {
                    s.DisplayNameByKey[key] = entry.Name;
                }
            }

            List<PluginRow> enabledRows = s.Rows.Where(x => x.Enabled).ToList();
            Dictionary<string, PluginRow> enabledByKey = new Dictionary<string, PluginRow>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> fullIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> lightIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (PluginRow row in s.Rows)
            {
                if (!row.Enabled) continue;
                s.EnabledOrderNames.Add(row.Name);
                s.EnabledModKeys.Add(row.NameKey);
                enabledByKey[row.NameKey] = row;
                if (row.IsLight)
                {
                    lightIndex[row.NameKey] = s.CurrentLightKeys.Count;
                    s.CurrentLightKeys.Add(row.NameKey);
                    s.CurrentLightNames.Add(row.Name);
                }
                else
                {
                    fullIndex[row.NameKey] = s.CurrentFullKeys.Count;
                    s.CurrentFullKeys.Add(row.NameKey);
                    s.CurrentFullNames.Add(row.Name);
                }
            }
            s.FullModCount = s.CurrentFullKeys.Count;
            s.LightModCount = s.CurrentLightKeys.Count;
            s.OfficialPresentCount = s.AutoOfficialKeys.Count(k => dataTop.ContainsKey(k));
            s.ActiveTotalCount = s.OfficialPresentCount + s.EnabledModCount;

            HashSet<string> seenMasterProblems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (PluginRow row in enabledRows)
            {
                if (!row.Exists)
                {
                    AddProblem(r, Severity.Critical, "plugins", "PLUGIN MISSING",
                        row.Name + " is enabled, but its file is missing",
                        "Plugins.txt has *" + row.Name + ", but there is no " + row.Name + " in Data.",
                        "Download " + row.Name + " again in Creations, or turn it off in Creations. Check your saves before you remove it.");
                    continue;
                }
                if (!row.HeaderValid)
                {
                    AddProblem(r, Severity.Critical, "plugins", "PLUGIN BROKEN",
                        row.Name + " is damaged or incomplete",
                        row.Error,
                        "Download the mod that owns " + row.Name + " again in Creations. Do not load a save that needs it until it is replaced.");
                    continue;
                }

                foreach (string master in row.Masters)
                {
                    string mk = master.ToLowerInvariant();
                    if (mk == row.NameKey) continue;
                    string pairKey = row.NameKey + "|" + mk;
                    if (seenMasterProblems.Contains(pairKey)) continue;

                    if (s.AutoOfficialKeys.Contains(mk))
                    {
                        if (dataTop.ContainsKey(mk)) continue;
                        if (s.MissingOfficialNames.Contains(mk)) continue;
                        seenMasterProblems.Add(pairKey);
                        AddProblem(r, Severity.Critical, "plugins", "MASTER MISSING",
                            row.Name + " needs a missing master: " + master,
                            master + " is not in Data. " + row.Name + " cannot load without it.",
                            "Re-download " + master + " (or verify the game files in Steam), or turn " + row.Name + " off in Creations.");
                        continue;
                    }

                    PluginRow masterRow;
                    if (enabledByKey.TryGetValue(mk, out masterRow))
                    {
                        if (!masterRow.Exists || !masterRow.HeaderValid)
                        {
                            // The missing or broken master itself is already a problem above.
                            continue;
                        }
                        if (masterRow.IsLight == row.IsLight)
                        {
                            int mi = masterRow.IsLight ? lightIndex[mk] : fullIndex[mk];
                            int pi = row.IsLight ? lightIndex[row.NameKey] : fullIndex[row.NameKey];
                            if (mi >= pi)
                            {
                                seenMasterProblems.Add(pairKey);
                                AddProblem(r, Severity.Critical, "plugins", "MASTER ORDER",
                                    master + " loads after " + row.Name,
                                    row.Name + " needs " + master + " to load first, but Plugins.txt puts " + master + " below " + row.Name + ".",
                                    "In Creations, move " + master + " above " + row.Name + ". Then click Check my mods again.");
                            }
                        }
                        continue;
                    }

                    if (dataTop.ContainsKey(mk))
                    {
                        seenMasterProblems.Add(pairKey);
                        AddProblem(r, Severity.Critical, "plugins", "MASTER OFF",
                            row.Name + " needs " + master + ", but it is turned off",
                            master + " is in Data, but it is not turned on in Plugins.txt.",
                            "Turn " + master + " on in Creations and put it above " + row.Name + ", or turn " + row.Name + " off. Check your saves first.");
                        continue;
                    }

                    seenMasterProblems.Add(pairKey);
                    bool masterListedOff = s.Rows.Any(x => !x.Enabled && x.NameKey == mk);
                    AddProblem(r, Severity.Critical, "plugins", "MASTER MISSING",
                        row.Name + " needs a missing master: " + master,
                        master + " is not in Data" + (masterListedOff ? " (it is listed as turned off in Plugins.txt)." : ".") + " " + row.Name + " cannot load without it.",
                        "Reinstall the mod that owns " + master + ", or turn " + row.Name + " off in Creations. Do not remove other plugins: saves may need them.");
                }
            }
        }

        private static void RegisterDisplay(PluginSummary s, string key, string display)
        {
            string k = (key ?? "").ToLowerInvariant();
            if (k.Length == 0) return;
            if (!s.DisplayNameByKey.ContainsKey(k) || !string.IsNullOrEmpty(display))
            {
                s.DisplayNameByKey[k] = display;
            }
        }

        // ------------------------------------------------------------------
        // ContentCatalog.txt
        // ------------------------------------------------------------------

        private static List<CatalogEntry> ReadCatalog(CheckResult r, AppPaths paths, Dictionary<string, FileInfo> dataTop, out Dictionary<string, List<CatalogEntry>> byFile)
        {
            byFile = new Dictionary<string, List<CatalogEntry>>(StringComparer.OrdinalIgnoreCase);
            List<CatalogEntry> entries = new List<CatalogEntry>();
            string catalogPath = paths.ContentCatalog;
            if (string.IsNullOrEmpty(catalogPath) || !SafeFileExists(catalogPath))
            {
                r.Catalog.Exists = false;
                return entries;
            }

            r.Catalog.Exists = true;
            try
            {
                string text = File.ReadAllText(catalogPath);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = 10 * 1024 * 1024;
                Dictionary<string, object> root = ser.DeserializeObject(text) as Dictionary<string, object>;
                if (root == null) throw new Exception("The catalogue is not a JSON object.");

                HashSet<string> leftoverKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, object> kv in root)
                {
                    Dictionary<string, object> obj = kv.Value as Dictionary<string, object>;
                    if (obj == null) continue;
                    object filesObj;
                    if (!obj.TryGetValue("Files", out filesObj)) continue;
                    IEnumerable fileEnum = filesObj as IEnumerable;
                    if (fileEnum == null || filesObj is string) continue;

                    CatalogEntry entry = new CatalogEntry();
                    foreach (object item in fileEnum)
                    {
                        string f = item as string;
                        if (!string.IsNullOrEmpty(f)) entry.Files.Add(f);
                    }
                    if (entry.Files.Count == 0) continue;

                    object titleObj;
                    if (obj.TryGetValue("Title", out titleObj)) entry.Title = titleObj as string ?? "";
                    if (string.IsNullOrEmpty(entry.Title)) entry.Title = kv.Key;
                    object tsObj;
                    if (obj.TryGetValue("Timestamp", out tsObj))
                    {
                        try { entry.Timestamp = Convert.ToInt64(tsObj); } catch { }
                    }
                    entries.Add(entry);

                    foreach (string f in entry.Files)
                    {
                        List<CatalogEntry> list;
                        if (!byFile.TryGetValue(f, out list))
                        {
                            list = new List<CatalogEntry>();
                            byFile[f] = list;
                        }
                        list.Add(entry);
                    }

                    int missing = 0;
                    foreach (string f in entry.Files)
                    {
                        if (!dataTop.ContainsKey(f.ToLowerInvariant())) missing++;
                    }

                    r.Catalog.TotalEntries++;
                    if (missing == 0)
                    {
                        r.Catalog.FullyInstalled++;
                    }
                    else if (missing == entry.Files.Count)
                    {
                        r.Catalog.AllMissing++;
                    }
                    else
                    {
                        r.Catalog.Partial++;
                        r.PartialCatalogEntries.Add(entry);
                        foreach (string f in entry.Files)
                        {
                            string key = f.ToLowerInvariant();
                            if (dataTop.ContainsKey(key) && leftoverKeys.Add(key))
                            {
                                r.LeftoverCatalogFiles.Add(f);
                            }
                        }
                    }
                }
                r.Catalog.Parsed = true;
                r.Catalog.MissingTrackerEntries = r.Catalog.AllMissing;
            }
            catch (Exception ex)
            {
                r.Catalog.Parsed = false;
                r.Catalog.ParseError = ex.Message;
                AddProblem(r, Severity.Warning, "modfiles", "CATALOGUE",
                    "ContentCatalog.txt could not be read",
                    "The Creation catalogue could not be checked: " + ex.Message,
                    "Open Skyrim once so it can rewrite the file. If your mods work, you can ignore this.");
            }
            return entries;
        }

        // ------------------------------------------------------------------
        // Saves and load order
        // ------------------------------------------------------------------

        private static List<SaveInfo> ParseSaves(CheckResult r, string savesFolder)
        {
            List<SaveInfo> saves = new List<SaveInfo>();
            try
            {
                foreach (string file in Directory.GetFiles(savesFolder, "*", SearchOption.TopDirectoryOnly))
                {
                    if (!file.EndsWith(".ess", StringComparison.OrdinalIgnoreCase)) continue;
                    saves.Add(SaveParser.ParseFile(file));
                }
            }
            catch (Exception ex)
            {
                AddProblem(r, Severity.Critical, "saves", "FOLDER",
                    "Saves folder could not be read",
                    "Could not list the saves in " + savesFolder + ": " + ex.Message,
                    "Click Folders... and choose the Saves folder again, or check its permissions.");
            }
            saves.Sort(delegate(SaveInfo a, SaveInfo b)
            {
                int c = b.SavedAt.CompareTo(a.SavedAt);
                if (c != 0) return c;
                return string.Compare(a.FileName, b.FileName, StringComparison.OrdinalIgnoreCase);
            });
            return saves;
        }

        private static void AnalyzeSaves(CheckResult r, Dictionary<string, FileInfo> dataTop, List<CatalogEntry> catalogEntries, Dictionary<string, List<CatalogEntry>> catalogByFile)
        {
            PluginSummary ps = r.Plugins;
            HashSet<string> currentFullSet = new HashSet<string>(ps.CurrentFullKeys, StringComparer.OrdinalIgnoreCase);
            HashSet<string> currentLightSet = new HashSet<string>(ps.CurrentLightKeys, StringComparer.OrdinalIgnoreCase);
            HashSet<string> enabledSet = new HashSet<string>(ps.EnabledModKeys, StringComparer.OrdinalIgnoreCase);

            Dictionary<SaveInfo, OrderMismatch> mismatchesBySave = new Dictionary<SaveInfo, OrderMismatch>();

            foreach (SaveInfo s in r.Saves)
            {
                if (!s.HeaderRead || !s.PluginsRead) continue;

                HashSet<string> saveKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string p in s.AllPlugins()) saveKeys.Add(p.ToLowerInvariant());

                // Required plugins that are gone or turned off.
                foreach (string p in s.AllPlugins())
                {
                    string key = p.ToLowerInvariant();
                    if (!dataTop.ContainsKey(key))
                    {
                        AddUnique(s.MissingPlugins, p);
                    }
                    else if (!ps.AutoOfficialKeys.Contains(key) && !enabledSet.Contains(key))
                    {
                        AddUnique(s.DisabledPlugins, p);
                    }
                }

                // Current mods that did not exist when this save was made.
                foreach (string name in ps.EnabledOrderNames)
                {
                    string key = name.ToLowerInvariant();
                    if (!saveKeys.Contains(key)) AddUnique(s.AddedMods, name);
                }

                // Compare the relative order of shared mod plugins.
                OrderMismatch mismatch = CompareOrder(s, ps, currentFullSet, currentLightSet, saveKeys);
                if (mismatch != null)
                {
                    s.CommonOrderMatches = false;
                    s.OrderMismatchDetail = mismatch.Detail;
                    mismatchesBySave[s] = mismatch;
                }
                else
                {
                    s.CommonOrderMatches = true;
                    s.OrderMismatchDetail = "";
                }
            }

            List<SaveInfo> top = r.Saves.Take(TopOrderSaveCount).ToList();
            foreach (SaveInfo ts in top) ts.TopOrderSave = true;
            r.Order.ComparedSaves = top;
            r.Order.NoSaves = r.Saves.Count == 0;
            r.Order.CurrentFullLine = ps.CurrentFullNames.Count > 0 ? string.Join(" > ", ps.CurrentFullNames.ToArray()) : "(none)";
            r.Order.CurrentLightLine = ps.CurrentLightNames.Count > 0 ? string.Join(" > ", ps.CurrentLightNames.ToArray()) : "(none)";

            // 1. Load order mismatches in the newest saves. Saves with the same difference are grouped.
            List<OrderGroup> orderGroups = new List<OrderGroup>();
            foreach (SaveInfo s in top)
            {
                OrderMismatch om;
                if (!mismatchesBySave.TryGetValue(s, out om)) continue;
                r.Order.Mismatches.Add(om);
                string key = om.Detail + "|" + om.GroupName + "|" + om.SavePlugin + "|" + om.CurrentPlugin;
                OrderGroup group = null;
                foreach (OrderGroup g in orderGroups)
                {
                    if (g.Key == key) { group = g; break; }
                }
                if (group == null)
                {
                    group = new OrderGroup();
                    group.First = om;
                    group.Key = key;
                    orderGroups.Add(group);
                }
                group.Saves.Add(s);
            }
            foreach (OrderGroup g in orderGroups)
            {
                List<string> names = g.Saves.Select(x => x.DisplayName).ToList();
                string title = g.Saves.Count == 1
                    ? g.Saves[0].DisplayName + " was made with a different plugin order"
                    : g.Saves.Count + " newest saves were made with a different plugin order";
                string detail = g.First.Detail;
                if (g.Saves.Count > 1) detail += " Affected saves: " + string.Join("; ", names.ToArray()) + ".";
                detail += " This causes the \"different Creations Load Order\" prompt and can crash the game if the player clicks Current.";
                string fix = g.Saves.Count == 1
                    ? g.First.Fix
                    : "In Creations, align the order with your newest saves, or load a save that matches Plugins.txt. Then click Check my mods again.";
                AddProblem(r, Severity.Critical, "order", "LOAD ORDER MISMATCH", title, detail, fix);
            }

            // 2. Different mod list but same shared order: a note, not a load-order mismatch.
            List<string> setNotes = new List<string>();
            foreach (SaveInfo s in top)
            {
                if (!s.HeaderRead || !s.PluginsRead) continue;
                if (!s.CommonOrderMatches) continue;
                if (!s.NeedsRemovedPlugins && s.AddedMods.Count == 0) continue;
                List<string> bits = new List<string>();
                if (s.NeedsRemovedPlugins)
                {
                    List<string> req = new List<string>();
                    req.AddRange(s.MissingPlugins);
                    req.AddRange(s.DisabledPlugins);
                    bits.Add("needs " + Util.JoinLimited(req, 2));
                }
                if (s.AddedMods.Count > 0)
                {
                    bits.Add("has no " + Util.JoinLimited(s.AddedMods, 2));
                }
                setNotes.Add(s.DisplayName + ": " + string.Join(", ", bits.ToArray()));
            }
            if (setNotes.Count > 0)
            {
                r.Order.SetDifferenceNote = "Different mod list, same order: " + string.Join("; ", setNotes.ToArray()) + ". Shared plugins are in the same order. See Saves below.";
            }

            // 3. Unreadable saves.
            foreach (SaveInfo s in r.Saves)
            {
                if (s.HeaderRead && s.PluginsRead) continue;
                string title = s.SaveLabel + " could not be read fully";
                string detail = s.FileName + ": " + (string.IsNullOrEmpty(s.ReadError) ? "Unknown read error." : s.ReadError);
                AddProblem(r, Severity.Warning, "saves", "SAVE UNREADABLE",
                    title, detail,
                    "Do not load this save. Try another save, or check that your game is up to date.");
            }

            // 4. The likely bad save.
            List<CatalogEntry> installedEntries = BuildInstalledCatalog(catalogEntries, dataTop);
            RiskInfo bestRisk = PickLikelyBadSave(top, installedEntries, dataTop);
            if (bestRisk != null)
            {
                SaveInfo bad = bestRisk.Save;
                bad.LikelyBad = true;
                bad.LikelyReason = BuildRiskReason(bestRisk);
                bad.LikelyShort = BuildRiskShort(bestRisk);

                SaveInfo alt = FindSafeAlternative(r, bad);
                string fix;
                if (alt != null)
                {
                    fix = "Load " + alt.DisplayName + " first. If you need " + bad.SaveLabel + ", keep the mods it uses at the same versions and load order. If it still crashes, try another save.";
                }
                else
                {
                    fix = "Try the newest save that matches your current load order. If every save crashes, restore the plugin order this save was made with.";
                }
                AddProblem(r, Severity.Critical, "saves", "LIKELY BAD SAVE",
                    bad.DisplayName + " is the likely bad save",
                    bad.LikelyReason, fix);
            }

            // 5. Newest saves that need removed or turned-off plugins.
            foreach (SaveInfo s in top)
            {
                if (!s.HeaderRead || !s.PluginsRead) continue;
                if (!s.NeedsRemovedPlugins) continue;

                List<string> req = new List<string>();
                req.AddRange(s.MissingPlugins);
                req.AddRange(s.DisabledPlugins);
                bool hasMissing = s.MissingPlugins.Count > 0;
                string tag = hasMissing ? (req.Count == 1 ? "MISSING PLUGIN" : "MISSING PLUGINS") : (req.Count == 1 ? "PLUGIN TURNED OFF" : "PLUGINS TURNED OFF");
                string title;
                if (hasMissing)
                {
                    title = s.DisplayName + (req.Count == 1 ? " needs a removed plugin" : " needs " + req.Count + " removed plugins");
                }
                else
                {
                    title = s.DisplayName + (req.Count == 1 ? " needs a plugin that is turned off" : " needs " + req.Count + " plugins that are turned off");
                }

                List<string> catalogTitles = new List<string>();
                foreach (string missing in s.MissingPlugins)
                {
                    List<CatalogEntry> ce;
                    if (catalogByFile.TryGetValue(missing, out ce))
                    {
                        foreach (CatalogEntry e in ce)
                        {
                            if (!string.IsNullOrEmpty(e.Title) && !catalogTitles.Contains(e.Title)) catalogTitles.Add(e.Title);
                        }
                    }
                }

                string detail = s.SaveLabel + " (" + s.Character + ", " + s.Location + ", " + Util.FormatDate(s.SavedAt) + ") was made with " + Util.JoinLimited(req, 3) + ". ";
                if (hasMissing)
                {
                    detail += (req.Count == 1 ? "That plugin file is" : "Those plugin files are") + " not installed in Data.";
                }
                if (s.DisabledPlugins.Count > 0)
                {
                    detail += (hasMissing ? " " : "") + "It is turned off in Plugins.txt.";
                }
                if (catalogTitles.Count > 0)
                {
                    detail += " ContentCatalog.txt still lists " + Util.JoinWithQuotes(catalogTitles, 2) + ".";
                }
                if (s.AddedMods.Count > 0)
                {
                    detail += " It was also made before " + Util.JoinLimited(s.AddedMods, 3) + (s.AddedMods.Count == 1 ? " was" : " were") + " added.";
                }

                string installPhrase;
                if (hasMissing && s.DisabledPlugins.Count == 0 && req.Count == 1 && catalogTitles.Count == 1)
                {
                    installPhrase = "reinstall \"" + catalogTitles[0] + "\" in Creations";
                }
                else if (hasMissing && s.DisabledPlugins.Count == 0)
                {
                    installPhrase = "reinstall " + Util.JoinLimited(req, 2) + " in Creations";
                }
                else if (!hasMissing)
                {
                    installPhrase = "turn " + Util.JoinLimited(req, 2) + " back on in Creations";
                }
                else
                {
                    installPhrase = "reinstall or turn on " + Util.JoinLimited(req, 2) + " in Creations";
                }

                SaveInfo alt = FindSafeAlternative(r, s);
                string fix;
                if (alt != null)
                {
                    fix = "Load " + alt.SaveLabel + " instead. If you need " + s.SaveLabel + ", " + installPhrase + ". Do not remove more plugins: " + s.SaveLabel + " still needs " + Util.JoinLimited(req, 2) + ".";
                }
                else
                {
                    fix = "If you need " + s.SaveLabel + ", " + installPhrase + ", or load a save made before it was removed. Do not remove more plugins: " + s.SaveLabel + " still needs " + Util.JoinLimited(req, 2) + ".";
                }

                Problem p = new Problem();
                p.Severity = Severity.Critical;
                p.Section = "saves";
                p.Tag = tag;
                p.Title = title;
                p.Detail = detail;
                p.Fix = fix;
                p.WarnPluginRemoval = true;
                r.Problems.Add(p);
            }

            // 6. Older saves beyond the newest list, grouped into one problem.
            List<SaveInfo> olderNeed = r.Saves.Skip(TopOrderSaveCount).Where(x => x.HeaderRead && x.PluginsRead && x.NeedsRemovedPlugins).ToList();
            if (olderNeed.Count > 0)
            {
                List<string> lines = new List<string>();
                foreach (SaveInfo s in olderNeed.Take(3))
                {
                    List<string> req = new List<string>();
                    req.AddRange(s.MissingPlugins);
                    req.AddRange(s.DisabledPlugins);
                    lines.Add(s.SaveLabel + " (" + s.Character + ", " + Util.FormatDate(s.SavedAt) + ") needs " + req.Count + " " + Util.Plural(req.Count, "plugin") + " that " + (req.Count == 1 ? "is" : "are") + " no longer installed or turned on: " + Util.JoinLimited(req, 5) + ".");
                }
                if (olderNeed.Count > 3) lines.Add("+" + (olderNeed.Count - 3) + " more older saves.");

                string title = olderNeed.Count == 1
                    ? "1 older save needs removed plugins"
                    : olderNeed.Count + " older saves need removed plugins";
                string fix = "Ignore " + (olderNeed.Count == 1 ? "this old save" : "these old saves") + " if you do not need " + (olderNeed.Count == 1 ? "it" : "them") + ". If you do, reinstall the missing mods. Do not remove plugins from saves that need them.";
                Problem p = new Problem();
                p.Severity = Severity.Warning;
                p.Section = "saves";
                p.Tag = "OLD SAVE";
                p.Title = title;
                p.Detail = string.Join(" ", lines.ToArray());
                p.Fix = fix;
                p.WarnPluginRemoval = true;
                r.Problems.Add(p);
            }

            // 7. Plugin removal warning.
            r.PluginRemovalWarning = BuildRemovalWarning(r, top, olderNeed);

            // 8. Final status text for every save row.
            foreach (SaveInfo s in r.Saves)
            {
                FillSaveStatus(s);
            }

            r.NewestSaves = r.Saves.Take(NewestSaveRows).ToList();
            r.OlderFlaggedSaves = r.Saves.Skip(NewestSaveRows).Where(x => x.Flagged).ToList();
        }

        private static void AddUnique(List<string> list, string value)
        {
            foreach (string existing in list)
            {
                if (existing.Equals(value, StringComparison.OrdinalIgnoreCase)) return;
            }
            list.Add(value);
        }

        private static OrderMismatch CompareOrder(SaveInfo s, PluginSummary ps, HashSet<string> currentFullSet, HashSet<string> currentLightSet, HashSet<string> saveKeys)
        {
            HashSet<string> saveFullKeys = new HashSet<string>(s.FullPlugins.Select(x => x.ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);
            HashSet<string> saveLightKeys = new HashSet<string>(s.LightPlugins.Select(x => x.ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);

            List<string> saveFullSeq = new List<string>();
            foreach (string p in s.FullPlugins)
            {
                string k = p.ToLowerInvariant();
                if (currentFullSet.Contains(k)) saveFullSeq.Add(k);
            }
            List<string> expectedFullSeq = ps.CurrentFullKeys.Where(k => saveKeys.Contains(k)).ToList();

            List<string> saveLightSeq = new List<string>();
            foreach (string p in s.LightPlugins)
            {
                string k = p.ToLowerInvariant();
                if (currentLightSet.Contains(k)) saveLightSeq.Add(k);
            }
            List<string> expectedLightSeq = ps.CurrentLightKeys.Where(k => saveKeys.Contains(k)).ToList();

            int pos;
            string sKey, cKey;
            if (FindSeqDiff(saveFullSeq, expectedFullSeq, out pos, out sKey, out cKey))
            {
                return MakeMismatch(s, ps, "Normal plugins", pos, sKey, cKey);
            }
            if (FindSeqDiff(saveLightSeq, expectedLightSeq, out pos, out sKey, out cKey))
            {
                return MakeMismatch(s, ps, "Light plugins", pos, sKey, cKey);
            }

            // A plugin present in the save moved between the normal and light lists.
            foreach (string k in currentFullSet)
            {
                if (saveKeys.Contains(k) && !saveFullKeys.Contains(k))
                {
                    OrderMismatch om = new OrderMismatch();
                    om.Save = s;
                    om.GroupName = "Plugin type";
                    om.Position = 0;
                    om.SavePlugin = ps.DisplayNameByKey.ContainsKey(k) ? ps.DisplayNameByKey[k] : k;
                    om.CurrentPlugin = om.SavePlugin;
                    om.Detail = "\"" + om.SavePlugin + "\" was stored as a light plugin in this save, but Plugins.txt now loads it as a normal plugin.";
                    om.Fix = "Make sure \"" + om.SavePlugin + "\" is the same plugin type it was when " + s.SaveLabel + " was made, or load a save that matches Plugins.txt.";
                    return om;
                }
            }
            foreach (string k in currentLightSet)
            {
                if (saveKeys.Contains(k) && !saveLightKeys.Contains(k))
                {
                    OrderMismatch om = new OrderMismatch();
                    om.Save = s;
                    om.GroupName = "Plugin type";
                    om.Position = 0;
                    om.SavePlugin = ps.DisplayNameByKey.ContainsKey(k) ? ps.DisplayNameByKey[k] : k;
                    om.CurrentPlugin = om.SavePlugin;
                    om.Detail = "\"" + om.SavePlugin + "\" was stored as a normal plugin in this save, but Plugins.txt now loads it as a light plugin.";
                    om.Fix = "Make sure \"" + om.SavePlugin + "\" is the same plugin type it was when " + s.SaveLabel + " was made, or load a save that matches Plugins.txt.";
                    return om;
                }
            }
            return null;
        }

        private static bool FindSeqDiff(List<string> saveSeq, List<string> currentSeq, out int position, out string saveKey, out string currentKey)
        {
            int max = Math.Max(saveSeq.Count, currentSeq.Count);
            for (int i = 0; i < max; i++)
            {
                string a = i < saveSeq.Count ? saveSeq[i] : null;
                string b = i < currentSeq.Count ? currentSeq[i] : null;
                if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                {
                    position = i + 1;
                    saveKey = a;
                    currentKey = b;
                    return true;
                }
            }
            position = 0;
            saveKey = null;
            currentKey = null;
            return false;
        }

        private static OrderMismatch MakeMismatch(SaveInfo s, PluginSummary ps, string groupName, int position, string saveKey, string currentKey)
        {
            string sName = saveKey == null ? null : (ps.DisplayNameByKey.ContainsKey(saveKey) ? ps.DisplayNameByKey[saveKey] : saveKey);
            string cName = currentKey == null ? null : (ps.DisplayNameByKey.ContainsKey(currentKey) ? ps.DisplayNameByKey[currentKey] : currentKey);

            OrderMismatch om = new OrderMismatch();
            om.Save = s;
            om.GroupName = groupName;
            om.Position = position;
            om.SavePlugin = sName;
            om.CurrentPlugin = cName;
            om.Detail = groupName + ", position " + position + ": the save has " + (sName == null ? "nothing" : "\"" + sName + "\"") + ", but Plugins.txt has " + (cName == null ? "nothing" : "\"" + cName + "\"") + ".";
            if (sName != null && cName != null)
            {
                om.Fix = "In Creations, put \"" + sName + "\" before \"" + cName + "\" so the order matches " + s.SaveLabel + ", or load a save that matches Plugins.txt. Then click Check my mods again.";
            }
            else if (sName == null && cName != null)
            {
                om.Fix = "In Creations, move \"" + cName + "\" later so the order matches " + s.SaveLabel + ", or load a save that matches Plugins.txt. Then click Check my mods again.";
            }
            else if (sName != null && cName == null)
            {
                om.Fix = "In Creations, move \"" + sName + "\" back into the order to match " + s.SaveLabel + ", or load a save that matches Plugins.txt. Then click Check my mods again.";
            }
            else
            {
                om.Fix = "Align the Creations order with " + s.SaveLabel + ", or load a save that matches Plugins.txt.";
            }
            return om;
        }

        private static List<CatalogEntry> BuildInstalledCatalog(List<CatalogEntry> catalogEntries, Dictionary<string, FileInfo> dataTop)
        {
            List<CatalogEntry> installed = new List<CatalogEntry>();
            foreach (CatalogEntry e in catalogEntries)
            {
                bool any = false;
                foreach (string f in e.Files)
                {
                    if (dataTop.ContainsKey(f.ToLowerInvariant())) { any = true; break; }
                }
                if (any) installed.Add(e);
            }
            return installed;
        }

        private static List<string> TitleTokens(string title)
        {
            List<string> tokens = new List<string>();
            if (string.IsNullOrEmpty(title)) return tokens;
            string[] words = Regex.Split(title.ToLowerInvariant(), "[^a-z0-9]+");
            foreach (string w in words)
            {
                if (w.Length >= 5 && !StopTitleWords.Contains(w) && !tokens.Contains(w)) tokens.Add(w);
            }
            return tokens;
        }

        private static RiskInfo PickLikelyBadSave(List<SaveInfo> top, List<CatalogEntry> installedEntries, Dictionary<string, FileInfo> dataTop)
        {
            RiskInfo best = null;

            foreach (SaveInfo s in top)
            {
                if (!s.HeaderRead || !s.PluginsRead) continue;
                RiskInfo risk = new RiskInfo();
                risk.Save = s;
                risk.OrderMismatch = !s.CommonOrderMatches;
                if (risk.OrderMismatch) risk.Score += 4;

                string loc = (s.Location ?? "").Trim();
                bool generic = loc.Length == 0
                    || loc.Equals("Skyrim", StringComparison.OrdinalIgnoreCase)
                    || loc.Equals("Tamriel", StringComparison.OrdinalIgnoreCase)
                    || loc.Equals("Unknown", StringComparison.OrdinalIgnoreCase);

                if (!generic)
                {
                    HashSet<string> locWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string w in Regex.Split(loc.ToLowerInvariant(), "[^a-z0-9]+"))
                    {
                        if (w.Length >= 3) locWords.Add(w);
                    }

                    double bestAbsDays = double.MaxValue;
                    foreach (CatalogEntry e in installedEntries)
                    {
                        List<string> tokens = TitleTokens(e.Title);
                        bool match = false;
                        foreach (string t in tokens)
                        {
                            if (locWords.Contains(t)) { match = true; break; }
                        }
                        if (!match) continue;
                        risk.AnyLocationMatch = true;

                        DateTime newest = DateTime.MinValue;
                        bool hasFile = false;
                        foreach (string f in e.Files)
                        {
                            FileInfo fi;
                            if (dataTop.TryGetValue(f.ToLowerInvariant(), out fi))
                            {
                                if (!hasFile || fi.LastWriteTime > newest)
                                {
                                    newest = fi.LastWriteTime;
                                    hasFile = true;
                                }
                            }
                        }
                        if (!hasFile) continue;
                        TimeSpan diff = s.SavedAt - newest;
                        double absDays = Math.Abs(diff.TotalDays);
                        if (absDays <= 7.0 && absDays < bestAbsDays)
                        {
                            bestAbsDays = absDays;
                            risk.HasRecent = true;
                            risk.EntryTitle = e.Title;
                            risk.FileTime = newest;
                            risk.Diff = diff;
                            risk.ChangedBefore = diff.TotalDays >= 0;
                        }
                    }
                }

                if (s.IsAutosave || s.IsQuicksave) risk.Score += 2;
                if (risk.HasRecent) risk.Score += risk.ChangedBefore ? 5 : 4;
                else if (risk.AnyLocationMatch) risk.Score += 1;

                if (risk.Score >= 5 && (best == null || risk.Score > best.Score))
                {
                    best = risk;
                }
            }
            return best;
        }

        private static string BuildRiskReason(RiskInfo risk)
        {
            StringBuilder sb = new StringBuilder();
            SaveInfo save = risk.Save;
            if (risk.HasRecent)
            {
                string who = save.IsAutosave ? "It is an autosave" : (save.IsQuicksave ? "It is a quicksave" : "It is a save");
                sb.Append(who).Append(" made inside ").Append(save.Location).Append(". ");
                sb.Append("The mod \"").Append(risk.EntryTitle).Append("\" changed ");
                sb.Append(Util.TimeSpanWords(risk.Diff)).Append(risk.ChangedBefore ? " before this save" : " after this save");
                sb.Append(" (").Append(Util.FormatDateTime(risk.FileTime)).Append(").");
            }
            else if (risk.AnyLocationMatch)
            {
                sb.Append("It was made inside ").Append(save.Location).Append(", a place added by a mod.");
            }
            if (risk.OrderMismatch)
            {
                if (sb.Length > 0) sb.Append(" ");
                sb.Append("It was also made with a different plugin order than Plugins.txt.");
            }
            return sb.ToString();
        }

        private static string BuildRiskShort(RiskInfo risk)
        {
            string note = "";
            if (risk.HasRecent)
            {
                note = "Inside " + risk.Save.Location + "; its mod files changed " + Util.TimeSpanWords(risk.Diff) + (risk.ChangedBefore ? " before this save." : " after this save.");
            }
            else if (risk.AnyLocationMatch)
            {
                note = "Inside a mod-added place: " + risk.Save.Location + ".";
            }
            if (risk.OrderMismatch)
            {
                if (note.Length > 0) note += " ";
                note += "Made with a different plugin order than Plugins.txt.";
            }
            else if (note.Length > 0)
            {
                note += " Load order matches.";
            }
            return note;
        }

        private static SaveInfo FindSafeAlternative(CheckResult r, SaveInfo exclude)
        {
            foreach (SaveInfo s in r.Saves)
            {
                if (ReferenceEquals(s, exclude)) continue;
                if (!s.HeaderRead || !s.PluginsRead) continue;
                if (s.LikelyBad) continue;
                if (s.NeedsRemovedPlugins) continue;
                if (!s.CommonOrderMatches) continue;
                return s;
            }
            return null;
        }

        private static string BuildRemovalWarning(CheckResult r, List<SaveInfo> top, List<SaveInfo> olderNeed)
        {
            List<string> topLines = new List<string>();
            foreach (SaveInfo s in top)
            {
                if (!s.HeaderRead || !s.PluginsRead || !s.NeedsRemovedPlugins) continue;
                List<string> req = new List<string>();
                req.AddRange(s.MissingPlugins);
                req.AddRange(s.DisabledPlugins);
                topLines.Add(s.SaveLabel + " still needs " + Util.JoinLimited(req, 2));
            }
            if (topLines.Count == 0 && olderNeed.Count == 0) return "";
            string text = "Removing a plugin can break a save that still needs it. Do not remove plugins to fix save problems.";
            if (topLines.Count > 0) text += " " + string.Join("; ", topLines.ToArray()) + ".";
            if (olderNeed.Count > 0) text += " " + olderNeed.Count + " older " + Util.Plural(olderNeed.Count, "save") + " also " + (olderNeed.Count == 1 ? "needs" : "need") + " removed plugins.";
            return text;
        }

        private static void FillSaveStatus(SaveInfo s)
        {
            if (!s.HeaderRead)
            {
                s.StatusKind = "unreadable";
                s.StatusLabel = "UNREADABLE";
                s.StatusNote = string.IsNullOrEmpty(s.ReadError) ? "This save could not be read." : s.ReadError;
                return;
            }
            if (!s.PluginsRead)
            {
                s.StatusKind = "unreadable";
                s.StatusLabel = "CAN'T READ MODS";
                s.StatusNote = string.IsNullOrEmpty(s.ReadError) ? "The plugin list could not be read." : s.ReadError;
                return;
            }
            if (s.LikelyBad)
            {
                s.StatusKind = "bad";
                s.StatusLabel = "LIKELY BAD SAVE";
                s.StatusNote = s.LikelyShort;
                return;
            }
            if (s.NeedsRemovedPlugins)
            {
                s.StatusKind = "missing";
                if (s.MissingPlugins.Count > 0)
                {
                    s.StatusLabel = s.MissingPlugins.Count == 1 ? "MISSING PLUGIN" : "MISSING PLUGINS";
                }
                else
                {
                    s.StatusLabel = s.DisabledPlugins.Count == 1 ? "PLUGIN TURNED OFF" : "PLUGINS TURNED OFF";
                }
                List<string> parts = new List<string>();
                if (s.MissingPlugins.Count > 0) parts.Add("Needs " + Util.JoinLimited(s.MissingPlugins, 2) + " (not installed).");
                if (s.DisabledPlugins.Count > 0) parts.Add("Needs " + Util.JoinLimited(s.DisabledPlugins, 2) + " (turned off in Plugins.txt).");
                if (s.AddedMods.Count > 0)
                {
                    parts.Add("Made before " + s.AddedMods.Count + " " + Util.Plural(s.AddedMods.Count, "mod") + " " + (s.AddedMods.Count == 1 ? "was" : "were") + " added.");
                }
                else if (s.CommonOrderMatches)
                {
                    parts.Add("Order matches.");
                }
                s.StatusNote = string.Join(" ", parts.ToArray());
                return;
            }
            if (!s.CommonOrderMatches)
            {
                s.StatusKind = "order";
                s.StatusLabel = "ORDER DIFFERS";
                s.StatusNote = "Made with a different plugin order than Plugins.txt.";
                if (s.AddedMods.Count > 0) s.StatusNote += " Also made before " + s.AddedMods.Count + " " + Util.Plural(s.AddedMods.Count, "mod") + " " + (s.AddedMods.Count == 1 ? "was" : "were") + " added.";
                return;
            }
            if (s.AddedMods.Count > 0)
            {
                s.StatusKind = "note";
                s.StatusLabel = "NOTE";
                s.StatusNote = "Made before " + s.AddedMods.Count + " " + Util.Plural(s.AddedMods.Count, "mod") + " " + (s.AddedMods.Count == 1 ? "was" : "were") + " added: " + Util.JoinLimited(s.AddedMods, 3) + ". Order matches.";
                return;
            }
            s.StatusKind = "ok";
            s.StatusLabel = "OK";
            s.StatusNote = "Matches current Plugins.txt order and mods.";
        }

        // ------------------------------------------------------------------
        // Mod files and partial files
        // ------------------------------------------------------------------

        private static void CheckModFiles(CheckResult r, AppPaths paths, Dictionary<string, FileInfo> dataTop)
        {
            List<RecentFile> allRecent = new List<RecentFile>();
            List<PartialFile> modPartials = new List<PartialFile>();
            List<PartialFile> tempSaves = new List<PartialFile>();

            HashSet<string> enabledKeys = new HashSet<string>(r.Plugins.EnabledModKeys, StringComparer.OrdinalIgnoreCase);

            if (r.DataFolderExists)
            {
                foreach (string f in EnumerateFilesSafe(paths.DataFolder, true))
                {
                    FileInfo fi;
                    try { fi = new FileInfo(f); } catch { continue; }
                    string rel = RelativeTo(paths.DataFolder, f);
                    RecentFile rf = new RecentFile();
                    rf.RelativePath = "Data\\" + rel;
                    rf.FullPath = f;
                    rf.Area = "Data";
                    rf.Modified = fi.LastWriteTime;
                    rf.Size = fi.Length;
                    allRecent.Add(rf);
                    r.DataFileCount++;

                    string lower = fi.Name.ToLowerInvariant();
                    if (fi.Length == 0)
                    {
                        modPartials.Add(MakePartial("Data", rf.RelativePath, "empty file", "0 bytes", 0));
                    }
                    else if (HasPartialExtension(lower))
                    {
                        modPartials.Add(MakePartial("Data", rf.RelativePath, "partial download", Util.FormatBytes(fi.Length), fi.Length));
                    }
                    else if (PluginParser.IsPluginName(lower))
                    {
                        string modKey = lower;
                        if (!enabledKeys.Contains(modKey))
                        {
                            PluginRow pr = PluginParser.ParsePlugin(f, fi.Name, false);
                            if (!pr.HeaderValid)
                            {
                                modPartials.Add(MakePartial("Data", rf.RelativePath, "broken plugin", string.IsNullOrEmpty(pr.Error) ? "Invalid TES4 header" : pr.Error, fi.Length));
                            }
                        }
                    }
                    else if (lower.EndsWith(".bsa", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!LooksLikeValidBsa(f, fi.Length))
                        {
                            modPartials.Add(MakePartial("Data", rf.RelativePath, "broken archive", "Header is missing or the file is too small", fi.Length));
                        }
                    }
                }
            }

            int modsCount;
            int creationsCount;
            AddExtraFolder(paths.ModsFolder, "Mods", allRecent, modPartials, out modsCount);
            AddExtraFolder(paths.CreationsFolder, "Creations", allRecent, modPartials, out creationsCount);
            r.ModsFolderFileCount = modsCount;
            r.CreationsFolderFileCount = creationsCount;

            if (r.SavesFolderExists)
            {
                foreach (string f in EnumerateFilesSafe(paths.SavesFolder, false))
                {
                    FileInfo fi;
                    try { fi = new FileInfo(f); } catch { continue; }
                    string lower = fi.Name.ToLowerInvariant();
                    if (lower.EndsWith(".ess", StringComparison.OrdinalIgnoreCase)) continue;
                    if (HasPartialExtension(lower) || fi.Length == 0)
                    {
                        string kind = fi.Length == 0 ? "zero-byte temp save" : "partial save file";
                        tempSaves.Add(MakePartial("Saves", fi.Name, kind, fi.Length == 0 ? "0 bytes" : Util.FormatBytes(fi.Length), fi.Length));
                    }
                }
            }

            allRecent.Sort(delegate(RecentFile a, RecentFile b)
            {
                int c = b.Modified.CompareTo(a.Modified);
                if (c != 0) return c;
                return string.Compare(a.RelativePath, b.RelativePath, StringComparison.OrdinalIgnoreCase);
            });
            r.RecentFiles = allRecent;
            r.PartialModFileCount = modPartials.Count;
            r.TempSaveCount = tempSaves.Count;
            r.PartialFiles = new List<PartialFile>();
            r.PartialFiles.AddRange(modPartials);
            r.PartialFiles.AddRange(tempSaves);

            // Empty, broken, or partial mod files.
            if (modPartials.Count > 0)
            {
                List<string> bits = new List<string>();
                foreach (PartialFile p in modPartials.Take(4))
                {
                    bits.Add(p.RelativePath + " (" + p.Detail + ")");
                }
                if (modPartials.Count > 4) bits.Add("+" + (modPartials.Count - 4) + " more");
                string title = modPartials.Count == 1
                    ? "1 mod file is empty, broken, or partial"
                    : modPartials.Count + " mod files are empty, broken, or partial";
                AddProblem(r, Severity.Critical, "modfiles", "PARTIAL MOD FILE",
                    title,
                    string.Join("; ", bits.ToArray()) + ".",
                    "Download the mod that owns " + (modPartials.Count == 1 ? "this file" : "these files") + " again in Creations. Replace it before loading a save that uses it.");
            }

            // Leftover files from removed mods that are still in Data.
            if (r.PartialCatalogEntries.Count > 0 && r.LeftoverCatalogFiles.Count > 0)
            {
                int entryCount = r.PartialCatalogEntries.Count;
                int fileCount = r.LeftoverCatalogFiles.Count;
                string detail = "ContentCatalog.txt still lists " + entryCount + " " + Util.Plural(entryCount, "entry", "entries") + " for removed mods, and " + fileCount + " leftover " + Util.Plural(fileCount, "file") + " " + (fileCount == 1 ? "is" : "are") + " still in Data: " + Util.JoinLimited(r.LeftoverCatalogFiles, 4) + ".";
                AddProblem(r, Severity.Warning, "modfiles", "LEFTOVER FILES",
                    "Leftover files from removed mods are still in Data",
                    detail,
                    "Safe to ignore: these files do nothing without their plugins. For a clean folder, make a backup, close Skyrim, then remove only these leftover files. Do not edit ContentCatalog.txt.");
            }

            // Leftover temp saves.
            if (tempSaves.Count > 0)
            {
                bool allEmpty = tempSaves.All(p => p.Size == 0);
                string title = tempSaves.Count == 1
                    ? "1 leftover " + (allEmpty ? "zero-byte " : "") + "temp save file"
                    : tempSaves.Count + " leftover " + (allEmpty ? "zero-byte " : "") + "temp save files";
                List<string> bits = new List<string>();
                foreach (PartialFile p in tempSaves.Take(3))
                {
                    bits.Add(p.RelativePath + " (" + (p.Size == 0 ? "0 bytes" : Util.FormatBytes(p.Size)) + ")");
                }
                if (tempSaves.Count > 3) bits.Add("+" + (tempSaves.Count - 3) + " more");
                string detail = string.Join("; ", bits.ToArray()) + (tempSaves.Count == 1 ? " is not a real save. " : " are not real saves. ") + "Skyrim does not load .tmp files.";
                AddProblem(r, Severity.Warning, "modfiles", "TEMP SAVE FILE",
                    title,
                    detail,
                    "Safe to ignore. To tidy up, close Skyrim, make a backup, then remove the " + (tempSaves.Count == 1 ? "file." : "files."));
            }
        }

        private static void AddExtraFolder(string folder, string label, List<RecentFile> allRecent, List<PartialFile> modPartials, out int count)
        {
            count = 0;
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            foreach (string f in EnumerateFilesSafe(folder, true))
            {
                FileInfo fi;
                try { fi = new FileInfo(f); } catch { continue; }
                string rel = RelativeTo(folder, f);
                RecentFile rf = new RecentFile();
                rf.RelativePath = label + "\\" + rel;
                rf.FullPath = f;
                rf.Area = label;
                rf.Modified = fi.LastWriteTime;
                rf.Size = fi.Length;
                allRecent.Add(rf);
                count++;
                string lower = fi.Name.ToLowerInvariant();
                if (fi.Length == 0)
                {
                    modPartials.Add(MakePartial(label, rf.RelativePath, "empty file", "0 bytes", 0));
                }
                else if (HasPartialExtension(lower))
                {
                    modPartials.Add(MakePartial(label, rf.RelativePath, "partial download", Util.FormatBytes(fi.Length), fi.Length));
                }
            }
        }

        private static PartialFile MakePartial(string area, string rel, string kind, string detail, long size)
        {
            PartialFile p = new PartialFile();
            p.Area = area;
            p.RelativePath = rel;
            p.Kind = kind;
            p.Detail = detail;
            p.Size = size;
            return p;
        }

        private static bool LooksLikeValidBsa(string path, long length)
        {
            if (length < 36) return false;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    byte[] h = new byte[4];
                    if (fs.Read(h, 0, 4) != 4) return false;
                    return h[0] == (byte)'B' && h[1] == (byte)'S' && h[2] == (byte)'A' && h[3] == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool HasPartialExtension(string lowerName)
        {
            foreach (string ext in PartialExtensions)
            {
                if (lowerName.EndsWith(ext, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static string RelativeTo(string folder, string file)
        {
            string f = folder.TrimEnd('\\', '/');
            if (file.Length > f.Length && file.StartsWith(f, StringComparison.OrdinalIgnoreCase))
            {
                return file.Substring(f.Length).TrimStart('\\', '/');
            }
            return Path.GetFileName(file);
        }

        private static bool SafeDirectoryExists(string path)
        {
            try { return !string.IsNullOrEmpty(path) && Directory.Exists(path); } catch { return false; }
        }

        private static bool SafeFileExists(string path)
        {
            try { return !string.IsNullOrEmpty(path) && File.Exists(path); } catch { return false; }
        }

        private static Dictionary<string, FileInfo> ReadTopLevelFiles(string folder)
        {
            Dictionary<string, FileInfo> map = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
            if (!SafeDirectoryExists(folder)) return map;
            try
            {
                foreach (string f in Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly))
                {
                    FileInfo fi = new FileInfo(f);
                    map[fi.Name.ToLowerInvariant()] = fi;
                }
            }
            catch
            {
            }
            return map;
        }

        public static List<string> EnumerateFilesSafe(string folder, bool recursive)
        {
            List<string> files = new List<string>();
            if (!SafeDirectoryExists(folder)) return files;
            Stack<string> stack = new Stack<string>();
            stack.Push(folder);
            while (stack.Count > 0)
            {
                string dir = stack.Pop();
                try
                {
                    foreach (string f in Directory.GetFiles(dir)) files.Add(f);
                }
                catch
                {
                }
                if (recursive)
                {
                    try
                    {
                        foreach (string d in Directory.GetDirectories(dir)) stack.Push(d);
                    }
                    catch
                    {
                    }
                }
            }
            return files;
        }
    }
}
