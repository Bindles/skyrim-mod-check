using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SkyrimModCheck
{
    public class FileRestore
    {
        public string OriginalPath { get; set; }
        public string BackupRelative { get; set; }
    }

    public class SkipMark
    {
        public string FileName { get; set; }
        public string Note { get; set; }
    }

    public class FixRecord
    {
        public string Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string Kind { get; set; }
        public string Title { get; set; }
        public string Before { get; set; }
        public string After { get; set; }
        public string BackupFolder { get; set; }
        public bool Undoable { get; set; }
        public bool Undone { get; set; }
        public bool PluginsChanged { get; set; }
        public string PluginsPath { get; set; }
        public string StatePath { get; set; }
        public string PluginsBeforeHash { get; set; }
        public string PluginsAfterHash { get; set; }
        public List<FileRestore> RestoreFiles { get; set; }
        public List<SkipMark> AddedSkips { get; set; }

        public FixRecord()
        {
            Id = "";
            Kind = "";
            Title = "";
            Before = "";
            After = "";
            BackupFolder = "";
            PluginsPath = "";
            StatePath = "";
            PluginsBeforeHash = "";
            PluginsAfterHash = "";
            RestoreFiles = new List<FileRestore>();
            AddedSkips = new List<SkipMark>();
        }

        private static string Enc(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
        }

        private static string Dec(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
            catch { return ""; }
        }

        public string ToText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SKYRIM_MOD_CHECK_FIX_V1");
            sb.AppendLine("Id=" + Id);
            sb.AppendLine("Timestamp=" + Timestamp.ToString("o", CultureInfo.InvariantCulture));
            sb.AppendLine("Kind=" + Enc(Kind));
            sb.AppendLine("Title=" + Enc(Title));
            sb.AppendLine("Before=" + Enc(Before));
            sb.AppendLine("After=" + Enc(After));
            sb.AppendLine("BackupFolder=" + Enc(BackupFolder));
            sb.AppendLine("Undoable=" + (Undoable ? "1" : "0"));
            sb.AppendLine("Undone=" + (Undone ? "1" : "0"));
            sb.AppendLine("PluginsChanged=" + (PluginsChanged ? "1" : "0"));
            sb.AppendLine("PluginsPath=" + Enc(PluginsPath));
            sb.AppendLine("StatePath=" + Enc(StatePath));
            sb.AppendLine("PluginsBeforeHash=" + PluginsBeforeHash);
            sb.AppendLine("PluginsAfterHash=" + PluginsAfterHash);
            foreach (FileRestore fr in RestoreFiles)
            {
                sb.AppendLine("RestoreFile=" + Enc(fr.OriginalPath) + "|" + Enc(fr.BackupRelative));
            }
            foreach (SkipMark sm in AddedSkips)
            {
                sb.AppendLine("AddedSkip=" + Enc(sm.FileName) + "|" + Enc(sm.Note));
            }
            return sb.ToString();
        }

        public static FixRecord Load(string path)
        {
            FixRecord rec = new FixRecord();
            if (!File.Exists(path)) return rec;
            string[] lines = File.ReadAllLines(path);
            foreach (string raw in lines)
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string key = raw.Substring(0, eq);
                string val = raw.Substring(eq + 1);
                if (key == "Id") rec.Id = val;
                else if (key == "Timestamp") { DateTime dt; if (DateTime.TryParse(val, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt)) rec.Timestamp = dt; }
                else if (key == "Kind") rec.Kind = Dec(val);
                else if (key == "Title") rec.Title = Dec(val);
                else if (key == "Before") rec.Before = Dec(val);
                else if (key == "After") rec.After = Dec(val);
                else if (key == "BackupFolder") rec.BackupFolder = Dec(val);
                else if (key == "Undoable") rec.Undoable = val == "1";
                else if (key == "Undone") rec.Undone = val == "1";
                else if (key == "PluginsChanged") rec.PluginsChanged = val == "1";
                else if (key == "PluginsPath") rec.PluginsPath = Dec(val);
                else if (key == "StatePath") rec.StatePath = Dec(val);
                else if (key == "PluginsBeforeHash") rec.PluginsBeforeHash = val;
                else if (key == "PluginsAfterHash") rec.PluginsAfterHash = val;
                else if (key == "RestoreFile")
                {
                    int bar = val.IndexOf('|');
                    if (bar > 0)
                    {
                        FileRestore fr = new FileRestore();
                        fr.OriginalPath = Dec(val.Substring(0, bar));
                        fr.BackupRelative = Dec(val.Substring(bar + 1));
                        rec.RestoreFiles.Add(fr);
                    }
                }
                else if (key == "AddedSkip")
                {
                    int bar = val.IndexOf('|');
                    if (bar > 0)
                    {
                        SkipMark sm = new SkipMark();
                        sm.FileName = Dec(val.Substring(0, bar));
                        sm.Note = Dec(val.Substring(bar + 1));
                        rec.AddedSkips.Add(sm);
                    }
                }
            }
            return rec;
        }
    }

    public class FixResult
    {
        public bool Success { get; set; }
        public bool NoChange { get; set; }
        public string Message { get; set; }
        public string BackupFolder { get; set; }
        public FixRecord Record { get; set; }
        public string Before { get; set; }
        public string After { get; set; }

        public FixResult()
        {
            Message = "";
            BackupFolder = "";
            Before = "";
            After = "";
        }
    }

    public class UndoResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public FixRecord Record { get; set; }
        public string AfterText { get; set; }
        public List<string> Changes { get; set; }

        public UndoResult()
        {
            Message = "";
            AfterText = "";
            Changes = new List<string>();
        }
    }

    public class BackupInfo
    {
        public string Folder { get; set; }
        public List<string> CopiedFiles { get; set; }
        public Dictionary<string, string> ExtraRelative { get; set; }
        public int SaveFilesCopied { get; set; }
        public bool PluginsCopied { get; set; }
        public BackupInfo()
        {
            Folder = "";
            CopiedFiles = new List<string>();
            ExtraRelative = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Buffy's fix engine. Every change makes a backup first, writes a fix record for undo,
    /// and adds a human-readable line to the activity log.
    /// </summary>
    public static class FixEngine
    {
        public static string BackupRootOverride;
        public static string LogFileOverride;
        public static string StateFileOverride;
        public static string ActionsDirOverride;
        public static string UiScreensDirOverride;

        public static string DefaultRoot
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, "SkyrimModCheck");
            }
        }

        public static string BackupRoot
        {
            get { return !string.IsNullOrEmpty(BackupRootOverride) ? BackupRootOverride : Path.Combine(DefaultRoot, "Backups"); }
        }

        public static string LogPath
        {
            get { return !string.IsNullOrEmpty(LogFileOverride) ? LogFileOverride : Path.Combine(DefaultRoot, "buffy-log.txt"); }
        }

        public static string StatePath
        {
            get { return !string.IsNullOrEmpty(StateFileOverride) ? StateFileOverride : Path.Combine(DefaultRoot, "skipped-saves.txt"); }
        }

        public static string ActionsPath
        {
            get { return !string.IsNullOrEmpty(ActionsDirOverride) ? ActionsDirOverride : Path.Combine(DefaultRoot, "actions"); }
        }

        public static string UiScreensDir
        {
            get { return !string.IsNullOrEmpty(UiScreensDirOverride) ? UiScreensDirOverride : Path.Combine(DefaultRoot, "screens"); }
        }

        public static void ConfigureOverrides(string backupRoot, string logFile, string stateFile, string actionsDir)
        {
            if (!string.IsNullOrEmpty(backupRoot)) BackupRootOverride = Path.GetFullPath(backupRoot);
            if (!string.IsNullOrEmpty(logFile)) LogFileOverride = Path.GetFullPath(logFile);
            if (!string.IsNullOrEmpty(stateFile)) StateFileOverride = Path.GetFullPath(stateFile);
            if (!string.IsNullOrEmpty(actionsDir)) ActionsDirOverride = Path.GetFullPath(actionsDir);
        }

        public static void ResetOverrides()
        {
            BackupRootOverride = null;
            LogFileOverride = null;
            StateFileOverride = null;
            ActionsDirOverride = null;
            UiScreensDirOverride = null;
        }

        // ------------------------------------------------------------------
        // Skipped saves state
        // ------------------------------------------------------------------

        public static Dictionary<string, string> LoadSkipped()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(StatePath)) return map;
                foreach (string raw in File.ReadAllLines(StatePath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int tab = line.IndexOf('\t');
                    if (tab > 0) map[line.Substring(0, tab).Trim()] = line.Substring(tab + 1).Trim();
                    else map[line] = "";
                }
            }
            catch
            {
            }
            return map;
        }

        private static void SaveSkipped(Dictionary<string, string> map)
        {
            string dir = Path.GetDirectoryName(StatePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            List<string> keys = new List<string>(map.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Saves marked skipped in Buffy chat. Save files are never deleted.");
            foreach (string key in keys)
            {
                sb.Append(key).Append('\t').Append((map[key] ?? "").Replace("\r", " ").Replace("\n", " ")).AppendLine();
            }
            File.WriteAllText(StatePath, sb.ToString(), new UTF8Encoding(false));
        }

        public static string ReadLog()
        {
            try
            {
                if (File.Exists(LogPath)) return File.ReadAllText(LogPath, Encoding.UTF8);
            }
            catch
            {
            }
            return "";
        }

        // ------------------------------------------------------------------
        // Process / live-install guard
        // ------------------------------------------------------------------

        public static bool IsSkyrimRunning()
        {
            try
            {
                return Process.GetProcessesByName("SkyrimSE").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return Path.GetFullPath(a).TrimEnd('\\', '/').Equals(Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        public static bool IsLiveInstall(AppPaths paths)
        {
            try
            {
                AppPaths auto = PathFinder.AutoDetect();
                return SamePath(paths.PluginsTxt, auto.PluginsTxt) || SamePath(paths.GameFolder, auto.GameFolder) || SamePath(paths.SavesFolder, auto.SavesFolder);
            }
            catch
            {
                return false;
            }
        }

        private static string GuardGameChange(AppPaths paths)
        {
            if (IsLiveInstall(paths) && IsSkyrimRunning())
            {
                return "Skyrim is open. Close Skyrim first, then ask me again. Nothing has been changed.";
            }
            return null;
        }

        /// <summary>True when another program holds the file so it cannot be opened for writing.</summary>
        public static bool IsFileLockedForWrite(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        public static bool IsPluginsLocked(AppPaths paths)
        {
            if (paths == null) return false;
            return IsFileLockedForWrite(paths.PluginsTxt);
        }

        /// <summary>Plugins.txt edits are allowed while Skyrim runs only if Plugins.txt itself is not locked.</summary>
        private static string GuardPluginsEdit(AppPaths paths)
        {
            if (IsPluginsLocked(paths))
            {
                return "Plugins.txt is locked for writing, probably by Skyrim. Nothing has been changed.";
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Backup
        // ------------------------------------------------------------------

        private static string MakeSlug(string text)
        {
            if (string.IsNullOrEmpty(text)) return "backup";
            StringBuilder sb = new StringBuilder();
            foreach (char c in text.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string s = sb.ToString().Trim('-');
            if (s.Length > 40) s = s.Substring(0, 40).Trim('-');
            return s.Length == 0 ? "backup" : s;
        }

        private static string UniqueBackupName(string slug)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string baseName = stamp + "_" + MakeSlug(slug);
            string name = baseName;
            int n = 2;
            while (Directory.Exists(Path.Combine(BackupRoot, name)))
            {
                name = baseName + "_" + n.ToString(CultureInfo.InvariantCulture);
                n++;
            }
            return name;
        }

        public static BackupInfo CreateBackup(AppPaths paths, string reason, string slug, List<string> extraFiles)
        {
            BackupInfo info = new BackupInfo();
            string folder = Path.Combine(BackupRoot, UniqueBackupName(slug));
            Directory.CreateDirectory(folder);
            info.Folder = folder;

            StringBuilder manifest = new StringBuilder();
            manifest.AppendLine("Skyrim Mod Check - Buffy backup");
            manifest.AppendLine("Created: " + DateTime.Now.ToString("yyyy-MM-dd h:mm:ss tt", CultureInfo.InvariantCulture));
            manifest.AppendLine("Reason: " + reason);
            manifest.AppendLine();

            // Saves folder
            manifest.AppendLine("Saves folder: " + (paths.SavesFolder ?? "(not set)"));
            manifest.AppendLine("  Copy: Saves\\");
            if (!string.IsNullOrEmpty(paths.SavesFolder) && Directory.Exists(paths.SavesFolder))
            {
                string savesBackup = Path.Combine(folder, "Saves");
                Directory.CreateDirectory(savesBackup);
                string[] files = Directory.GetFiles(paths.SavesFolder, "*", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    string name = Path.GetFileName(file);
                    string dest = Path.Combine(savesBackup, name);
                    try
                    {
                        File.Copy(file, dest, true);
                    }
                    catch (Exception ex)
                    {
                        throw new IOException("Could not back up the save file " + name + ": " + ex.Message);
                    }
                    info.SaveFilesCopied++;
                    info.CopiedFiles.Add(file);
                    manifest.AppendLine("  copied " + name + " (" + new FileInfo(file).Length.ToString(CultureInfo.InvariantCulture) + " bytes)");
                }
            }
            else
            {
                manifest.AppendLine("  Saves folder was not found. Nothing was copied.");
            }

            // Plugins.txt
            manifest.AppendLine();
            manifest.AppendLine("Plugins.txt: " + (paths.PluginsTxt ?? "(not set)"));
            if (!string.IsNullOrEmpty(paths.PluginsTxt) && File.Exists(paths.PluginsTxt))
            {
                string dest = Path.Combine(folder, "Plugins.txt");
                try
                {
                    File.Copy(paths.PluginsTxt, dest, true);
                }
                catch (Exception ex)
                {
                    throw new IOException("Could not back up Plugins.txt: " + ex.Message);
                }
                info.PluginsCopied = true;
                info.CopiedFiles.Add(paths.PluginsTxt);
                manifest.AppendLine("  copied Plugins.txt");
            }
            else
            {
                manifest.AppendLine("  Plugins.txt was not found. Nothing was copied.");
            }

            // Skipped list, if it exists.
            if (File.Exists(StatePath))
            {
                string stateBackup = Path.Combine(folder, "State");
                Directory.CreateDirectory(stateBackup);
                File.Copy(StatePath, Path.Combine(stateBackup, "skipped-saves.txt"), true);
                manifest.AppendLine("  copied skipped-saves.txt to State\\");
            }

            // Extra files kept for undo.
            if (extraFiles != null && extraFiles.Count > 0)
            {
                manifest.AppendLine();
                manifest.AppendLine("Extra files kept for Undo:");
                string filesDir = Path.Combine(folder, "Files");
                Directory.CreateDirectory(filesDir);
                HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string source in extraFiles)
                {
                    if (string.IsNullOrEmpty(source) || !File.Exists(source)) continue;
                    string leaf = Path.GetFileName(source);
                    string unique = leaf;
                    int n = 2;
                    while (!usedNames.Add(unique))
                    {
                        unique = Path.GetFileNameWithoutExtension(leaf) + "_" + n.ToString(CultureInfo.InvariantCulture) + Path.GetExtension(leaf);
                        n++;
                    }
                    string dest = Path.Combine(filesDir, unique);
                    try
                    {
                        File.Copy(source, dest, true);
                    }
                    catch (Exception ex)
                    {
                        throw new IOException("Could not back up " + leaf + ": " + ex.Message);
                    }
                    info.ExtraRelative[source] = "Files\\" + unique;
                    info.CopiedFiles.Add(source);
                    manifest.AppendLine("  " + source + "  ->  Files\\" + unique);
                }
            }

            manifest.AppendLine();
            manifest.AppendLine("How to undo: open Buffy chat and click Undo last fix, or type undo. Buffy restores from this folder.");
            manifest.AppendLine("Save files are copied, never moved or deleted.");
            File.WriteAllText(Path.Combine(folder, "backup-manifest.txt"), manifest.ToString(), new UTF8Encoding(false));
            return info;
        }

        // ------------------------------------------------------------------
        // Records and log
        // ------------------------------------------------------------------

        private static string NextRecordId()
        {
            string baseId = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            string id = baseId;
            int n = 2;
            while (File.Exists(Path.Combine(ActionsPath, id + ".txt")))
            {
                id = baseId + "-" + n.ToString(CultureInfo.InvariantCulture);
                n++;
            }
            return id;
        }

        private static void WriteRecord(FixRecord rec)
        {
            Directory.CreateDirectory(ActionsPath);
            File.WriteAllText(Path.Combine(ActionsPath, rec.Id + ".txt"), rec.ToText(), new UTF8Encoding(false));
        }

        public static FixRecord PeekUndoable()
        {
            try
            {
                if (!Directory.Exists(ActionsPath)) return null;
                string[] files = Directory.GetFiles(ActionsPath, "*.txt");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = files.Length - 1; i >= 0; i--)
                {
                    FixRecord rec = FixRecord.Load(files[i]);
                    if (rec.Undoable && !rec.Undone) return rec;
                }
            }
            catch
            {
            }
            return null;
        }

        private static List<string> ChangedLines(FixRecord rec)
        {
            List<string> lines = new List<string>();
            if (rec.PluginsChanged) lines.Add("Edited Plugins.txt (" + rec.PluginsPath + "). Mod files were not moved or deleted.");
            if (rec.AddedSkips.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (SkipMark sm in rec.AddedSkips) names.Add(Path.GetFileName(sm.FileName));
                lines.Add("Skipped-save list updated (" + StatePath + "): " + string.Join(", ", names.ToArray()) + ". Save files were not deleted.");
            }
            if (rec.RestoreFiles.Count > 0)
            {
                foreach (FileRestore fr in rec.RestoreFiles) lines.Add("Deleted file (backed up): " + fr.OriginalPath);
            }
            if (lines.Count == 0) lines.Add("No game files changed. A backup was made.");
            return lines;
        }

        private static void AppendLogEntry(DateTime when, string verb, string title, string backupFolder, List<string> changed, string before, string after, string undoLine)
        {
            try
            {
                string dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("============================================================");
                sb.AppendLine(when.ToString("yyyy-MM-dd h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  " + verb + ": " + title);
                sb.AppendLine("Backup folder: " + backupFolder);
                sb.AppendLine("Changed:");
                foreach (string line in changed) sb.AppendLine("  - " + line);
                sb.AppendLine("Before:");
                AppendIndented(sb, before);
                sb.AppendLine("After:");
                AppendIndented(sb, after);
                sb.AppendLine("Undo: " + undoLine);
                sb.AppendLine();
                File.AppendAllText(LogPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static void AppendIndented(StringBuilder sb, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                sb.AppendLine("  (none)");
                return;
            }
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string line in lines) sb.AppendLine("  " + line);
        }

        private static void LogFix(FixRecord rec)
        {
            List<string> changed = ChangedLines(rec);
            string undoLine = rec.Undoable ? "Available: open Buffy chat and click Undo last fix (or type undo)." : "Not needed. This was a backup only.";
            AppendLogEntry(rec.Timestamp, "FIX", rec.Title, rec.BackupFolder, changed, rec.Before, rec.After, undoLine);
        }

        /// <summary>Writes one game-input or screen-check entry to the same buffy-log.txt.</summary>
        public static void LogUiEntry(string title, string windowDesc, string screenPath, string screenText, string action, string result)
        {
            try
            {
                string dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("============================================================");
                sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  GAME UI: " + title);
                sb.AppendLine("Window: " + (windowDesc ?? ""));
                sb.AppendLine("Screenshot: " + (screenPath ?? ""));
                sb.AppendLine("Screen: " + (screenText ?? ""));
                sb.AppendLine("Action: " + (action ?? ""));
                sb.AppendLine("Result: " + (result ?? ""));
                sb.AppendLine("Files: No game file was changed by this computer-use action.");
                sb.AppendLine();
                File.AppendAllText(LogPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        // ------------------------------------------------------------------
        // Plugins.txt editing
        // ------------------------------------------------------------------

        private class PluginsFileData
        {
            public bool Bom;
            public List<string> Comments;
            public List<PluginsTxtEntry> Entries;
            public PluginsFileData()
            {
                Comments = new List<string>();
                Entries = new List<PluginsTxtEntry>();
            }
        }

        private static PluginsFileData ReadPluginsFile(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
            int offset = bom ? 3 : 0;
            string text = new UTF8Encoding(false).GetString(raw, offset, raw.Length - offset);
            string norm = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = norm.Split('\n');
            PluginsFileData pf = new PluginsFileData();
            pf.Bom = bom;
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("#"))
                {
                    pf.Comments.Add(rawLine.TrimEnd());
                    continue;
                }
                bool enabled = line.StartsWith("*");
                string name = enabled ? line.Substring(1).Trim() : line;
                if (name.Length == 0) continue;
                PluginsTxtEntry entry = new PluginsTxtEntry();
                entry.Name = name;
                entry.Enabled = enabled;
                pf.Entries.Add(entry);
            }
            return pf;
        }

        private static void WritePluginsFile(string path, PluginsFileData pf)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string comment in pf.Comments) sb.Append(comment).Append("\r\n");
            foreach (PluginsTxtEntry entry in pf.Entries)
            {
                sb.Append(entry.Enabled ? "*" : "").Append(entry.Name).Append("\r\n");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(pf.Bom));
        }

        private static int FindEntry(PluginsFileData pf, string name)
        {
            for (int i = 0; i < pf.Entries.Count; i++)
            {
                if (pf.Entries[i].Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static bool IsLightPlugin(string name, CheckResult r, AppPaths paths)
        {
            string key = (name ?? "").ToLowerInvariant();
            if (r != null)
            {
                foreach (string k in r.Plugins.CurrentLightKeys) if (k == key) return true;
                foreach (string k in r.Plugins.CurrentFullKeys) if (k == key) return false;
            }
            if (name.EndsWith(".esl", StringComparison.OrdinalIgnoreCase)) return true;
            try
            {
                string file = Path.Combine(paths.DataFolder ?? "", name);
                PluginRow row = PluginParser.ParsePlugin(file, name, true);
                return row.IsLight;
            }
            catch
            {
                return false;
            }
        }

        private static string HashFile(string path)
        {
            if (!File.Exists(path)) return "";
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        private static string SafePluginBackup(FixRecord rec, AppPaths paths)
        {
            string backupPlugins = Path.Combine(rec.BackupFolder, "Plugins.txt");
            if (!File.Exists(backupPlugins)) return "The backup copy of Plugins.txt was not found.";
            try
            {
                File.Copy(backupPlugins, paths.PluginsTxt, true);
                return null;
            }
            catch (Exception ex)
            {
                return "Could not restore Plugins.txt: " + ex.Message;
            }
        }

        // ------------------------------------------------------------------
        // Fix: load order
        // ------------------------------------------------------------------

        public static FixResult DoOrderFix(AppPaths paths, CheckResult r, SaveInfo anchor)
        {
            FixResult res = new FixResult();
            if (anchor == null) { res.Message = "I could not find the good save to match."; return res; }
            string guard = GuardPluginsEdit(paths);
            if (guard != null) { res.Message = guard; return res; }
            if (string.IsNullOrEmpty(paths.PluginsTxt) || !File.Exists(paths.PluginsTxt)) { res.Message = "Plugins.txt was not found."; return res; }

            PluginsFileData pf = ReadPluginsFile(paths.PluginsTxt);
            List<string> beforeFull = new List<string>();
            List<string> beforeLight = new List<string>();
            List<PluginsTxtEntry> fullEntries = new List<PluginsTxtEntry>();
            List<PluginsTxtEntry> lightEntries = new List<PluginsTxtEntry>();
            foreach (PluginsTxtEntry e in pf.Entries)
            {
                if (!e.Enabled) continue;
                if (IsLightPlugin(e.Name, r, paths))
                {
                    lightEntries.Add(e);
                    beforeLight.Add(e.Name);
                }
                else
                {
                    fullEntries.Add(e);
                    beforeFull.Add(e.Name);
                }
            }

            List<PluginsTxtEntry> desiredFull = BuildOrder(fullEntries, anchor.FullPlugins);
            List<PluginsTxtEntry> desiredLight = BuildOrder(lightEntries, anchor.LightPlugins);
            if (SameNames(fullEntries, desiredFull) && SameNames(lightEntries, desiredLight))
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = "Plugins.txt already matches " + anchor.DisplayName + ". Nothing was changed.";
                return res;
            }

            List<string> afterFull = new List<string>();
            List<string> afterLight = new List<string>();
            foreach (PluginsTxtEntry e in desiredFull) afterFull.Add(e.Name);
            foreach (PluginsTxtEntry e in desiredLight) afterLight.Add(e.Name);

            string title = "Fix load order to match " + anchor.DisplayName;
            BackupInfo backup = null;
            try
            {
                backup = CreateBackup(paths, title, "order-" + anchor.SaveLabel, null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not change anything. " + ex.Message;
                return res;
            }

            string beforeHash = HashFile(paths.PluginsTxt);
            for (int i = 0; i < fullEntries.Count; i++) fullEntries[i].Name = afterFull[i];
            for (int i = 0; i < lightEntries.Count; i++) lightEntries[i].Name = afterLight[i];
            try
            {
                WritePluginsFile(paths.PluginsTxt, pf);
            }
            catch (Exception ex)
            {
                res.BackupFolder = backup.Folder;
                res.Message = "I could not write Plugins.txt (" + ex.Message + "). The backup is at: " + backup.Folder;
                return res;
            }

            StringBuilder before = new StringBuilder();
            before.AppendLine("Plugins.txt normal plugins: " + string.Join(" > ", beforeFull.ToArray()));
            before.AppendLine("Plugins.txt light plugins: " + string.Join(" > ", beforeLight.ToArray()));
            before.AppendLine("Saves folder: not changed.");
            StringBuilder after = new StringBuilder();
            after.AppendLine("Plugins.txt normal plugins: " + string.Join(" > ", afterFull.ToArray()));
            after.AppendLine("Plugins.txt light plugins: " + string.Join(" > ", afterLight.ToArray()));
            after.AppendLine("Order now matches " + anchor.DisplayName + ". Mod files and saves were not changed.");

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = "order";
            rec.Title = title;
            rec.Before = before.ToString().TrimEnd();
            rec.After = after.ToString().TrimEnd();
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.PluginsChanged = true;
            rec.PluginsPath = paths.PluginsTxt;
            rec.PluginsBeforeHash = beforeHash;
            rec.PluginsAfterHash = HashFile(paths.PluginsTxt);
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        private static List<PluginsTxtEntry> BuildOrder(List<PluginsTxtEntry> current, List<string> saveOrder)
        {
            List<PluginsTxtEntry> result = new List<PluginsTxtEntry>();
            HashSet<PluginsTxtEntry> used = new HashSet<PluginsTxtEntry>();
            if (saveOrder != null)
            {
                foreach (string name in saveOrder)
                {
                    PluginsTxtEntry found = null;
                    foreach (PluginsTxtEntry e in current)
                    {
                        if (used.Contains(e)) continue;
                        if (e.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) { found = e; break; }
                    }
                    if (found != null)
                    {
                        result.Add(found);
                        used.Add(found);
                    }
                }
            }
            foreach (PluginsTxtEntry e in current)
            {
                if (!used.Contains(e)) result.Add(e);
            }
            return result;
        }

        private static bool SameNames(List<PluginsTxtEntry> a, List<PluginsTxtEntry> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!object.ReferenceEquals(a[i], b[i])) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------
        // Fix: disable plugin and skip save / skip only
        // ------------------------------------------------------------------

        public static FixResult DoDisableAndSkip(AppPaths paths, CheckResult r, string pluginName, string modName, string saveFile, string skipNote, string title)
        {
            FixResult res = new FixResult();
            if (string.IsNullOrEmpty(paths.PluginsTxt) || !File.Exists(paths.PluginsTxt)) { res.Message = "Plugins.txt was not found."; return res; }
            string guard = GuardPluginsEdit(paths);
            if (guard != null) { res.Message = guard; return res; }

            PluginsFileData pf = ReadPluginsFile(paths.PluginsTxt);
            int idx = FindEntry(pf, pluginName);
            bool pluginWasEnabled = idx >= 0 && pf.Entries[idx].Enabled;
            bool pluginWillChange = false;
            if (idx < 0)
            {
                res.Message = pluginName + " is not listed in Plugins.txt. Nothing was changed.";
                return res;
            }
            if (pluginWasEnabled) pluginWillChange = true;

            Dictionary<string, string> skipped = LoadSkipped();
            bool skipWillChange = !string.IsNullOrEmpty(saveFile) && !skipped.ContainsKey(saveFile);
            if (!pluginWillChange && !skipWillChange)
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = "That fix was already done. Nothing was changed.";
                return res;
            }

            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, title, "disable-" + modName, null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not change anything. " + ex.Message;
                return res;
            }

            string beforeHash = HashFile(paths.PluginsTxt);
            bool pluginsChanged = false;
            string priorState = "";
            try
            {
                if (pluginWillChange)
                {
                    pf.Entries[idx].Enabled = false;
                    WritePluginsFile(paths.PluginsTxt, pf);
                    pluginsChanged = true;
                }
                if (skipWillChange)
                {
                    priorState = File.Exists(StatePath) ? File.ReadAllText(StatePath, Encoding.UTF8) : "";
                    skipped[saveFile] = skipNote ?? "";
                    SaveSkipped(skipped);
                }
            }
            catch (Exception ex)
            {
                // Put back anything that changed, then stop.
                if (pluginsChanged) SafePluginBackupFromFolder(backup.Folder, paths.PluginsTxt);
                if (skipWillChange) RestoreStateText(priorState);
                res.BackupFolder = backup.Folder;
                res.Message = "I could not finish the change (" + ex.Message + "), so I put it back. The backup is at: " + backup.Folder;
                return res;
            }

            StringBuilder before = new StringBuilder();
            before.AppendLine(pluginName + ": " + (pluginWasEnabled ? "ON (*" + pluginName + " in Plugins.txt)" : "already OFF in Plugins.txt"));
            before.AppendLine((string.IsNullOrEmpty(saveFile) ? "Save" : Path.GetFileName(saveFile)) + ": not skipped");
            before.AppendLine("Save files on disk: not changed.");
            StringBuilder after = new StringBuilder();
            after.AppendLine(pluginName + ": " + (pluginWasEnabled ? "OFF in Plugins.txt. Its files stay in Data." : "still OFF in Plugins.txt. Its files stay in Data."));
            if (skipWillChange) after.AppendLine(Path.GetFileName(saveFile) + ": marked SKIPPED. The save file stays on disk.");
            after.AppendLine("Save files on disk: not deleted or changed.");
            if (pluginName.Length > 0 && modName.Length > 0) after.AppendLine(modName + " was turned off only in Plugins.txt.");

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = pluginWillChange ? "disable_and_skip" : "skip";
            rec.Title = title;
            rec.Before = before.ToString().TrimEnd();
            rec.After = after.ToString().TrimEnd();
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.PluginsChanged = pluginsChanged;
            rec.PluginsPath = paths.PluginsTxt;
            rec.PluginsBeforeHash = beforeHash;
            rec.PluginsAfterHash = pluginsChanged ? HashFile(paths.PluginsTxt) : "";
            rec.StatePath = skipWillChange ? StatePath : "";
            if (skipWillChange)
            {
                SkipMark sm = new SkipMark();
                sm.FileName = saveFile;
                sm.Note = skipNote ?? "";
                rec.AddedSkips.Add(sm);
            }
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        public static FixResult DoSkipSaves(AppPaths paths, string title, string label, List<string> saveFiles, List<string> notes)
        {
            FixResult res = new FixResult();
            if (saveFiles == null || saveFiles.Count == 0) { res.Message = "There is no save to skip."; return res; }
            Dictionary<string, string> skipped = LoadSkipped();
            List<SkipMark> adds = new List<SkipMark>();
            for (int i = 0; i < saveFiles.Count; i++)
            {
                string file = saveFiles[i];
                if (string.IsNullOrEmpty(file)) continue;
                if (skipped.ContainsKey(file)) continue;
                SkipMark sm = new SkipMark();
                sm.FileName = file;
                sm.Note = (notes != null && i < notes.Count) ? (notes[i] ?? "") : "";
                adds.Add(sm);
            }
            if (adds.Count == 0)
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = "Those saves were already skipped. Nothing was changed.";
                return res;
            }

            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, title, "skip-save", null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not change anything. " + ex.Message;
                return res;
            }

            string priorState = File.Exists(StatePath) ? File.ReadAllText(StatePath, Encoding.UTF8) : "";
            try
            {
                foreach (SkipMark sm in adds)
                {
                    skipped[sm.FileName] = sm.Note;
                }
                SaveSkipped(skipped);
            }
            catch (Exception ex)
            {
                RestoreStateText(priorState);
                res.BackupFolder = backup.Folder;
                res.Message = "I could not save the skipped list (" + ex.Message + "). Nothing was changed. The backup is at: " + backup.Folder;
                return res;
            }

            StringBuilder before = new StringBuilder();
            before.AppendLine(label + ": not skipped");
            before.AppendLine("Save files on disk: not changed.");
            StringBuilder after = new StringBuilder();
            foreach (SkipMark sm in adds) after.AppendLine(Path.GetFileName(sm.FileName) + ": marked SKIPPED. The save file stays on disk.");
            after.AppendLine("Save files on disk: not deleted or changed.");

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = "skip";
            rec.Title = title;
            rec.Before = before.ToString().TrimEnd();
            rec.After = after.ToString().TrimEnd();
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.StatePath = StatePath;
            rec.AddedSkips.AddRange(adds);
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        private static void RestoreStateText(string prior)
        {
            try
            {
                if (prior.Length == 0)
                {
                    if (File.Exists(StatePath)) File.Delete(StatePath);
                }
                else
                {
                    string dir = Path.GetDirectoryName(StatePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(StatePath, prior, new UTF8Encoding(false));
                }
            }
            catch
            {
            }
        }

        private static void SafePluginBackupFromFolder(string backupFolder, string pluginsPath)
        {
            try
            {
                string src = Path.Combine(backupFolder, "Plugins.txt");
                if (File.Exists(src)) File.Copy(src, pluginsPath, true);
            }
            catch
            {
            }
        }

        // ------------------------------------------------------------------
        // Fix: re-enable plugin
        // ------------------------------------------------------------------

        public static FixResult DoEnablePlugins(AppPaths paths, CheckResult r, List<string> pluginNames, string title)
        {
            FixResult res = new FixResult();
            if (pluginNames == null || pluginNames.Count == 0) { res.Message = "There is no plugin to turn on."; return res; }
            if (string.IsNullOrEmpty(paths.PluginsTxt) || !File.Exists(paths.PluginsTxt)) { res.Message = "Plugins.txt was not found."; return res; }
            string guard = GuardPluginsEdit(paths);
            if (guard != null) { res.Message = guard; return res; }

            PluginsFileData pf = ReadPluginsFile(paths.PluginsTxt);
            List<PluginsTxtEntry> changed = new List<PluginsTxtEntry>();
            foreach (string name in pluginNames)
            {
                int idx = FindEntry(pf, name);
                if (idx >= 0)
                {
                    if (!pf.Entries[idx].Enabled)
                    {
                        pf.Entries[idx].Enabled = true;
                        changed.Add(pf.Entries[idx]);
                    }
                }
                else
                {
                    string file = Path.Combine(paths.DataFolder ?? "", name);
                    if (!File.Exists(file))
                    {
                        res.Message = name + " is not in Data. Nothing was changed.";
                        return res;
                    }
                    PluginsTxtEntry entry = new PluginsTxtEntry();
                    entry.Name = name;
                    entry.Enabled = true;
                    pf.Entries.Add(entry);
                    changed.Add(entry);
                }
            }
            if (changed.Count == 0)
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = "The plugin is already turned on. Nothing was changed.";
                return res;
            }

            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, title, "enable-plugin", null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not change anything. " + ex.Message;
                return res;
            }
            string beforeHash = HashFile(paths.PluginsTxt);
            try
            {
                WritePluginsFile(paths.PluginsTxt, pf);
            }
            catch (Exception ex)
            {
                SafePluginBackupFromFolder(backup.Folder, paths.PluginsTxt);
                res.BackupFolder = backup.Folder;
                res.Message = "I could not write Plugins.txt (" + ex.Message + "). Nothing was changed. The backup is at: " + backup.Folder;
                return res;
            }

            List<string> names = new List<string>();
            foreach (PluginsTxtEntry e in changed) names.Add(e.Name);
            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = "enable";
            rec.Title = title;
            rec.Before = "Plugins.txt: " + string.Join(", ", names.ToArray()) + " was OFF or not listed. Save files were not changed.";
            rec.After = "Plugins.txt: " + string.Join(", ", names.ToArray()) + " is ON. Mod files are still in Data. Save files were not changed.";
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.PluginsChanged = true;
            rec.PluginsPath = paths.PluginsTxt;
            rec.PluginsBeforeHash = beforeHash;
            rec.PluginsAfterHash = HashFile(paths.PluginsTxt);
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        // ------------------------------------------------------------------
        // Fix: master order / master off
        // ------------------------------------------------------------------

        public static FixResult DoMasterFix(AppPaths paths, CheckResult r, string master, string dependent, bool enableFirst, string title)
        {
            FixResult res = new FixResult();
            if (string.IsNullOrEmpty(paths.PluginsTxt) || !File.Exists(paths.PluginsTxt)) { res.Message = "Plugins.txt was not found."; return res; }
            string guard = GuardPluginsEdit(paths);
            if (guard != null) { res.Message = guard; return res; }

            PluginsFileData pf = ReadPluginsFile(paths.PluginsTxt);
            int mi = FindEntry(pf, master);
            int di = FindEntry(pf, dependent);
            if (di < 0 || !pf.Entries[di].Enabled)
            {
                res.Message = dependent + " is not turned on in Plugins.txt. Nothing was changed.";
                return res;
            }
            if (mi < 0)
            {
                string file = Path.Combine(paths.DataFolder ?? "", master);
                if (!File.Exists(file))
                {
                    res.Message = master + " is not in Data. Nothing was changed.";
                    return res;
                }
                PluginsTxtEntry added = new PluginsTxtEntry();
                added.Name = master;
                added.Enabled = true;
                pf.Entries.Add(added);
                mi = pf.Entries.Count - 1;
            }

            bool enableChanged = (!pf.Entries[mi].Enabled) && enableFirst;
            if (enableFirst) pf.Entries[mi].Enabled = true;

            bool light = IsLightPlugin(dependent, r, paths);
            List<PluginsTxtEntry> group = new List<PluginsTxtEntry>();
            foreach (PluginsTxtEntry e in pf.Entries)
            {
                if (!e.Enabled) continue;
                if (IsLightPlugin(e.Name, r, paths) != light) continue;
                group.Add(e);
            }
            List<string> beforeNames = new List<string>();
            foreach (PluginsTxtEntry e in group) beforeNames.Add(e.Name);
            PluginsTxtEntry masterEntry = pf.Entries[mi];
            PluginsTxtEntry depEntry = pf.Entries[di];
            bool masterIsLight = IsLightPlugin(masterEntry.Name, r, paths);
            if (masterIsLight != light)
            {
                res.Message = master + " and " + dependent + " are different plugin types. I cannot reorder them safely.";
                return res;
            }
            // Keep all entries in current order, then move master right before dependent.
            List<PluginsTxtEntry> arranged = new List<PluginsTxtEntry>();
            foreach (PluginsTxtEntry e in group)
            {
                if (object.ReferenceEquals(e, masterEntry)) continue;
                if (object.ReferenceEquals(e, depEntry))
                {
                    arranged.Add(masterEntry);
                    arranged.Add(depEntry);
                }
                else
                {
                    arranged.Add(e);
                }
            }
            if (arranged.Count != group.Count) arranged.Add(masterEntry);

            bool orderChanged = !SameNames(group, arranged);
            if (!enableChanged && !orderChanged)
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = master + " already loads before " + dependent + ". Nothing was changed.";
                return res;
            }

            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, title, "master-order", null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not change anything. " + ex.Message;
                return res;
            }
            string beforeHash = HashFile(paths.PluginsTxt);
            // Assign the names of the arranged entries to the group's original enabled slots.
            List<string> afterNames = new List<string>();
            foreach (PluginsTxtEntry e in arranged) afterNames.Add(e.Name);
            for (int i = 0; i < group.Count; i++) group[i].Name = afterNames[i];
            if (enableFirst) pf.Entries[mi].Enabled = true;
            try
            {
                WritePluginsFile(paths.PluginsTxt, pf);
            }
            catch (Exception ex)
            {
                SafePluginBackupFromFolder(backup.Folder, paths.PluginsTxt);
                res.BackupFolder = backup.Folder;
                res.Message = "I could not write Plugins.txt (" + ex.Message + "). Nothing was changed. The backup is at: " + backup.Folder;
                return res;
            }

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = enableFirst ? "master_off" : "master_order";
            rec.Title = title;
            rec.Before = "Plugins.txt: " + master + (enableChanged ? " was OFF and loaded after " : " loaded after ") + dependent + ".\nOrder: " + string.Join(" > ", beforeNames.ToArray());
            rec.After = "Plugins.txt: " + master + " is ON and loads before " + dependent + ".\nOrder: " + string.Join(" > ", afterNames.ToArray()) + "\nMod files and saves were not changed.";
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.PluginsChanged = true;
            rec.PluginsPath = paths.PluginsTxt;
            rec.PluginsBeforeHash = beforeHash;
            rec.PluginsAfterHash = HashFile(paths.PluginsTxt);
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        // ------------------------------------------------------------------
        // Fix: clean leftovers / temp save
        // ------------------------------------------------------------------

        public static FixResult DoCleanupFiles(AppPaths paths, string title, List<string> files, bool tempSaves)
        {
            FixResult res = new FixResult();
            if (files == null || files.Count == 0) { res.Message = "There are no files to clean up."; return res; }
            string guard = GuardGameChange(paths);
            if (guard != null) { res.Message = guard; return res; }

            string dataRoot = "";
            string savesRoot = "";
            try
            {
                if (!string.IsNullOrEmpty(paths.DataFolder)) dataRoot = Path.GetFullPath(paths.DataFolder).TrimEnd('\\') + "\\";
                if (!string.IsNullOrEmpty(paths.SavesFolder)) savesRoot = Path.GetFullPath(paths.SavesFolder).TrimEnd('\\') + "\\";
            }
            catch
            {
                res.Message = "The folder path is not valid. Nothing was changed.";
                return res;
            }

            List<string> safeFiles = new List<string>();
            foreach (string f in files)
            {
                if (string.IsNullOrEmpty(f)) continue;
                string full;
                try { full = Path.GetFullPath(f); } catch { continue; }
                if (tempSaves)
                {
                    if (!full.StartsWith(savesRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!full.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                    if (full.EndsWith(".ess", StringComparison.OrdinalIgnoreCase)) continue;
                    FileInfo fi = new FileInfo(full);
                    if (!fi.Exists || fi.Length != 0) continue;
                }
                else
                {
                    if (!full.StartsWith(dataRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!full.EndsWith(".bsa", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!File.Exists(full)) continue;
                }
                if (!safeFiles.Contains(full)) safeFiles.Add(full);
            }
            if (safeFiles.Count == 0)
            {
                res.Success = true;
                res.NoChange = true;
                res.Message = "Those files are already gone. Nothing was changed.";
                return res;
            }

            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, title, tempSaves ? "remove-temp-save" : "cleanup-leftovers", tempSaves ? null : safeFiles);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup, so I did not delete anything. " + ex.Message;
                return res;
            }

            List<FileRestore> restore = new List<FileRestore>();
            foreach (string f in safeFiles)
            {
                string rel;
                if (tempSaves) rel = "Saves\\" + Path.GetFileName(f);
                else if (!backup.ExtraRelative.TryGetValue(f, out rel)) rel = "";
                if (string.IsNullOrEmpty(rel) || !File.Exists(Path.Combine(backup.Folder, rel)))
                {
                    res.BackupFolder = backup.Folder;
                    res.Message = "I could not find the backup copy of " + Path.GetFileName(f) + ", so I did not delete anything. The backup is at: " + backup.Folder;
                    return res;
                }
                FileRestore fr = new FileRestore();
                fr.OriginalPath = f;
                fr.BackupRelative = rel;
                restore.Add(fr);
            }

            StringBuilder before = new StringBuilder();
            foreach (string f in safeFiles)
            {
                FileInfo fi = new FileInfo(f);
                before.AppendLine((tempSaves ? "Saves\\" : "Data\\") + fi.Name + " existed (" + fi.Length.ToString(CultureInfo.InvariantCulture) + " bytes)");
            }
            before.AppendLine("Save (.ess) files: not touched.");
            List<string> deleted = new List<string>();
            try
            {
                foreach (string f in safeFiles)
                {
                    File.Delete(f);
                    deleted.Add(f);
                }
            }
            catch (Exception ex)
            {
                // Put back any file that was already deleted.
                foreach (string f in deleted)
                {
                    foreach (FileRestore fr in restore)
                    {
                        if (!fr.OriginalPath.Equals(f, StringComparison.OrdinalIgnoreCase)) continue;
                        try { File.Copy(Path.Combine(backup.Folder, fr.BackupRelative), f, true); } catch { }
                    }
                }
                res.BackupFolder = backup.Folder;
                res.Message = "I could not delete a file (" + ex.Message + "), so I put the deleted files back. The backup is at: " + backup.Folder;
                return res;
            }

            StringBuilder after = new StringBuilder();
            foreach (string f in safeFiles) after.AppendLine(Path.GetFileName(f) + ": deleted (backed up first)");
            after.AppendLine("Save (.ess) files: not touched or deleted.");

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = tempSaves ? "cleanup_tmp" : "cleanup_files";
            rec.Title = title;
            rec.Before = before.ToString().TrimEnd();
            rec.After = after.ToString().TrimEnd();
            rec.BackupFolder = backup.Folder;
            rec.Undoable = true;
            rec.Undone = false;
            rec.RestoreFiles.AddRange(restore);
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        // ------------------------------------------------------------------
        // Backup only
        // ------------------------------------------------------------------

        public static FixResult DoBackupNow(AppPaths paths)
        {
            FixResult res = new FixResult();
            BackupInfo backup;
            try
            {
                backup = CreateBackup(paths, "Manual backup from Buffy chat", "backup-now", null);
            }
            catch (Exception ex)
            {
                res.Message = "I could not make the backup: " + ex.Message;
                return res;
            }

            FixRecord rec = new FixRecord();
            rec.Id = NextRecordId();
            rec.Timestamp = DateTime.Now;
            rec.Kind = "backup";
            rec.Title = "Manual backup";
            rec.Before = "No files changed.";
            rec.After = "Copied Saves folder (" + backup.SaveFilesCopied.ToString(CultureInfo.InvariantCulture) + " files) and " + (backup.PluginsCopied ? "Plugins.txt" : "Plugins.txt was not found") + " to a new backup folder.";
            rec.BackupFolder = backup.Folder;
            rec.Undoable = false;
            rec.Undone = false;
            WriteRecord(rec);
            LogFix(rec);

            res.Success = true;
            res.Record = rec;
            res.BackupFolder = backup.Folder;
            res.Before = rec.Before;
            res.After = rec.After;
            return res;
        }

        // ------------------------------------------------------------------
        // Undo last fix
        // ------------------------------------------------------------------

        public static UndoResult UndoLast(AppPaths paths)
        {
            UndoResult res = new UndoResult();
            FixRecord rec = PeekUndoable();
            if (rec == null)
            {
                res.Message = "There is no fix to undo.";
                return res;
            }
            if (rec.RestoreFiles.Count > 0)
            {
                string gameGuard = GuardGameChange(paths);
                if (gameGuard != null) { res.Message = gameGuard; return res; }
            }
            if (rec.PluginsChanged)
            {
                string lockGuard = GuardPluginsEdit(paths);
                if (lockGuard != null) { res.Message = lockGuard; return res; }
            }

            // Check all backup pieces first. If anything is missing, change nothing.
            if (rec.PluginsChanged)
            {
                if (string.IsNullOrEmpty(paths.PluginsTxt) || !File.Exists(rec.BackupFolder + "\\Plugins.txt"))
                {
                    res.Message = "The backup copy of Plugins.txt is missing. Nothing was changed.";
                    return res;
                }
                string currentHash = HashFile(paths.PluginsTxt);
                if (!string.IsNullOrEmpty(rec.PluginsAfterHash) && currentHash != rec.PluginsAfterHash)
                {
                    res.Message = "Plugins.txt changed after this fix, so I did not undo it. Nothing was changed. Check my mods again, or use the backup folder: " + rec.BackupFolder;
                    return res;
                }
                if (string.IsNullOrEmpty(paths.PluginsTxt)) { res.Message = "Plugins.txt path is missing. Nothing was changed."; return res; }
            }
            foreach (FileRestore fr in rec.RestoreFiles)
            {
                string src = Path.Combine(rec.BackupFolder, fr.BackupRelative);
                if (!File.Exists(src))
                {
                    res.Message = "The backup copy of " + Path.GetFileName(fr.OriginalPath) + " is missing. Nothing was changed.";
                    return res;
                }
            }

            List<string> changes = new List<string>();
            try
            {
                if (rec.PluginsChanged)
                {
                    string backupPlugins = Path.Combine(rec.BackupFolder, "Plugins.txt");
                    File.Copy(backupPlugins, paths.PluginsTxt, true);
                    changes.Add("Restored Plugins.txt from the backup (" + paths.PluginsTxt + ").");
                }
                foreach (FileRestore fr in rec.RestoreFiles)
                {
                    if (File.Exists(fr.OriginalPath))
                    {
                        changes.Add("Left " + Path.GetFileName(fr.OriginalPath) + " in place because a file with that name already exists.");
                        continue;
                    }
                    string dir = Path.GetDirectoryName(fr.OriginalPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.Copy(Path.Combine(rec.BackupFolder, fr.BackupRelative), fr.OriginalPath, true);
                    changes.Add("Restored " + Path.GetFileName(fr.OriginalPath) + " from the backup.");
                }
                if (rec.AddedSkips.Count > 0)
                {
                    Dictionary<string, string> skipped = LoadSkipped();
                    List<string> removed = new List<string>();
                    foreach (SkipMark sm in rec.AddedSkips)
                    {
                        if (skipped.Remove(sm.FileName)) removed.Add(Path.GetFileName(sm.FileName));
                    }
                    SaveSkipped(skipped);
                    foreach (string name in removed) changes.Add("Removed the skip mark from " + name + ". The save file was always kept.");
                }
            }
            catch (Exception ex)
            {
                res.Message = "I could not finish the undo: " + ex.Message + ". The backup is still at: " + rec.BackupFolder;
                return res;
            }

            rec.Undone = true;
            WriteRecord(rec);

            StringBuilder afterText = new StringBuilder();
            afterText.AppendLine("Your files are back to how they were before: " + rec.Title);
            foreach (string line in changes) afterText.AppendLine(line);
            afterText.AppendLine("Save files were not deleted or changed.");

            List<string> logChanged = new List<string>();
            foreach (string line in changes) logChanged.Add(line);
            if (logChanged.Count == 0) logChanged.Add("No files restored.");
            FixRecord next = PeekUndoable();
            string undoLine = next != null
                ? "Another fix can be undone: " + next.Title
                : "No more fixes to undo.";
            AppendLogEntry(DateTime.Now, "UNDO", rec.Title, rec.BackupFolder, logChanged, rec.After, afterText.ToString().TrimEnd(), undoLine);

            res.Success = true;
            res.Record = rec;
            res.AfterText = afterText.ToString().TrimEnd();
            res.Changes = changes;
            res.Message = "Done. I undid: " + rec.Title;
            return res;
        }
    }
}
