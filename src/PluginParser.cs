using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SkyrimModCheck
{
    /// <summary>
    /// Reads plugin files and Plugins.txt. It never opens a game file for writing.
    /// </summary>
    public static class PluginParser
    {
        public const uint FlagEsm = 0x00000001;
        public const uint FlagLight = 0x00000200;

        public static Encoding Ansi
        {
            get { return Encoding.GetEncoding(1252); }
        }

        public static List<PluginsTxtEntry> ReadPluginsTxt(string path, out string error)
        {
            error = "";
            List<PluginsTxtEntry> entries = new List<PluginsTxtEntry>();
            try
            {
                if (!File.Exists(path))
                {
                    error = "Plugins.txt was not found.";
                    return entries;
                }
                string[] lines = File.ReadAllLines(path);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    bool enabled = line.StartsWith("*");
                    string name = enabled ? line.Substring(1).Trim() : line;
                    if (name.Length == 0) continue;
                    entries.Add(new PluginsTxtEntry { Name = name, Enabled = enabled });
                }
            }
            catch (Exception ex)
            {
                error = "Could not read Plugins.txt: " + ex.Message;
            }
            return entries;
        }

        /// <summary>
        /// Reads the TES4 header of a plugin. Only the first block of the file is read.
        /// </summary>
        public static PluginRow ParsePlugin(string filePath, string displayName, bool enabled)
        {
            PluginRow row = new PluginRow();
            row.Name = displayName;
            row.NameKey = (displayName ?? "").ToLowerInvariant();
            row.FilePath = filePath;
            row.Enabled = enabled;
            row.Masters = new List<string>();
            row.IsLight = HasExtension(displayName, ".esl");
            row.IsEsm = HasExtension(displayName, ".esm");
            row.Error = "";

            try
            {
                if (!File.Exists(filePath))
                {
                    row.Exists = false;
                    row.Error = "File not found in Data.";
                    return row;
                }
                FileInfo fi = new FileInfo(filePath);
                row.Exists = true;
                row.Size = fi.Length;
                row.Modified = fi.LastWriteTime;

                if (fi.Length < 24)
                {
                    row.Error = "File is too small to be a Skyrim plugin (" + fi.Length + " bytes).";
                    return row;
                }

                byte[] header = new byte[24];
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    int got = ReadFully(fs, header, 0, 24);
                    if (got < 24)
                    {
                        row.Error = "File header is incomplete.";
                        return row;
                    }
                }

                string signature = Encoding.ASCII.GetString(header, 0, 4);
                if (signature != "TES4")
                {
                    row.Error = "This is not a Skyrim plugin file (the TES4 header is missing).";
                    return row;
                }

                uint dataSize = BitConverter.ToUInt32(header, 4);
                uint flags = BitConverter.ToUInt32(header, 8);
                row.Flags = flags;
                row.IsLight = row.IsLight || ((flags & FlagLight) != 0);
                row.IsEsm = row.IsEsm || ((flags & FlagEsm) != 0);

                if (dataSize > 8 * 1024 * 1024 || (long)24 + dataSize > fi.Length)
                {
                    row.Error = "Plugin header is cut off. The file may be incomplete.";
                    return row;
                }

                byte[] data = new byte[dataSize];
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(24, SeekOrigin.Begin);
                    int got = ReadFully(fs, data, 0, (int)dataSize);
                    if (got < (int)dataSize)
                    {
                        row.Error = "Plugin header is cut off. The file may be incomplete.";
                        return row;
                    }
                }

                int o = 0;
                while (o + 6 <= data.Length)
                {
                    string sig = Encoding.ASCII.GetString(data, o, 4);
                    int len = BitConverter.ToUInt16(data, o + 4);
                    o += 6;
                    if (o + len > data.Length) break;
                    if (sig == "MAST" && len > 0)
                    {
                        string master = Ansi.GetString(data, o, len).TrimEnd('\0').Trim();
                        if (master.Length > 0) row.Masters.Add(master);
                    }
                    o += len;
                }

                row.HeaderValid = true;
                return row;
            }
            catch (Exception ex)
            {
                row.Exists = File.Exists(filePath);
                row.Error = "Could not read plugin header: " + ex.Message;
                return row;
            }
        }

        private static bool HasExtension(string name, string ext)
        {
            return !string.IsNullOrEmpty(name) && name.EndsWith(ext, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPluginName(string name)
        {
            return HasExtension(name, ".esp") || HasExtension(name, ".esm") || HasExtension(name, ".esl");
        }

        private static int ReadFully(Stream stream, byte[] buffer, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int read = stream.Read(buffer, offset + total, count - total);
                if (read <= 0) break;
                total += read;
            }
            return total;
        }
    }
}
