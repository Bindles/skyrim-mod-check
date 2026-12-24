using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SkyrimModCheck
{
    /// <summary>
    /// Finds the usual Skyrim Special Edition folders. This class only reads game files.
    /// It writes settings only when the user clicks Save in the Folders dialog.
    /// </summary>
    public static class PathFinder
    {
        public const string GameFolderName = "Skyrim Special Edition";

        public static AppPaths AutoDetect()
        {
            AppPaths p = new AppPaths();
            p.GameFolder = FindGameFolder();
            p.PluginsTxt = FindPluginsTxt();
            p.SavesFolder = FindSavesFolder();
            return p;
        }

        public static string SettingsFile()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(local, "SkyrimModCheck"), "settings.ini");
        }

        public static AppPaths Load(bool applySettings)
        {
            AppPaths p = AutoDetect();
            if (!applySettings) return p;

            try
            {
                string file = SettingsFile();
                if (!File.Exists(file)) return p;
                string[] lines = File.ReadAllLines(file);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    if (value.Length == 0) continue;
                    if (key.Equals("GameFolder", StringComparison.OrdinalIgnoreCase)) p.GameFolder = NormalizeGameFolder(value);
                    else if (key.Equals("PluginsTxt", StringComparison.OrdinalIgnoreCase)) p.PluginsTxt = value;
                    else if (key.Equals("SavesFolder", StringComparison.OrdinalIgnoreCase)) p.SavesFolder = value;
                }
            }
            catch
            {
                // Settings are optional. Automatic paths stay in use.
            }
            return p;
        }

        public static void SaveSettings(AppPaths paths)
        {
            try
            {
                string file = SettingsFile();
                string dir = Path.GetDirectoryName(file);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Skyrim Mod Check folder settings. These paths are read only.");
                sb.AppendLine("GameFolder=" + (paths.GameFolder ?? ""));
                sb.AppendLine("PluginsTxt=" + (paths.PluginsTxt ?? ""));
                sb.AppendLine("SavesFolder=" + (paths.SavesFolder ?? ""));
                File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // If settings cannot be saved, the app still works for this session.
            }
        }

        public static void ClearSettings()
        {
            try
            {
                string file = SettingsFile();
                if (File.Exists(file)) File.Delete(file);
            }
            catch
            {
            }
        }

        public static string NormalizeGameFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return folder;
            string p = folder.Trim().Trim('"').TrimEnd('\\', '/');
            if (p.Length == 0) return p;

            // If she picks the Data folder, use its parent.
            string leaf = Path.GetFileName(p);
            if (!string.IsNullOrEmpty(leaf) && leaf.Equals("Data", StringComparison.OrdinalIgnoreCase))
            {
                string parent = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(parent)) return parent;
            }
            return p;
        }

        public static string FindGameFolder()
        {
            List<string> candidates = new List<string>();
            string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            AddDir(candidates, pf86, "Steam", "steamapps", "common", GameFolderName);
            AddDir(candidates, pf, "Steam", "steamapps", "common", GameFolderName);

            // Steam's saved install path.
            try
            {
                object steamPath = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                string sp = steamPath as string;
                if (!string.IsNullOrEmpty(sp))
                {
                    AddDir(candidates, sp, "steamapps", "common", GameFolderName);
                }
            }
            catch
            {
            }

            // Other Steam libraries.
            List<string> steamRoots = new List<string>();
            if (!string.IsNullOrEmpty(pf86)) steamRoots.Add(Path.Combine(pf86, "Steam"));
            if (!string.IsNullOrEmpty(pf)) steamRoots.Add(Path.Combine(pf, "Steam"));
            foreach (string root in steamRoots)
            {
                try
                {
                    string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                    if (!File.Exists(vdf)) continue;
                    string text = File.ReadAllText(vdf);
                    MatchCollection matches = Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\"");
                    foreach (Match m in matches)
                    {
                        string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                        AddDir(candidates, lib, "steamapps", "common", GameFolderName);
                    }
                }
                catch
                {
                }
            }

            foreach (string c in candidates)
            {
                if (Directory.Exists(Path.Combine(c, "Data"))) return c;
            }
            return candidates.Count > 0 ? candidates[0] : "";
        }

        public static string FindPluginsTxt()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(local, "Skyrim Special Edition", "Plugins.txt");
        }

        public static string FindSavesFolder()
        {
            List<string> candidates = new List<string>();
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                AddDir(candidates, docs, "My Games", GameFolderName, "Saves");
            }
            catch
            {
            }

            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            AddDir(candidates, profile, "Documents", "My Games", GameFolderName, "Saves");
            AddDir(candidates, profile, "OneDrive", "Documents", "My Games", GameFolderName, "Saves");

            string[] envNames = new string[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" };
            foreach (string envName in envNames)
            {
                string root = Environment.GetEnvironmentVariable(envName);
                AddDir(candidates, root, "Documents", "My Games", GameFolderName, "Saves");
            }

            try
            {
                if (Directory.Exists(profile))
                {
                    foreach (string dir in Directory.GetDirectories(profile, "OneDrive*"))
                    {
                        AddDir(candidates, dir, "Documents", "My Games", GameFolderName, "Saves");
                    }
                }
            }
            catch
            {
            }

            // A folder that exists and has saves wins.
            foreach (string c in candidates)
            {
                try
                {
                    if (Directory.Exists(c) && Directory.GetFiles(c, "*.ess").Length > 0) return c;
                }
                catch
                {
                }
            }
            foreach (string c in candidates)
            {
                if (Directory.Exists(c)) return c;
            }
            return candidates.Count > 0 ? candidates[0] : "";
        }

        private static void AddDir(List<string> list, string root, params string[] parts)
        {
            if (string.IsNullOrEmpty(root)) return;
            string p = root;
            foreach (string part in parts) p = Path.Combine(p, part);
            p = p.Replace('/', '\\');
            foreach (string existing in list)
            {
                if (existing.Equals(p, StringComparison.OrdinalIgnoreCase)) return;
            }
            list.Add(p);
        }
    }
}
