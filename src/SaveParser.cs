using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace SkyrimModCheck
{
    /// <summary>
    /// Read-only Skyrim Special Edition .ess save reader.
    /// Reads the header and the plugin lists. Body state is not needed and is not kept.
    /// </summary>
    public static class SaveParser
    {
        private const int MaxBodyPrefix = 1024 * 1024;

        public static SaveInfo ParseFile(string path)
        {
            SaveInfo info = new SaveInfo();
            info.FilePath = path;
            info.FileName = Path.GetFileName(path);
            FillNameInfo(info);
            info.StatusKind = "ok";
            info.StatusLabel = "OK";

            try
            {
                FileInfo fi = new FileInfo(path);
                info.SizeBytes = fi.Length;
                info.SavedAt = fi.LastWriteTime;
            }
            catch
            {
                info.SavedAt = DateTime.MinValue;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                ParseBytes(bytes, info);
            }
            catch (Exception ex)
            {
                info.HeaderRead = false;
                info.PluginsRead = false;
                info.ReadError = "Could not read this save: " + ex.Message;
            }
            return info;
        }

        private static void FillNameInfo(SaveInfo info)
        {
            string baseName = Path.GetFileNameWithoutExtension(info.FileName);
            string[] parts = baseName.Split('_');
            string prefix = parts.Length > 0 ? parts[0] : baseName;
            Match m = Regex.Match(prefix, @"^(.*?)(\d+)$");
            if (m.Success) info.SaveLabel = m.Groups[1].Value + " " + m.Groups[2].Value;
            else info.SaveLabel = prefix;

            info.IsAutosave = prefix.StartsWith("Autosave", StringComparison.OrdinalIgnoreCase);
            info.IsQuicksave = prefix.StartsWith("Quicksave", StringComparison.OrdinalIgnoreCase);
            info.CellId = parts.Length >= 5 ? parts[4] : "";
            info.SaveNumber = 0;
            info.Character = "Unknown";
            info.Level = 0;
            info.Location = "Unknown";
        }

        private static void ParseBytes(byte[] b, SaveInfo info)
        {
            if (b.Length < 17 || Encoding.ASCII.GetString(b, 0, 13) != "TESV_SAVEGAME")
            {
                info.ReadError = "This is not a Skyrim save file (the TESV_SAVEGAME marker is missing).";
                return;
            }

            int o = 13;
            uint headerSize = U32(b, o); o += 4;
            int headerStart = o;
            uint version = U32(b, o); o += 4;
            uint saveNumber = U32(b, o); o += 4;
            string playerName = ReadLenString(b, ref o);
            uint level = U32(b, o); o += 4;
            string location = ReadLenString(b, ref o);
            string gameDate = ReadLenString(b, ref o);
            string race = ReadLenString(b, ref o);
            o += 2; // player sex
            o += 8; // experience floats
            ulong filetime = U64(b, o); o += 8;
            uint shotWidth = U32(b, o); o += 4;
            uint shotHeight = U32(b, o); o += 4;
            ushort compression = 0;
            if (version >= 12)
            {
                compression = U16(b, o); o += 2;
            }

            info.HeaderRead = true;
            info.SaveNumber = (int)saveNumber;
            info.Character = string.IsNullOrEmpty(playerName) ? "Unknown" : playerName;
            info.Level = (int)level;
            info.Location = string.IsNullOrEmpty(location) ? "Unknown" : location;

            try
            {
                if (filetime > 0)
                {
                    DateTime utc = DateTime.FromFileTimeUtc((long)filetime);
                    info.SavedAt = utc.ToLocalTime();
                }
            }
            catch
            {
                // Keep the file time.
            }

            if (version != 12)
            {
                info.PluginsRead = false;
                info.ReadError = "This save uses header version " + version + ". Skyrim Mod Check reads Special Edition saves (version 12).";
                return;
            }

            if (shotWidth > 8192 || shotHeight > 8192)
            {
                info.PluginsRead = false;
                info.ReadError = "The save header has an invalid screenshot size.";
                return;
            }

            long pixels = (long)shotWidth * (long)shotHeight * 4L;
            long bodyPosLong = (long)o + pixels;
            if (bodyPosLong < 0 || bodyPosLong > b.Length)
            {
                info.PluginsRead = false;
                info.ReadError = "The save file ends before its plugin list.";
                return;
            }
            int bodyPos = (int)bodyPosLong;

            byte[] body;
            if (compression == 0)
            {
                int len = Math.Min(MaxBodyPrefix, b.Length - bodyPos);
                body = new byte[len];
                Buffer.BlockCopy(b, bodyPos, body, 0, len);
            }
            else if (compression == 1 || compression == 2)
            {
                if (bodyPos + 8 > b.Length)
                {
                    info.PluginsRead = false;
                    info.ReadError = "The save file ends before the compressed block.";
                    return;
                }
                uint uncompressedLen = U32(b, bodyPos);
                uint compressedLen = U32(b, bodyPos + 4);
                int compPos = bodyPos + 8;
                if (uncompressedLen == 0 || uncompressedLen > 512u * 1024u * 1024u)
                {
                    info.PluginsRead = false;
                    info.ReadError = "The save has an invalid uncompressed size.";
                    return;
                }
                if (compressedLen == 0 || (long)compPos + compressedLen > b.Length)
                {
                    info.PluginsRead = false;
                    info.ReadError = "The save file ends before the compressed block.";
                    return;
                }
                int limit = (int)Math.Min((uint)MaxBodyPrefix, uncompressedLen);
                if (compression == 2)
                {
                    body = Lz4DecodePrefix(b, compPos, (int)compressedLen, limit);
                }
                else
                {
                    body = ZlibDecodePrefix(b, compPos, (int)compressedLen, limit);
                }
            }
            else
            {
                info.PluginsRead = false;
                info.ReadError = "The save uses an unknown compression type (" + compression + ").";
                return;
            }

            try
            {
                int q = 0;
                if (body.Length < 5) throw new Exception("body is too short");
                byte formVersion = body[q]; q++;
                uint pluginInfoSize = (uint)(body[q] | (body[q + 1] << 8) | (body[q + 2] << 16) | (body[q + 3] << 24));
                q += 4;
                int infoStart = q;
                if (pluginInfoSize == 0 || (long)infoStart + pluginInfoSize > body.Length)
                {
                    throw new Exception("plugin list extends past the decoded header");
                }

                int fullCount = body[q]; q++;
                for (int i = 0; i < fullCount; i++)
                {
                    info.FullPlugins.Add(ReadLenString(body, ref q));
                }

                if (formVersion >= 78)
                {
                    if (q + 2 > body.Length) throw new Exception("light plugin count is missing");
                    int lightCount = body[q] | (body[q + 1] << 8); q += 2;
                    for (int i = 0; i < lightCount; i++)
                    {
                        info.LightPlugins.Add(ReadLenString(body, ref q));
                    }
                }

                info.PluginsRead = true;
                info.ReadError = "";
            }
            catch (Exception ex)
            {
                info.PluginsRead = false;
                info.FullPlugins.Clear();
                info.LightPlugins.Clear();
                info.ReadError = "Could not read the plugin list: " + ex.Message + ".";
            }
        }

        private static string ReadLenString(byte[] b, ref int o)
        {
            if (o < 0 || o + 2 > b.Length) throw new Exception("string length is missing");
            int n = b[o] | (b[o + 1] << 8);
            o += 2;
            if (n > 4096 || o + n > b.Length) throw new Exception("string extends past the end of the block");
            string s = PluginParser.Ansi.GetString(b, o, n);
            o += n;
            return s.TrimEnd('\0');
        }

        private static ushort U16(byte[] b, int o)
        {
            Check(b, o, 2);
            return (ushort)(b[o] | (b[o + 1] << 8));
        }

        private static uint U32(byte[] b, int o)
        {
            Check(b, o, 4);
            return (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24));
        }

        private static ulong U64(byte[] b, int o)
        {
            Check(b, o, 8);
            ulong lo = U32(b, o);
            ulong hi = U32(b, o + 4);
            return lo | (hi << 32);
        }

        private static void Check(byte[] b, int o, int count)
        {
            if (o < 0 || o + count > b.Length) throw new Exception("save header ends too soon");
        }

        /// <summary>
        /// Decodes the start of a raw LZ4 block. Stops once outLimit bytes are ready.
        /// </summary>
        public static byte[] Lz4DecodePrefix(byte[] src, int srcOff, int srcLen, int outLimit)
        {
            if (outLimit <= 0) return new byte[0];
            byte[] dst = new byte[outLimit];
            int si = srcOff;
            int se = srcOff + srcLen;
            int di = 0;

            while (si < se && di < outLimit)
            {
                int token = src[si++];
                int litLen = token >> 4;
                if (litLen == 15)
                {
                    int x;
                    do
                    {
                        if (si >= se) throw new Exception("LZ4 literal length is cut off");
                        x = src[si++];
                        litLen += x;
                    } while (x == 255);
                }

                if (litLen > 0)
                {
                    if (si + litLen > se) throw new Exception("LZ4 literals are cut off");
                    int copy = Math.Min(litLen, outLimit - di);
                    Buffer.BlockCopy(src, si, dst, di, copy);
                    si += litLen;
                    di += copy;
                    if (di >= outLimit) break;
                }

                if (si >= se) break; // A block can end with literals only.

                if (si + 2 > se) throw new Exception("LZ4 offset is cut off");
                int offset = src[si] | (src[si + 1] << 8);
                si += 2;
                if (offset <= 0 || offset > di) throw new Exception("LZ4 offset points before the output");

                int matchLen = token & 15;
                if (matchLen == 15)
                {
                    int x;
                    do
                    {
                        if (si >= se) throw new Exception("LZ4 match length is cut off");
                        x = src[si++];
                        matchLen += x;
                    } while (x == 255);
                }
                matchLen += 4;

                int refPos = di - offset;
                for (int k = 0; k < matchLen && di < outLimit; k++)
                {
                    dst[di++] = dst[refPos++];
                }
            }

            if (di < outLimit)
            {
                byte[] shorter = new byte[di];
                Buffer.BlockCopy(dst, 0, shorter, 0, di);
                return shorter;
            }
            return dst;
        }

        private static byte[] ZlibDecodePrefix(byte[] src, int srcOff, int srcLen, int outLimit)
        {
            if (srcLen <= 2) throw new Exception("zlib block is too short");
            using (MemoryStream input = new MemoryStream(src, srcOff + 2, srcLen - 2, false))
            using (DeflateStream inflate = new DeflateStream(input, CompressionMode.Decompress))
            {
                byte[] dst = new byte[outLimit];
                int total = 0;
                while (total < outLimit)
                {
                    int want = Math.Min(16384, outLimit - total);
                    int got = inflate.Read(dst, total, want);
                    if (got <= 0) break;
                    total += got;
                }
                if (total < outLimit)
                {
                    byte[] shorter = new byte[total];
                    Buffer.BlockCopy(dst, 0, shorter, 0, total);
                    return shorter;
                }
                return dst;
            }
        }
    }
}
