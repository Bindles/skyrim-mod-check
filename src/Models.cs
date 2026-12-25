using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyrimModCheck
{
    public enum Severity
    {
        Critical = 0,
        Warning = 1,
        Note = 2
    }

    public class BuffyTask
    {
        public string Kind { get; set; }
        public string ModName { get; set; }
        public string PluginName { get; set; }
        public string DependentPlugin { get; set; }
        public string SaveFile { get; set; }
        public string SaveName { get; set; }
        public string AltSaveFile { get; set; }
        public string AltSaveName { get; set; }
        public string AnchorSaveFile { get; set; }
        public string AnchorSaveName { get; set; }
        public string Risk { get; set; }
        public string NextStep { get; set; }
        public string AltLabel { get; set; }
        public string AltKind { get; set; }
        public string AltRisk { get; set; }
        public string AltNextStep { get; set; }
        public string PrimaryLabel { get; set; }
        public string Explanation { get; set; }
        public string Proposal { get; set; }
        public List<string> Saves { get; set; }
        public List<string> Plugins { get; set; }
        public List<string> Files { get; set; }

        public BuffyTask()
        {
            Kind = "manual";
            ModName = "";
            PluginName = "";
            DependentPlugin = "";
            SaveFile = "";
            SaveName = "";
            AltSaveFile = "";
            AltSaveName = "";
            AnchorSaveFile = "";
            AnchorSaveName = "";
            Risk = "";
            NextStep = "";
            AltLabel = "";
            AltKind = "";
            AltRisk = "";
            AltNextStep = "";
            PrimaryLabel = "";
            Explanation = "";
            Proposal = "";
            Saves = new List<string>();
            Plugins = new List<string>();
            Files = new List<string>();
        }
    }

    public class Problem
    {
        public int Number { get; set; }
        public Severity Severity { get; set; }
        public string Section { get; set; }
        public string Tag { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string Fix { get; set; }
        public bool WarnPluginRemoval { get; set; }
        public BuffyTask Task { get; set; }

        public Problem()
        {
            Task = new BuffyTask();
        }
    }

    public class AppPaths
    {
        public string GameFolder { get; set; }
        public string PluginsTxt { get; set; }
        public string SavesFolder { get; set; }

        public string DataFolder
        {
            get { return string.IsNullOrEmpty(GameFolder) ? "" : System.IO.Path.Combine(GameFolder, "Data"); }
        }

        public string SkyrimCcc
        {
            get { return string.IsNullOrEmpty(GameFolder) ? "" : System.IO.Path.Combine(GameFolder, "Skyrim.ccc"); }
        }

        public string ModsFolder
        {
            get { return string.IsNullOrEmpty(GameFolder) ? "" : System.IO.Path.Combine(GameFolder, "Mods"); }
        }

        public string CreationsFolder
        {
            get { return string.IsNullOrEmpty(GameFolder) ? "" : System.IO.Path.Combine(GameFolder, "Creations"); }
        }

        public string ContentCatalog
        {
            get
            {
                if (string.IsNullOrEmpty(PluginsTxt)) return "";
                string dir = System.IO.Path.GetDirectoryName(PluginsTxt);
                return string.IsNullOrEmpty(dir) ? "" : System.IO.Path.Combine(dir, "ContentCatalog.txt");
            }
        }

        public AppPaths Clone()
        {
            return new AppPaths { GameFolder = GameFolder, PluginsTxt = PluginsTxt, SavesFolder = SavesFolder };
        }
    }

    public class PluginsTxtEntry
    {
        public string Name { get; set; }
        public bool Enabled { get; set; }
    }

    public class PluginRow
    {
        public string Name { get; set; }
        public string NameKey { get; set; }
        public string FilePath { get; set; }
        public bool Enabled { get; set; }
        public bool Exists { get; set; }
        public bool HeaderValid { get; set; }
        public bool IsLight { get; set; }
        public bool IsEsm { get; set; }
        public bool IsBase { get; set; }
        public bool IsAutoOfficial { get; set; }
        public uint Flags { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public List<string> Masters { get; set; }
        public string Error { get; set; }

        public PluginRow()
        {
            Masters = new List<string>();
        }
    }

    public class PluginSummary
    {
        public int EnabledModCount { get; set; }
        public int DisabledCount { get; set; }
        public int FullModCount { get; set; }
        public int LightModCount { get; set; }
        public int OfficialPresentCount { get; set; }
        public int ActiveTotalCount { get; set; }
        public List<PluginRow> Rows { get; set; }
        public List<string> EnabledOrderNames { get; set; }
        public List<string> CurrentFullNames { get; set; }
        public List<string> CurrentLightNames { get; set; }
        public List<string> CurrentFullKeys { get; set; }
        public List<string> CurrentLightKeys { get; set; }
        public Dictionary<string, string> DisplayNameByKey { get; set; }
        public HashSet<string> AutoOfficialKeys { get; set; }
        public HashSet<string> EnabledModKeys { get; set; }
        public List<string> MissingOfficialNames { get; set; }

        public PluginSummary()
        {
            Rows = new List<PluginRow>();
            EnabledOrderNames = new List<string>();
            CurrentFullNames = new List<string>();
            CurrentLightNames = new List<string>();
            CurrentFullKeys = new List<string>();
            CurrentLightKeys = new List<string>();
            DisplayNameByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            AutoOfficialKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            EnabledModKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MissingOfficialNames = new List<string>();
        }
    }

    public class SaveInfo
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public string SaveLabel { get; set; }
        public string Character { get; set; }
        public string Location { get; set; }
        public string CellId { get; set; }
        public int Level { get; set; }
        public int SaveNumber { get; set; }
        public bool IsAutosave { get; set; }
        public bool IsQuicksave { get; set; }
        public DateTime SavedAt { get; set; }
        public long SizeBytes { get; set; }
        public bool HeaderRead { get; set; }
        public bool PluginsRead { get; set; }
        public string ReadError { get; set; }
        public List<string> FullPlugins { get; set; }
        public List<string> LightPlugins { get; set; }
        public List<string> MissingPlugins { get; set; }
        public List<string> DisabledPlugins { get; set; }
        public List<string> AddedMods { get; set; }
        public bool CommonOrderMatches { get; set; }
        public string OrderMismatchDetail { get; set; }
        public bool LikelyBad { get; set; }
        public bool TopOrderSave { get; set; }
        public string LikelyReason { get; set; }
        public string LikelyShort { get; set; }
        public string StatusKind { get; set; }
        public string StatusLabel { get; set; }
        public string StatusNote { get; set; }
        public bool IsSkipped { get; set; }
        public string SkipNote { get; set; }

        public SaveInfo()
        {
            FullPlugins = new List<string>();
            LightPlugins = new List<string>();
            MissingPlugins = new List<string>();
            DisabledPlugins = new List<string>();
            AddedMods = new List<string>();
            CommonOrderMatches = true;
            StatusKind = "ok";
            StatusLabel = "OK";
            StatusNote = "";
            ReadError = "";
            IsSkipped = false;
            SkipNote = "";
        }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(Character)) return SaveLabel;
                return SaveLabel + " (" + Character + ")";
            }
        }

        public bool NeedsRemovedPlugins
        {
            get { return MissingPlugins.Count > 0 || DisabledPlugins.Count > 0; }
        }

        public bool Flagged
        {
            get
            {
                if (IsSkipped) return false;
                return !HeaderRead || !PluginsRead || NeedsRemovedPlugins || LikelyBad || (TopOrderSave && !CommonOrderMatches);
            }
        }

        public List<string> AllPlugins()
        {
            List<string> all = new List<string>();
            all.AddRange(FullPlugins);
            all.AddRange(LightPlugins);
            return all;
        }
    }

    public class OrderMismatch
    {
        public SaveInfo Save { get; set; }
        public string GroupName { get; set; }
        public int Position { get; set; }
        public string SavePlugin { get; set; }
        public string CurrentPlugin { get; set; }
        public string Detail { get; set; }
        public string Fix { get; set; }
    }

    public class OrderSummary
    {
        public List<SaveInfo> ComparedSaves { get; set; }
        public List<OrderMismatch> Mismatches { get; set; }
        public string CurrentFullLine { get; set; }
        public string CurrentLightLine { get; set; }
        public string SetDifferenceNote { get; set; }
        public bool NoSaves { get; set; }

        public OrderSummary()
        {
            ComparedSaves = new List<SaveInfo>();
            Mismatches = new List<OrderMismatch>();
            CurrentFullLine = "";
            CurrentLightLine = "";
            SetDifferenceNote = "";
        }
    }

    public class RecentFile
    {
        public string RelativePath { get; set; }
        public string FullPath { get; set; }
        public string Area { get; set; }
        public DateTime Modified { get; set; }
        public long Size { get; set; }
    }

    public class PartialFile
    {
        public string Area { get; set; }
        public string RelativePath { get; set; }
        public string Kind { get; set; }
        public string Detail { get; set; }
        public long Size { get; set; }
    }

    public class CatalogEntry
    {
        public string Title { get; set; }
        public List<string> Files { get; set; }
        public long Timestamp { get; set; }

        public CatalogEntry()
        {
            Files = new List<string>();
        }
    }

    public class CatalogStats
    {
        public bool Exists { get; set; }
        public bool Parsed { get; set; }
        public string ParseError { get; set; }
        public int TotalEntries { get; set; }
        public int FullyInstalled { get; set; }
        public int AllMissing { get; set; }
        public int Partial { get; set; }
        public int MissingTrackerEntries { get; set; }

        public CatalogStats()
        {
            ParseError = "";
        }
    }

    public class CheckResult
    {
        public DateTime CheckedAt { get; set; }
        public AppPaths Paths { get; set; }
        public bool Pass { get; set; }
        public int ProblemCount { get; set; }
        public string Headline { get; set; }
        public string Subheadline { get; set; }
        public string PluginRemovalWarning { get; set; }
        public List<Problem> Problems { get; set; }
        public PluginSummary Plugins { get; set; }
        public OrderSummary Order { get; set; }
        public List<SaveInfo> Saves { get; set; }
        public List<SaveInfo> NewestSaves { get; set; }
        public List<SaveInfo> OlderFlaggedSaves { get; set; }
        public List<RecentFile> RecentFiles { get; set; }
        public List<PartialFile> PartialFiles { get; set; }
        public CatalogStats Catalog { get; set; }
        public List<CatalogEntry> PartialCatalogEntries { get; set; }
        public List<string> LeftoverCatalogFiles { get; set; }
        public bool DataFolderExists { get; set; }
        public bool PluginsFileExists { get; set; }
        public bool SavesFolderExists { get; set; }
        public int ModsFolderFileCount { get; set; }
        public int CreationsFolderFileCount { get; set; }
        public int DataFileCount { get; set; }
        public int PartialModFileCount { get; set; }
        public int TempSaveCount { get; set; }
        public List<string> TempSaveFiles { get; set; }
        public string TopChangedSummary { get; set; }

        public CheckResult()
        {
            Problems = new List<Problem>();
            Plugins = new PluginSummary();
            Order = new OrderSummary();
            Saves = new List<SaveInfo>();
            NewestSaves = new List<SaveInfo>();
            OlderFlaggedSaves = new List<SaveInfo>();
            RecentFiles = new List<RecentFile>();
            PartialFiles = new List<PartialFile>();
            Catalog = new CatalogStats();
            PartialCatalogEntries = new List<CatalogEntry>();
            LeftoverCatalogFiles = new List<string>();
            TempSaveFiles = new List<string>();
            PluginRemovalWarning = "";
            TopChangedSummary = "";
        }

        public List<Problem> ProblemsFor(string section)
        {
            return Problems.Where(p => p.Section == section).ToList();
        }
    }
}
