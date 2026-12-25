using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    public class UiWindowInfo
    {
        public IntPtr Handle;
        public int Pid;
        public string Title = "";
        public Rectangle Bounds;

        public string Describe()
        {
            return (string.IsNullOrEmpty(Title) ? "Skyrim Special Edition" : Title) + " (pid " + Pid.ToString(CultureInfo.InvariantCulture) + ") at (" +
                Bounds.Left.ToString(CultureInfo.InvariantCulture) + "," + Bounds.Top.ToString(CultureInfo.InvariantCulture) + ") " +
                Bounds.Width.ToString(CultureInfo.InvariantCulture) + "x" + Bounds.Height.ToString(CultureInfo.InvariantCulture);
        }
    }

    public class OcrWord
    {
        public string Text = "";
        public Rectangle Box;
    }

    public class OcrLine
    {
        public string Text = "";
        public Rectangle Box;
        public List<OcrWord> Words = new List<OcrWord>();
    }

    public class OcrMatch
    {
        public string Expected = "";
        public string LineText = "";
        public Rectangle Box;
        public int LineIndex;
    }

    public class OcrScreen
    {
        public bool Ok;
        public string Error = "";
        public string ImagePath = "";
        public int Width;
        public int Height;
        public List<OcrLine> Lines = new List<OcrLine>();

        public string Saw(int maxLines)
        {
            if (Lines.Count == 0) return "(no readable words)";
            List<string> parts = new List<string>();
            for (int i = 0; i < Lines.Count && i < maxLines; i++)
            {
                string t = (Lines[i].Text ?? "").Trim();
                if (t.Length > 0) parts.Add(t);
            }
            if (parts.Count == 0) return "(no readable words)";
            string text = string.Join(" | ", parts.ToArray());
            if (text.Length > 420) text = text.Substring(0, 417) + "...";
            return text;
        }

        public string SawAll()
        {
            if (Lines.Count == 0) return "(no readable words)";
            List<string> parts = new List<string>();
            foreach (OcrLine l in Lines)
            {
                string t = (l.Text ?? "").Trim();
                if (t.Length > 0) parts.Add(t);
            }
            if (parts.Count == 0) return "(no readable words)";
            string text = string.Join(" | ", parts.ToArray());
            if (text.Length > 900) text = text.Substring(0, 897) + "...";
            return text;
        }
    }

    public class UiResult
    {
        public bool Success;
        public bool Stopped;
        public bool DisabledConfirmed;
        public bool Uncertain;
        public string Reason = "";
        public string Summary = "";
        public string LastScreen = "";
    }

    /// <summary>
    /// Guarded game input for Buffy. Finds Skyrim, brings it to the front, reads screenshots with
    /// Windows OCR, verifies expected words before every input, logs every input, and stops on any mismatch.
    /// It never targets save slots, never presses Delete, and never clicks on a guess.
    /// </summary>
    public static class GameUi
    {
        public static volatile bool AbortRequested;
        private static volatile string _abortSource = "";

        private const int SwRestore = 9;
        private const int SwShow = 5;
        private const uint InputMouse = 0;
        private const uint InputKeyboard = 1;
        private const uint MouseMove = 0x0001;
        private const uint MouseLeftDown = 0x0002;
        private const uint MouseLeftUp = 0x0004;
        private const uint MouseWheel = 0x0800;
        private const uint MouseAbsolute = 0x8000;
        private const uint MouseVirtualDesk = 0x4000;
        private const uint KeyScancode = 0x0008;
        private const uint KeyUp = 0x0002;
        private const int SmXVirtualScreen = 76;
        private const int SmYVirtualScreen = 77;
        private const int SmCxVirtualScreen = 78;
        private const int SmCyVirtualScreen = 79;

        private const ushort VkEscape = 0x1B;
        private const ushort VkReturn = 0x0D;
        private const ushort VkT = 0x54;
        private const ushort VkDown = 0x28;
        private const ushort VkUp = 0x26;
        private const ushort VkControl = 0x11;
        private const ushort VkMenu = 0x12;
        private const ushort VkX = 0x58;
        private const ushort VkDelete = 0x2E;
        // Skyrim's own menu cursor sits at this screen-pixel offset after it is pushed to the top-left corner.
        private const int CursorClampX = 4;
        private const int CursorClampY = 5;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point32
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int dx, dy;
            public uint mouseData, dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public ushort wVk, wScan;
            public uint dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct Input
        {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public MouseInput mouse;
            [FieldOffset(8)] public KeyboardInput keyboard;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int max);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int command);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point32 p);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);

        public static bool IsSkyrimRunning()
        {
            try { return Process.GetProcessesByName("SkyrimSE").Length > 0; }
            catch { return false; }
        }

        public static void ResetAbort()
        {
            AbortRequested = false;
            _abortSource = "";
        }

        public static void RequestAbort(string source)
        {
            if (!AbortRequested) _abortSource = string.IsNullOrEmpty(source) ? "Stop" : source;
            AbortRequested = true;
        }

        private static string AbortMessage()
        {
            return "You stopped me with " + (string.IsNullOrEmpty(_abortSource) ? "Stop" : _abortSource) + ".";
        }

        private static bool StopHotkeyDown()
        {
            try
            {
                bool ctrl = (GetAsyncKeyState(VkControl) & 0x8000) != 0;
                bool alt = (GetAsyncKeyState(VkMenu) & 0x8000) != 0;
                bool x = (GetAsyncKeyState(VkX) & 0x8000) != 0;
                return ctrl && alt && x;
            }
            catch { return false; }
        }

        public static string AbortSource
        {
            get { return _abortSource; }
        }

        /// <summary>Pumps the app's message loop so the Stop button stays clickable, waits, and checks the hotkey.</summary>
        public static bool Pause(int ms)
        {
            long end = DateTime.UtcNow.Ticks + TimeSpan.FromMilliseconds(Math.Max(0, ms)).Ticks;
            while (DateTime.UtcNow.Ticks < end)
            {
                try { Application.DoEvents(); } catch { }
                if (AbortRequested) return false;
                if (StopHotkeyDown())
                {
                    RequestAbort("the Ctrl+Alt+X hotkey");
                    return false;
                }
                Thread.Sleep(35);
            }
            try { Application.DoEvents(); } catch { }
            if (AbortRequested) return false;
            if (StopHotkeyDown())
            {
                RequestAbort("the Ctrl+Alt+X hotkey");
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------------
        // Window discovery and focus
        // ------------------------------------------------------------------

        public static UiWindowInfo FindSkyrimWindow()
        {
            List<int> pids = new List<int>();
            try
            {
                foreach (Process p in Process.GetProcessesByName("SkyrimSE")) pids.Add(p.Id);
            }
            catch { }
            if (pids.Count == 0) return null;

            UiWindowInfo best = null;
            long bestArea = -1;
            EnumWindowsProc callback = delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (!pids.Contains((int)pid)) return true;
                if (!IsWindowVisible(hWnd)) return true;
                StringBuilder cls = new StringBuilder(256);
                GetClassName(hWnd, cls, cls.Capacity);
                StringBuilder title = new StringBuilder(256);
                GetWindowText(hWnd, title, title.Capacity);
                string c = cls.ToString();
                string t = title.ToString();
                if (c.IndexOf("Skyrim", StringComparison.OrdinalIgnoreCase) < 0 && t.IndexOf("Skyrim", StringComparison.OrdinalIgnoreCase) < 0) return true;
                Rect r;
                if (!GetWindowRect(hWnd, out r)) return true;
                int w = r.Right - r.Left;
                int h = r.Bottom - r.Top;
                long area = (long)Math.Max(0, w) * Math.Max(0, h);
                if (area > bestArea)
                {
                    bestArea = area;
                    UiWindowInfo info = new UiWindowInfo();
                    info.Handle = hWnd;
                    info.Pid = (int)pid;
                    info.Title = string.IsNullOrEmpty(t) ? "Skyrim Special Edition" : t;
                    info.Bounds = new Rectangle(r.Left, r.Top, w, h);
                    best = info;
                }
                return true;
            };
            try { EnumWindows(callback, IntPtr.Zero); }
            catch { }
            if (best == null)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName("SkyrimSE"))
                    {
                        if (p.MainWindowHandle == IntPtr.Zero) continue;
                        Rect r;
                        GetWindowRect(p.MainWindowHandle, out r);
                        UiWindowInfo info = new UiWindowInfo();
                        info.Handle = p.MainWindowHandle;
                        info.Pid = p.Id;
                        info.Title = "Skyrim Special Edition";
                        info.Bounds = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                        return info;
                    }
                }
                catch { }
            }
            return best;
        }

        public static bool BringToFront(UiWindowInfo win, out string error)
        {
            error = null;
            if (win == null || win.Handle == IntPtr.Zero) { error = "I could not find the Skyrim Special Edition window."; return false; }
            try
            {
                if (IsIconic(win.Handle)) ShowWindow(win.Handle, SwRestore);
                ShowWindow(win.Handle, SwShow);
                Thread.Sleep(250);
                IntPtr fg = GetForegroundWindow();
                if (fg != win.Handle)
                {
                    uint pid;
                    uint fgThread = GetWindowThreadProcessId(fg, out pid);
                    uint curThread = GetCurrentThreadId();
                    bool attached = false;
                    if (fgThread != 0 && fgThread != curThread) attached = AttachThreadInput(curThread, fgThread, true);
                    try
                    {
                        BringWindowToTop(win.Handle);
                        SetForegroundWindow(win.Handle);
                    }
                    finally
                    {
                        if (attached) AttachThreadInput(curThread, fgThread, false);
                    }
                    Thread.Sleep(300);
                }
                if (GetForegroundWindow() != win.Handle)
                {
                    // Try a short Alt tap to let Windows allow the focus change, then try once more.
                    Input[] keys = new Input[2];
                    keys[0].type = InputKeyboard;
                    keys[0].keyboard.wScan = (ushort)MapVirtualKey(0x12, 0);
                    keys[0].keyboard.dwFlags = KeyScancode;
                    keys[1] = keys[0];
                    keys[1].keyboard.dwFlags = KeyScancode | KeyUp;
                    SendInput(2, keys, Marshal.SizeOf(typeof(Input)));
                    Thread.Sleep(100);
                    SetForegroundWindow(win.Handle);
                    Thread.Sleep(300);
                }
                Rect r;
                if (GetWindowRect(win.Handle, out r))
                {
                    win.Bounds = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                }
                if (GetForegroundWindow() != win.Handle)
                {
                    error = "Skyrim is running, but I could not bring its window to the front.";
                    return false;
                }
                if (win.Bounds.Width < 640 || win.Bounds.Height < 480 || win.Bounds.Left < -2000 || win.Bounds.Top < -2000)
                {
                    error = "The Skyrim window is minimized or too small to read.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "I could not bring Skyrim to the front: " + ex.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------
        // Screenshot and OCR
        // ------------------------------------------------------------------

        public static bool Capture(UiWindowInfo win, string reason, out OcrScreen screen)
        {
            screen = new OcrScreen();
            if (win == null) { screen.Error = "Skyrim window was not found."; return false; }
            try
            {
                if (IsIconic(win.Handle)) { screen.Error = "The Skyrim window is minimized."; return false; }
                Rect r;
                if (GetWindowRect(win.Handle, out r))
                {
                    win.Bounds = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                }
                if (win.Bounds.Width < 64 || win.Bounds.Height < 64 || win.Bounds.Left <= -2000 || win.Bounds.Top <= -2000)
                {
                    screen.Error = "The Skyrim window is minimized or off screen.";
                    return false;
                }
                string dir = FixEngine.UiScreensDir;
                Directory.CreateDirectory(dir);
                string safeReason = MakeSlug(reason);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
                string path = Path.Combine(dir, stamp + "_" + safeReason + ".png");
                int n = 2;
                while (File.Exists(path))
                {
                    path = Path.Combine(dir, stamp + "_" + safeReason + "_" + n.ToString(CultureInfo.InvariantCulture) + ".png");
                    n++;
                }
                using (Bitmap bmp = new Bitmap(win.Bounds.Width, win.Bounds.Height, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(win.Bounds.Left, win.Bounds.Top, 0, 0, new Size(win.Bounds.Width, win.Bounds.Height), CopyPixelOperation.SourceCopy);
                    bmp.Save(path, ImageFormat.Png);
                }
                screen.ImagePath = path;
                screen.Width = win.Bounds.Width;
                screen.Height = win.Bounds.Height;
                string ocrError;
                if (!RunOcr(path, screen, out ocrError))
                {
                    screen.Error = ocrError;
                    return false;
                }
                screen.Ok = true;
                return true;
            }
            catch (Exception ex)
            {
                screen.Error = "I could not take a screenshot of Skyrim: " + ex.Message;
                return false;
            }
        }

        private static string MakeSlug(string text)
        {
            if (string.IsNullOrEmpty(text)) return "screen";
            StringBuilder sb = new StringBuilder();
            foreach (char c in text.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string s = sb.ToString().Trim('-');
            if (s.Length > 40) s = s.Substring(0, 40).Trim('-');
            return s.Length == 0 ? "screen" : s;
        }

        private static string EnsureOcrScript(out string error)
        {
            error = null;
            try
            {
                string scriptPath = Path.Combine(Path.GetTempPath(), "SkyrimModCheck-ocr.ps1");
                string content = null;
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream st = asm.GetManifestResourceStream("SkyrimModCheck.OcrHelper.ps1"))
                {
                    if (st != null)
                    {
                        using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                        {
                            content = sr.ReadToEnd();
                        }
                    }
                }
                if (content == null)
                {
                    error = "The built-in screen reader file is missing from this copy of the app.";
                    return null;
                }
                if (!File.Exists(scriptPath) || File.ReadAllText(scriptPath, Encoding.UTF8) != content)
                {
                    File.WriteAllText(scriptPath, content, new UTF8Encoding(false));
                }
                return scriptPath;
            }
            catch (Exception ex)
            {
                error = "I could not prepare the screen reader: " + ex.Message;
                return null;
            }
        }

        private static bool RunOcr(string imagePath, OcrScreen screen, out string error)
        {
            error = null;
            string scriptError;
            string script = EnsureOcrScript(out scriptError);
            if (script == null) { error = scriptError; return false; }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" -Path \"" + imagePath + "\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.Start();
                    Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                    Task<string> errTask = p.StandardError.ReadToEndAsync();
                    long started = DateTime.UtcNow.Ticks;
                    bool killed = false;
                    while (!p.WaitForExit(60))
                    {
                        try { Application.DoEvents(); } catch { }
                        if (AbortRequested || StopHotkeyDown())
                        {
                            if (!AbortRequested) RequestAbort("the Ctrl+Alt+X hotkey");
                            try { p.Kill(); } catch { }
                            killed = true;
                            break;
                        }
                        if (DateTime.UtcNow.Ticks - started > TimeSpan.FromSeconds(25).Ticks)
                        {
                            try { p.Kill(); } catch { }
                            killed = true;
                            break;
                        }
                    }
                    if (killed)
                    {
                        if (AbortRequested) { error = AbortMessage(); return false; }
                        error = "Windows OCR took too long to read the screen.";
                        return false;
                    }
                    try { p.WaitForExit(500); } catch { }
                    string stdout = "";
                    string stderr = "";
                    try { stdout = outTask.Result; } catch { }
                    try { stderr = errTask.Result; } catch { }
                    if (string.IsNullOrEmpty(stdout.Trim()))
                    {
                        error = "Windows OCR returned no data." + (string.IsNullOrEmpty(stderr.Trim()) ? "" : " " + stderr.Trim());
                        return false;
                    }
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = 4 * 1024 * 1024;
                    Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(stdout.Trim());
                    if (root == null) { error = "Windows OCR returned an empty result."; return false; }
                    bool ok = root.ContainsKey("ok") && Convert.ToBoolean(root["ok"]);
                    if (!ok)
                    {
                        string msg = root.ContainsKey("error") ? Convert.ToString(root["error"]) : "unknown error";
                        error = "Windows OCR could not read the screenshot: " + msg;
                        return false;
                    }
                    screen.Lines.Clear();
                    object linesObj = root.ContainsKey("lines") ? root["lines"] : null;
                    foreach (object item in AsList(linesObj))
                    {
                        Dictionary<string, object> ld = item as Dictionary<string, object>;
                        if (ld == null) continue;
                        OcrLine line = new OcrLine();
                        line.Text = GetString(ld, "text");
                        line.Box = GetRect(ld);
                        object wordsObj = ld.ContainsKey("words") ? ld["words"] : null;
                        foreach (object wi in AsList(wordsObj))
                        {
                            Dictionary<string, object> wd = wi as Dictionary<string, object>;
                            if (wd == null) continue;
                            OcrWord word = new OcrWord();
                            word.Text = GetString(wd, "text");
                            word.Box = GetRect(wd);
                            line.Words.Add(word);
                        }
                        screen.Lines.Add(line);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = "Windows OCR failed: " + ex.Message;
                return false;
            }
        }

        private static IEnumerable AsList(object value)
        {
            if (value == null) return new object[0];
            object[] arr = value as object[];
            if (arr != null) return arr;
            ArrayList al = value as ArrayList;
            if (al != null) return al;
            if (value is Dictionary<string, object>) return new object[] { value };
            return new object[0];
        }

        private static string GetString(Dictionary<string, object> d, string key)
        {
            if (!d.ContainsKey(key) || d[key] == null) return "";
            return Convert.ToString(d[key], CultureInfo.InvariantCulture);
        }

        private static int GetInt(Dictionary<string, object> d, string key)
        {
            if (!d.ContainsKey(key) || d[key] == null) return 0;
            try { return Convert.ToInt32(d[key], CultureInfo.InvariantCulture); }
            catch { return 0; }
        }

        private static Rectangle GetRect(Dictionary<string, object> d)
        {
            return new Rectangle(GetInt(d, "x"), GetInt(d, "y"), Math.Max(1, GetInt(d, "w")), Math.Max(1, GetInt(d, "h")));
        }

        // ------------------------------------------------------------------
        // OCR matching
        // ------------------------------------------------------------------

        private static List<string> Tokens(string text)
        {
            List<string> tokens = new List<string>();
            if (string.IsNullOrEmpty(text)) return tokens;
            StringBuilder sb = new StringBuilder();
            foreach (char c in text.ToUpperInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Length = 0; }
            }
            if (sb.Length > 0) tokens.Add(sb.ToString());
            return tokens;
        }

        public static OcrMatch FindExactLine(OcrScreen screen, string phrase)
        {
            return FindTokenMatch(screen, phrase, 0, int.MaxValue, true);
        }

        public static OcrMatch FindTokens(OcrScreen screen, string phrase)
        {
            return FindTokenMatch(screen, phrase, 0, int.MaxValue, false);
        }

        public static OcrMatch FindTokensLeft(OcrScreen screen, string phrase)
        {
            // The Load Order Archive list is the left half of the screen.
            int maxX = screen.Width > 0 ? (int)(screen.Width * 0.50) : int.MaxValue;
            return FindTokenMatch(screen, phrase, 0, maxX, false);
        }

        public static OcrMatch FindTokensRight(OcrScreen screen, string phrase)
        {
            // The detail panel is the right half of the screen.
            int minX = screen.Width > 0 ? (int)(screen.Width * 0.52) : 0;
            return FindTokenMatch(screen, phrase, minX, int.MaxValue, false);
        }

        private static OcrMatch FindTokenMatch(OcrScreen screen, string phrase, int minX, int maxX, bool exactLine)
        {
            if (screen == null) return null;
            List<string> want = Tokens(phrase);
            if (want.Count == 0) return null;
            for (int li = 0; li < screen.Lines.Count; li++)
            {
                OcrLine line = screen.Lines[li];
                List<string> lineTokens = Tokens(line.Text);
                if (lineTokens.Count == 0) continue;
                if (exactLine)
                {
                    if (lineTokens.Count != want.Count) continue;
                    bool same = true;
                    for (int i = 0; i < want.Count; i++) if (lineTokens[i] != want[i]) { same = false; break; }
                    if (!same) continue;
                    if (line.Box.X < minX || line.Box.X > maxX) continue;
                    OcrMatch m = new OcrMatch();
                    m.Expected = phrase;
                    m.LineText = line.Text;
                    m.Box = line.Box;
                    m.LineIndex = li;
                    return m;
                }
                else
                {
                    // Find the phrase as consecutive tokens in this line.
                    int foundAt = -1;
                    for (int start = 0; start <= lineTokens.Count - want.Count; start++)
                    {
                        bool ok = true;
                        for (int k = 0; k < want.Count; k++)
                        {
                            if (lineTokens[start + k] != want[k]) { ok = false; break; }
                        }
                        if (ok) { foundAt = start; break; }
                    }
                    if (foundAt < 0) continue;
                    Rectangle box = MatchBox(line, want.Count, foundAt);
                    if (box.X < minX || box.X > maxX) continue;
                    OcrMatch m = new OcrMatch();
                    m.Expected = phrase;
                    m.LineText = line.Text;
                    m.Box = box;
                    m.LineIndex = li;
                    return m;
                }
            }
            return null;
        }

        private static Rectangle MatchBox(OcrLine line, int tokenCount, int tokenStart)
        {
            // Build token boxes from the OCR words; fall back to the line box.
            List<string> tokenTexts = new List<string>();
            List<Rectangle> tokenBoxes = new List<Rectangle>();
            foreach (OcrWord w in line.Words)
            {
                List<string> wt = Tokens(w.Text);
                foreach (string t in wt)
                {
                    tokenTexts.Add(t);
                    tokenBoxes.Add(w.Box);
                }
            }
            if (tokenBoxes.Count == tokenTexts.Count && tokenStart + tokenCount <= tokenBoxes.Count)
            {
                int x1 = int.MaxValue, y1 = int.MaxValue, x2 = int.MinValue, y2 = int.MinValue;
                for (int i = tokenStart; i < tokenStart + tokenCount; i++)
                {
                    Rectangle b = tokenBoxes[i];
                    if (b.Left < x1) x1 = b.Left;
                    if (b.Top < y1) y1 = b.Top;
                    if (b.Right > x2) x2 = b.Right;
                    if (b.Bottom > y2) y2 = b.Bottom;
                }
                if (x2 > x1 && y2 > y1) return Rectangle.FromLTRB(x1, y1, x2, y2);
            }
            return line.Box;
        }

        private static bool LooksLikeCreationsStore(OcrScreen s)
        {
            if (s == null) return false;
            if (FindExactLine(s, "CREATIONS") == null) return false;
            if (FindTokens(s, "LOAD ORDER ARCHIVE") != null) return false;
            return FindTokens(s, "FEATURED") != null || FindTokens(s, "VERIFIED CREATORS") != null || FindTokens(s, "PURCHASE CREDITS") != null || (FindTokens(s, "LOAD ORDER") != null && FindTokens(s, "BACK") != null);
        }

        private static bool IsMainMenu(OcrScreen s)
        {
            if (s == null) return false;
            if (FindExactLine(s, "CONTINUE") == null || FindExactLine(s, "NEW") == null || FindExactLine(s, "LOAD") == null || FindExactLine(s, "CREATIONS") == null) return false;
            return !LooksLikeCreationsStore(s) && FindTokens(s, "LOAD ORDER ARCHIVE") == null;
        }

        private static bool IsCreationsStore(OcrScreen s)
        {
            return LooksLikeCreationsStore(s);
        }

        private static bool IsLoadOrderArchive(OcrScreen s)
        {
            if (s == null) return false;
            if (FindTokens(s, "CREATIONS ENABLED") != null) return true;
            if (FindTokens(s, "LOAD ORDER ARCHIVE") != null) return true;
            return FindTokens(s, "ENABLED") != null && FindTokens(s, "OPTIONS") != null;
        }

        private static bool ParseEnabledCount(OcrScreen s, out int enabled, out int total)
        {
            enabled = -1;
            total = -1;
            if (s == null) return false;
            foreach (OcrLine line in s.Lines)
            {
                List<string> t = Tokens(line.Text);
                if (!HasSequence(t, new string[] { "CREATIONS", "ENABLED" })) continue;
                Match m = Regex.Match(line.Text.ToUpperInvariant(), @"(\d+)\s+OF\s+(\d+)\s+CREATIONS\s+ENABLED");
                if (m.Success)
                {
                    int.TryParse(m.Groups[1].Value, out enabled);
                    int.TryParse(m.Groups[2].Value, out total);
                    return enabled >= 0 && total > 0;
                }
            }
            return false;
        }

        private static bool HasSequence(List<string> tokens, string[] want)
        {
            for (int start = 0; start <= tokens.Count - want.Length; start++)
            {
                bool ok = true;
                for (int k = 0; k < want.Length; k++) if (tokens[start + k] != want[k]) { ok = false; break; }
                if (ok) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Real input (SendInput only)
        // ------------------------------------------------------------------

        private static string ForegroundProblem(UiWindowInfo win)
        {
            if (win == null || win.Handle == IntPtr.Zero) return "I lost the Skyrim window.";
            if (GetForegroundWindow() != win.Handle) return "Skyrim is not the front window now, so I did not send input.";
            return null;
        }

        private static void NormalizeMouseToScreen(int x, int y, out int nx, out int ny)
        {
            int vx = GetSystemMetrics(SmXVirtualScreen);
            int vy = GetSystemMetrics(SmYVirtualScreen);
            int vw = Math.Max(2, GetSystemMetrics(SmCxVirtualScreen));
            int vh = Math.Max(2, GetSystemMetrics(SmCyVirtualScreen));
            nx = (int)Math.Round((x - vx) * 65535.0 / (vw - 1));
            ny = (int)Math.Round((y - vy) * 65535.0 / (vh - 1));
            if (nx < 0) nx = 0; if (nx > 65535) nx = 65535;
            if (ny < 0) ny = 0; if (ny > 65535) ny = 65535;
        }

        private static bool SendMouseInput(uint flags, int dx, int dy, uint data, out string error)
        {
            error = null;
            Input[] inputs = new Input[1];
            inputs[0].type = InputMouse;
            inputs[0].mouse.dx = dx;
            inputs[0].mouse.dy = dy;
            inputs[0].mouse.mouseData = data;
            inputs[0].mouse.dwFlags = flags;
            uint sent = SendInput(1, inputs, Marshal.SizeOf(typeof(Input)));
            if (sent != 1) { error = "Windows did not accept the mouse input."; return false; }
            return true;
        }

        private static bool SendMouseRelative(int totalDx, int totalDy, int steps, out string error)
        {
            error = null;
            if (steps < 1) steps = 1;
            int sentX = 0, sentY = 0;
            for (int i = 1; i <= steps; i++)
            {
                error = ForegroundProblem(_moveWin);
                if (error != null) return false;
                if (AbortRequested) { error = AbortMessage(); return false; }
                int tx = (int)Math.Round((double)totalDx * i / steps);
                int ty = (int)Math.Round((double)totalDy * i / steps);
                if (!SendMouseInput(MouseMove, tx - sentX, ty - sentY, 0, out error)) return false;
                sentX = tx;
                sentY = ty;
                Thread.Sleep(6);
            }
            return true;
        }

        [ThreadStatic] private static UiWindowInfo _moveWin;

        /// <summary>
        /// Moves Skyrim's own menu cursor (raw relative mouse input) to a point in the window.
        /// The cursor is first pushed to the top-left corner, then moved by the measured raw scale.
        /// </summary>
        public static bool MoveGameCursor(UiWindowInfo win, Point screenPoint, out string error)
        {
            error = ForegroundProblem(win);
            if (error != null) return false;
            if (!win.Bounds.Contains(screenPoint)) { error = "That point is outside the Skyrim window."; return false; }
            _moveWin = win;
            if (!SendMouseRelative(-3000, -3000, 50, out error)) return false;
            if (!Pause(160)) { error = AbortMessage(); return false; }
            error = ForegroundProblem(win);
            if (error != null) return false;
            double scaleX = win.Bounds.Width / 1280.0;
            double scaleY = win.Bounds.Height / 720.0;
            if (scaleX <= 0) scaleX = 1.0;
            if (scaleY <= 0) scaleY = 1.0;
            double localX = screenPoint.X - win.Bounds.Left;
            double localY = screenPoint.Y - win.Bounds.Top;
            int rawX = (int)Math.Round((localX - CursorClampX) / scaleX);
            int rawY = (int)Math.Round((localY - CursorClampY) / scaleY);
            int steps = Math.Max(12, Math.Min(60, Math.Max(Math.Abs(rawX), Math.Abs(rawY)) / 25));
            if (!SendMouseRelative(rawX, rawY, steps, out error)) return false;
            if (!Pause(180)) { error = AbortMessage(); return false; }
            return true;
        }

        /// <summary>Moves Skyrim's cursor to the top-left corner so it does not cover menu text.</summary>
        public static bool ParkCursor(UiWindowInfo win, out string error)
        {
            error = ForegroundProblem(win);
            if (error != null) return false;
            _moveWin = win;
            if (!SendMouseRelative(-3000, -3000, 50, out error)) return false;
            if (!Pause(180)) { error = AbortMessage(); return false; }
            error = ForegroundProblem(win);
            if (error != null) return false;
            return true;
        }

        public static bool SendClick(UiWindowInfo win, Point screenPoint, out string error)
        {
            error = ForegroundProblem(win);
            if (error != null) return false;
            if (!win.Bounds.Contains(screenPoint)) { error = "That click point is outside the Skyrim window."; return false; }
            if (!MoveGameCursor(win, screenPoint, out error)) return false;
            error = ForegroundProblem(win);
            if (error != null) return false;
            if (!SendMouseInput(MouseLeftDown, 0, 0, 0, out error)) return false;
            Thread.Sleep(140);
            if (!SendMouseInput(MouseLeftUp, 0, 0, 0, out error)) return false;
            Thread.Sleep(120);
            return true;
        }

        public static bool SendKey(UiWindowInfo win, ushort vk, out string error)
        {
            error = null;
            if (vk == VkDelete) { error = "The Delete key is blocked. Buffy never presses Delete."; return false; }
            bool allowed = vk == VkEscape || vk == VkReturn || vk == VkT || vk == VkDown || vk == VkUp;
            if (!allowed) { error = "That key is not allowed for game input."; return false; }
            error = ForegroundProblem(win);
            if (error != null) return false;
            Input[] inputs = new Input[2];
            inputs[0].type = InputKeyboard;
            inputs[0].keyboard.wScan = (ushort)MapVirtualKey(vk, 0);
            inputs[0].keyboard.dwFlags = KeyScancode;
            inputs[1] = inputs[0];
            inputs[1].keyboard.dwFlags = KeyScancode | KeyUp;
            if (SendInput(1, new Input[] { inputs[0] }, Marshal.SizeOf(typeof(Input))) != 1) { error = "Windows did not accept the key press."; return false; }
            Thread.Sleep(90);
            if (SendInput(1, new Input[] { inputs[1] }, Marshal.SizeOf(typeof(Input))) != 1) { error = "Windows did not accept the key release."; return false; }
            Thread.Sleep(150);
            return true;
        }

        public static bool SendWheel(UiWindowInfo win, Point screenPoint, int notches, out string error)
        {
            error = ForegroundProblem(win);
            if (error != null) return false;
            if (!win.Bounds.Contains(screenPoint)) { error = "That point is outside the Skyrim window."; return false; }
            // Skyrim uses the desktop pointer position to decide which list the wheel scrolls.
            SetCursorPos(screenPoint.X, screenPoint.Y);
            if (!Pause(180)) { error = AbortMessage(); return false; }
            int count = Math.Abs(notches);
            int delta = notches < 0 ? -120 : 120;
            for (int i = 0; i < count; i++)
            {
                error = ForegroundProblem(win);
                if (error != null) return false;
                if (AbortRequested) { error = AbortMessage(); return false; }
                if (!SendMouseInput(MouseWheel, 0, 0, unchecked((uint)delta), out error)) return false;
                Thread.Sleep(140);
            }
            error = ForegroundProblem(win);
            if (error != null) return false;
            return true;
        }

        // ------------------------------------------------------------------
        // Flow helper
        // ------------------------------------------------------------------

        private class UiRun
        {
            public UiWindowInfo Win;
            public Action<string> Say;

            public string WindowText()
            {
                return Win != null ? Win.Describe() : "not found";
            }

            public bool Pause(int ms)
            {
                return GameUi.Pause(ms);
            }

            public bool Announce(string step, string text, int pauseMs)
            {
                try { if (Say != null) Say(text); } catch { }
                return Pause(pauseMs);
            }

            public UiResult Stopped()
            {
                UiResult r = new UiResult();
                r.Success = false;
                r.Stopped = true;
                r.Reason = GameUi.AbortMessage();
                return r;
            }

            public UiResult Failed(string reason, OcrScreen screen)
            {
                UiResult r = new UiResult();
                r.Success = false;
                r.Stopped = false;
                r.Reason = reason;
                r.LastScreen = screen != null ? screen.ImagePath : "";
                return r;
            }

            public void LogCheck(string title, OcrScreen screen, string result)
            {
                FixEngine.LogUiEntry(title, WindowText(), screen != null ? screen.ImagePath : "(no screenshot)",
                    screen != null ? screen.SawAll() : "(no screen)", "None (screen check only)", result);
            }

            public void LogInput(string title, OcrScreen afterScreen, string action, string result, string beforePath)
            {
                string actionText = action;
                if (!string.IsNullOrEmpty(beforePath)) actionText += "  [screen before input: " + beforePath + "]";
                FixEngine.LogUiEntry(title, WindowText(), afterScreen != null ? afterScreen.ImagePath : "(no screenshot)",
                    afterScreen != null ? afterScreen.SawAll() : "(no screen)", actionText, result);
            }
        }

        private static OcrScreen CaptureAttempt(UiRun run, string reason, out string error)
        {
            error = null;
            OcrScreen s;
            if (!Capture(run.Win, reason, out s))
            {
                error = s.Error;
                return s;
            }
            if (AbortRequested)
            {
                error = AbortMessage();
                return s;
            }
            return s;
        }

        private static OcrScreen WaitForScreen(UiRun run, string reason, int timeoutMs, Func<OcrScreen, bool> check)
        {
            long end = DateTime.UtcNow.Ticks + TimeSpan.FromMilliseconds(timeoutMs).Ticks;
            OcrScreen last = null;
            while (true)
            {
                string err;
                OcrScreen s = CaptureAttempt(run, reason, out err);
                if (s != null && s.Ok)
                {
                    last = s;
                    if (check(s)) return s;
                }
                if (AbortRequested) return last;
                if (DateTime.UtcNow.Ticks >= end) return last;
                if (!Pause(800)) return last;
            }
        }

        // ------------------------------------------------------------------
        // Flow: harmless Creations open and close
        // ------------------------------------------------------------------

        public static UiResult TestCreationsHarmless(UiWindowInfo win, Action<string> say)
        {
            ResetAbort();
            UiRun run = new UiRun();
            run.Win = win;
            run.Say = say;
            UiResult res;

            // Step 1: main menu
            if (!run.Announce("test 1", "Step 1 of 3: I will take a screenshot of Skyrim and check that it is on the main menu.", 900)) return run.Stopped();
            string err;
            OcrScreen s = CaptureAttempt(run, "test-1-main-menu", out err);
            if (s == null || !s.Ok)
            {
                run.LogCheck("Harmless test: main menu", s, "FAILED: " + (s != null && !string.IsNullOrEmpty(s.Error) ? s.Error : err));
                res = run.Failed("I could not read the Skyrim screen. " + (s != null && !string.IsNullOrEmpty(s.Error) ? s.Error : err), s);
                return res;
            }
            if (s != null && s.Ok && !IsMainMenu(s))
            {
                // The game cursor may cover a menu word. Moving it to the corner is harmless (no click).
                string parkErr1;
                string beforePark = s.ImagePath;
                if (ParkCursor(win, out parkErr1))
                {
                    string err2;
                    OcrScreen s2 = CaptureAttempt(run, "test-1-main-menu-parked", out err2);
                    if (s2 != null && s2.Ok)
                    {
                        run.LogInput("Harmless test: main menu", s2, "Move game cursor to top-left corner (no click) with SendInput", IsMainMenu(s2) ? "OK. Main menu found after moving the cursor away from the menu." : "Moved the cursor away; screen is not the main menu. I saw: " + s2.Saw(10), beforePark);
                        s = s2;
                    }
                }
            }
            if (!IsMainMenu(s))
            {
                run.LogCheck("Harmless test: main menu", s, "FAILED: I expected the main menu with CONTINUE, NEW, LOAD, and CREATIONS. I saw: " + s.Saw(10));
                return run.Failed("I expected the Skyrim main menu with CONTINUE, NEW, LOAD, and CREATIONS. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Harmless test: main menu", s, "OK. Skyrim main menu found (CONTINUE, NEW, LOAD, CREATIONS).");
            OcrMatch creations = FindExactLine(s, "CREATIONS");
            if (creations == null)
            {
                return run.Failed("I could read the main menu, but I could not find the CREATIONS button. I saw: " + s.Saw(10), s);
            }

            // Step 2: click Creations
            if (!run.Announce("test 2", "Step 2 of 3: I will click CREATIONS, then check that the Creations screen opens.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "test-2-before-click", out err);
            if (s == null || !s.Ok)
            {
                run.LogCheck("Harmless test: click Creations", s, "FAILED: " + (s != null ? s.Error : err));
                return run.Failed("I could not take a screenshot before the click. " + (s != null ? s.Error : err), s);
            }
            creations = FindExactLine(s, "CREATIONS");
            if (!IsMainMenu(s) || creations == null)
            {
                run.LogCheck("Harmless test: click Creations", s, "FAILED: The main menu was not there before the click. I saw: " + s.Saw(10));
                return run.Failed("The main menu was not there before the click, so I did not click. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Harmless test: click Creations", s, "OK. Main menu and CREATIONS button confirmed before clicking.");
            string beforePath = s.ImagePath;
            Point clickPoint = new Point(win.Bounds.Left + creations.Box.X + creations.Box.Width / 2, win.Bounds.Top + creations.Box.Y + creations.Box.Height / 2);
            if (!run.Pause(350)) return run.Stopped();
            if (!SendClick(win, clickPoint, out err))
            {
                run.LogInput("Harmless test: click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ")", "FAILED: " + err, beforePath);
                return run.Failed("I did not click CREATIONS. " + err, s);
            }
            s = WaitForScreen(run, "test-2-after-click", 30000, new Func<OcrScreen, bool>(IsCreationsStore));
            if (s == null || !s.Ok)
            {
                run.LogInput("Harmless test: click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ") with SendInput", "FAILED: Could not read the screen after the click.", beforePath);
                return run.Failed("I clicked CREATIONS, but I could not read the skyrim screen after the click. " + (s != null ? s.Error : err), s);
            }
            if (!IsCreationsStore(s))
            {
                run.LogInput("Harmless test: click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ") with SendInput", "FAILED: The Creations screen did not appear. I saw: " + s.Saw(10), beforePath);
                return run.Failed("I clicked CREATIONS, but the Creations screen did not appear. I saw: " + s.Saw(10), s);
            }
            run.LogInput("Harmless test: click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ") with SendInput", "OK. The Creations screen opened (FEATURED list is visible).", beforePath);

            // Step 3: close with Escape
            if (!run.Announce("test 3", "Step 3 of 3: I will press Escape to close Creations, then check that the main menu is back.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "test-3-before-escape", out err);
            if (s == null || !s.Ok)
            {
                run.LogCheck("Harmless test: close Creations", s, "FAILED: " + (s != null ? s.Error : err));
                return run.Failed("I could not take a screenshot before pressing Escape. " + (s != null ? s.Error : err), s);
            }
            if (!IsCreationsStore(s))
            {
                run.LogCheck("Harmless test: close Creations", s, "FAILED: The Creations screen was not there before Escape. I saw: " + s.Saw(10));
                return run.Failed("The Creations screen was not there before Escape, so I did not press it. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Harmless test: close Creations", s, "OK. Creations screen confirmed before pressing Escape.");
            beforePath = s.ImagePath;
            if (!run.Pause(350)) return run.Stopped();
            if (!SendKey(win, VkEscape, out err))
            {
                run.LogInput("Harmless test: close Creations", s, "Press Escape", "FAILED: " + err, beforePath);
                return run.Failed("I did not press Escape. " + err, s);
            }
            string parkErr;
            if (!ParkCursor(win, out parkErr))
            {
                if (AbortRequested) return run.Stopped();
                run.LogInput("Harmless test: close Creations", s, "Press Escape, then move game cursor to the top-left corner (no click)", "Escape sent, but I could not move the cursor away: " + parkErr, beforePath);
                return run.Failed("I pressed Escape, but I could not move the cursor away to read the screen. " + parkErr, s);
            }
            s = WaitForScreen(run, "test-3-after-escape", 6000, new Func<OcrScreen, bool>(IsMainMenu));
            if (s == null || !s.Ok)
            {
                run.LogInput("Harmless test: close Creations", s, "Press Escape, then move game cursor to top-left corner with SendInput (no click)", "FAILED: Could not read the screen after Escape.", beforePath);
                return run.Failed("I pressed Escape, but I could not read the screen afterwards.", s);
            }
            if (!IsMainMenu(s))
            {
                run.LogInput("Harmless test: close Creations", s, "Press Escape, then move game cursor to top-left corner with SendInput (no click)", "FAILED: The main menu did not come back. I saw: " + s.Saw(10), beforePath);
                return run.Failed("I pressed Escape, but the main menu did not come back. I saw: " + s.Saw(10), s);
            }
            run.LogInput("Harmless test: close Creations", s, "Press Escape, then move game cursor to top-left corner with SendInput (no click)", "OK. The main menu is back. I opened Creations and closed it again without changing anything.", beforePath);

            res = new UiResult();
            res.Success = true;
            res.Summary = "The test passed. I found the Skyrim window, read the screen, clicked CREATIONS, checked the Creations screen, and closed it again with Escape. Nothing was changed.";
            res.LastScreen = s.ImagePath;
            FixEngine.LogUiEntry("Harmless test: finished", run.WindowText(), s.ImagePath, s.SawAll(), "None", "PASS. Window detection, screenshot reading, one mouse click, and Escape worked. No game setting or save was changed.");
            return res;
        }

        // ------------------------------------------------------------------
        // Flow: turn off one plugin in Creations > Load Order Archive
        // ------------------------------------------------------------------

        public static UiResult TurnOffPlugin(UiWindowInfo win, string pluginName, string modName, Action<string> say)
        {
            ResetAbort();
            UiRun run = new UiRun();
            run.Win = win;
            run.Say = say;
            string mod = string.IsNullOrEmpty(modName) ? pluginName : modName;
            string err;
            UiResult res;

            // Step 1: main menu
            if (!run.Announce("turn off 1", "Step 1 of 8: I will check that Skyrim is on the main menu.", 900)) return run.Stopped();
            OcrScreen s = CaptureAttempt(run, "turnoff-1-main-menu", out err);
            if (s == null || !s.Ok)
            {
                run.LogCheck("Turn off " + mod + ": main menu", s, "FAILED: " + (s != null ? s.Error : err));
                return run.Failed("I could not read the Skyrim screen. " + (s != null ? s.Error : err), s);
            }
            if (!IsMainMenu(s))
            {
                string parkErr;
                string beforePark = s.ImagePath;
                if (ParkCursor(win, out parkErr))
                {
                    string err2;
                    OcrScreen s2 = CaptureAttempt(run, "turnoff-1-main-menu-parked", out err2);
                    if (s2 != null && s2.Ok)
                    {
                        run.LogInput("Turn off " + mod + ": main menu", s2, "Move game cursor to top-left corner (no click) with SendInput", IsMainMenu(s2) ? "OK. Main menu found after moving the cursor away from the menu." : "Moved the cursor away; screen is not the main menu. I saw: " + s2.Saw(10), beforePark);
                        s = s2;
                    }
                }
            }
            if (!IsMainMenu(s))
            {
                run.LogCheck("Turn off " + mod + ": main menu", s, "FAILED: I expected the Skyrim main menu. I saw: " + s.Saw(10));
                return run.Failed("I expected the Skyrim main menu with CONTINUE, NEW, LOAD, and CREATIONS. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Turn off " + mod + ": main menu", s, "OK. Skyrim main menu found.");

            // Step 2: click Creations
            if (!run.Announce("turn off 2", "Step 2 of 8: I will click CREATIONS, then check that the Creations screen opens.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-2-before-click", out err);
            if (s == null || !s.Ok) { return run.Failed("I could not take a screenshot before clicking CREATIONS. " + (s != null ? s.Error : err), s); }
            OcrMatch creations = FindExactLine(s, "CREATIONS");
            if (!IsMainMenu(s) || creations == null)
            {
                run.LogCheck("Turn off " + mod + ": click Creations", s, "FAILED: Main menu or CREATIONS button was not there. I saw: " + s.Saw(10));
                return run.Failed("The main menu or CREATIONS button was not there, so I did not click. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Turn off " + mod + ": click Creations", s, "OK. Main menu and CREATIONS button confirmed before clicking.");
            string beforePath = s.ImagePath;
            Point clickPoint = new Point(win.Bounds.Left + creations.Box.X + creations.Box.Width / 2, win.Bounds.Top + creations.Box.Y + creations.Box.Height / 2);
            if (!run.Pause(350)) return run.Stopped();
            if (!SendClick(win, clickPoint, out err))
            {
                run.LogInput("Turn off " + mod + ": click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ")", "FAILED: " + err, beforePath);
                return run.Failed("I did not click CREATIONS. " + err, s);
            }
            s = WaitForScreen(run, "turnoff-2-after-click", 30000, new Func<OcrScreen, bool>(IsCreationsStore));
            if (s == null || !s.Ok || !IsCreationsStore(s))
            {
                run.LogInput("Turn off " + mod + ": click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ") with SendInput", "FAILED: The Creations screen did not appear. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), beforePath);
                return run.Failed("I clicked CREATIONS, but the Creations screen did not appear. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), s);
            }
            run.LogInput("Turn off " + mod + ": click Creations", s, "Click CREATIONS at (" + clickPoint.X + "," + clickPoint.Y + ") with SendInput", "OK. The Creations screen opened.", beforePath);

            // Step 3: press T for Load Order Archive
            if (!run.Announce("turn off 3", "Step 3 of 8: I will press T to open Load Order Archive, then check that screen.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-3-before-t", out err);
            if (s == null || !s.Ok) { return run.Failed("I could not take a screenshot before pressing T. " + (s != null ? s.Error : err), s); }
            if (!IsCreationsStore(s))
            {
                run.LogCheck("Turn off " + mod + ": open Load Order Archive", s, "FAILED: The Creations screen was not there before T. I saw: " + s.Saw(10));
                return run.Failed("The Creations screen was not there before pressing T, so I did not press it. I saw: " + s.Saw(10), s);
            }
            run.LogCheck("Turn off " + mod + ": open Load Order Archive", s, "OK. Creations screen (with LOAD ORDER, not yet the archive) confirmed before pressing T.");
            beforePath = s.ImagePath;
            if (!run.Pause(350)) return run.Stopped();
            if (!SendKey(win, VkT, out err))
            {
                run.LogInput("Turn off " + mod + ": open Load Order Archive", s, "Press T (open Load Order)", "FAILED: " + err, beforePath);
                return run.Failed("I did not press T. " + err, s);
            }
            s = WaitForScreen(run, "turnoff-3-after-t", 6000, new Func<OcrScreen, bool>(IsLoadOrderArchive));
            if (s == null || !s.Ok || !IsLoadOrderArchive(s))
            {
                run.LogInput("Turn off " + mod + ": open Load Order Archive", s, "Press T with SendInput on the verified Creations screen", "FAILED: Load Order Archive did not appear. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), beforePath);
                return run.Failed("I pressed T, but Load Order Archive did not appear. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), s);
            }
            run.LogInput("Turn off " + mod + ": open Load Order Archive", s, "Press T with SendInput on the verified Creations screen", "OK. Load Order Archive opened.", beforePath);
            int enabledBefore = -1, totalBefore = -1;
            ParseEnabledCount(s, out enabledBefore, out totalBefore);

            // Step 4: scroll until the mod row is visible
            if (!run.Announce("turn off 4", "Step 4 of 8: I will scroll the Load Order Archive list and look for \"" + mod + "\". I will not click a mod yet.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-4-start-scroll", out err);
            if (s == null || !s.Ok || !IsLoadOrderArchive(s))
            {
                run.LogCheck("Turn off " + mod + ": find in list", s, "FAILED: I could not confirm Load Order Archive before scrolling. I saw: " + (s != null ? s.Saw(10) : "(no screen)"));
                return run.Failed("I could not confirm Load Order Archive before scrolling. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), s);
            }
            OcrMatch modRow = FindTokensLeft(s, mod);
            int lastEnabled = -1, lastTotal = -1;
            ParseEnabledCount(s, out lastEnabled, out lastTotal);
            string lastSignature = "";
            int stableRounds = 0;
            int round = 0;
            while (modRow == null && round < 18)
            {
                round++;
                string signature = RowSignature(s);
                if (signature == lastSignature) stableRounds++;
                else { stableRounds = 0; lastSignature = signature; }
                if (stableRounds >= 2)
                {
                    run.LogCheck("Turn off " + mod + ": find in list", s, "FAILED: The list stopped scrolling and \"" + mod + "\" was not read. I saw: " + s.Saw(12));
                    return run.Failed("I scrolled the Load Order Archive list, but I could not read \"" + mod + "\". The list stopped moving. I saw: " + s.Saw(12), s);
                }
                // Move Skyrim's cursor over the list (no click), then scroll down 3 notches.
                int listX = win.Bounds.Left + (int)(s.Width * 0.25);
                int listY = win.Bounds.Top + (int)(s.Height * 0.45);
                Point listPoint = new Point(listX, listY);
                string pointerError = ForegroundProblem(win);
                if (pointerError == null) MoveGameCursor(win, listPoint, out pointerError);
                if (pointerError != null)
                {
                    run.LogInput("Turn off " + mod + ": scroll list", s, "Move game cursor to list (no click)", "FAILED: " + pointerError, s.ImagePath);
                    return run.Failed("I could not move the mouse over the list. " + pointerError, s);
                }
                if (!run.Pause(250)) return run.Stopped();
                string wheelError;
                if (!SendWheel(win, listPoint, -3, out wheelError))
                {
                    if (AbortRequested) return run.Stopped();
                    run.LogInput("Turn off " + mod + ": scroll list", s, "Move pointer to list and scroll wheel down 3 notches", "FAILED: " + wheelError, s.ImagePath);
                    return run.Failed("I could not scroll the list. " + wheelError, s);
                }
                if (!run.Pause(650)) return run.Stopped();
                OcrScreen after = CaptureAttempt(run, "turnoff-4-scroll-" + round.ToString(CultureInfo.InvariantCulture), out err);
                if (after == null || !after.Ok)
                {
                    run.LogInput("Turn off " + mod + ": scroll list", after, "Move pointer to list and scroll wheel down 3 notches", "FAILED: I could not read the screen after scrolling. " + (after != null ? after.Error : err), s.ImagePath);
                    return run.Failed("I could not read the screen after scrolling. " + (after != null ? after.Error : err), after);
                }
                if (!IsLoadOrderArchive(after))
                {
                    run.LogInput("Turn off " + mod + ": scroll list", after, "Move pointer to list and scroll wheel down 3 notches", "FAILED: Load Order Archive was not on screen after scrolling. I saw: " + after.Saw(10), s.ImagePath);
                    return run.Failed("Load Order Archive was not on screen after scrolling. I saw: " + after.Saw(10), after);
                }
                s = after;
                modRow = FindTokensLeft(s, mod);
                ParseEnabledCount(s, out lastEnabled, out lastTotal);
                run.LogInput("Turn off " + mod + ": scroll list", after, "Move pointer to list and scroll wheel down 3 notches", modRow != null ? "OK. \"" + mod + "\" is now visible in the list line: \"" + modRow.LineText + "\"." : "Scrolled. \"" + mod + "\" is not visible yet.", s.ImagePath);
            }
            if (modRow == null)
            {
                run.LogCheck("Turn off " + mod + ": find in list", s, "FAILED: \"" + mod + "\" was not found after scrolling. I saw: " + s.Saw(12));
                return run.Failed("I scrolled the Load Order Archive list, but I could not read \"" + mod + "\". I saw: " + s.Saw(12), s);
            }
            run.LogCheck("Turn off " + mod + ": find in list", s, "OK. Found the row for \"" + mod + "\": \"" + modRow.LineText + "\".");

            // Step 5: point at the row with the game cursor, without clicking.
            // In Load Order Archive a click on a row toggles it immediately, so the safe
            // way to turn a mod off is: hover until the right panel shows it and the
            // bottom bar shows DISABLE, check that screen, then press Enter once.
            if (!run.Announce("turn off 5", "Step 5 of 8: I found \"" + mod + "\". I will move the pointer to its row without clicking, and check that the right panel shows it and DISABLE is shown. I will not turn it off yet.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-5-before-hover", out err);
            if (s == null || !s.Ok) { return run.Failed("I could not take a screenshot before pointing at \"" + mod + "\". " + (s != null ? s.Error : err), s); }
            modRow = FindTokensLeft(s, mod);
            if (!IsLoadOrderArchive(s) || modRow == null)
            {
                run.LogCheck("Turn off " + mod + ": point at row", s, "FAILED: \"" + mod + "\" was not visible before pointing at it. I saw: " + s.Saw(12));
                return run.Failed("\"" + mod + "\" was not visible before pointing at it, so I did not move the mouse. I saw: " + s.Saw(12), s);
            }
            run.LogCheck("Turn off " + mod + ": point at row", s, "OK. Row \"" + modRow.LineText + "\" confirmed before pointing at it.");
            beforePath = s.ImagePath;
            Point rowPoint = new Point(win.Bounds.Left + modRow.Box.X + modRow.Box.Width / 2, win.Bounds.Top + modRow.Box.Y + modRow.Box.Height / 2);
            if (!run.Pause(300)) return run.Stopped();
            string hoverError;
            if (!MoveGameCursor(win, rowPoint, out hoverError))
            {
                run.LogInput("Turn off " + mod + ": point at row", s, "Move game cursor over row \"" + mod + "\" at (" + rowPoint.X + "," + rowPoint.Y + ") (no click)", "FAILED: " + hoverError, beforePath);
                return run.Failed("I did not move the pointer over the row for \"" + mod + "\". " + hoverError, s);
            }
            string hoverAction = "Move game cursor over row \"" + mod + "\" at (" + rowPoint.X + "," + rowPoint.Y + ") (no click) with SendInput";
            s = WaitForScreen(run, "turnoff-5-after-hover", 3500, delegate(OcrScreen x) { return IsLoadOrderArchive(x) && FindTokensLeft(x, mod) != null && FindTokensRight(x, mod) != null && FindTokens(x, "DISABLE") != null; });
            if (s == null || !s.Ok)
            {
                run.LogInput("Turn off " + mod + ": point at row", s, hoverAction, "FAILED: Could not read the screen after moving the pointer to the row.", beforePath);
                return run.Failed("I moved the pointer to the row for \"" + mod + "\", but I could not read the screen afterwards. I did not click or press Enter.", s);
            }
            if (!IsLoadOrderArchive(s) || FindTokensLeft(s, mod) == null || FindTokensRight(s, mod) == null || FindTokens(s, "DISABLE") == null)
            {
                string why = FindTokensRight(s, mod) == null ? "The right panel did not show \"" + mod + "\". " : "";
                if (FindTokens(s, "DISABLE") == null) why += "The bottom bar did not show DISABLE (it may show ENABLE if the mod is already off). ";
                run.LogInput("Turn off " + mod + ": point at row", s, hoverAction, "FAILED: " + why + "I did not click or press Enter. I saw: " + s.Saw(12), beforePath);
                return run.Failed("I moved the pointer to the row for \"" + mod + "\" without clicking, but I could not confirm it is selected. " + why + "I did not click or press Enter. I saw: " + s.Saw(12), s);
            }
            modRow = FindTokensLeft(s, mod);
            run.LogInput("Turn off " + mod + ": point at row", s, hoverAction, "OK. The right panel shows \"" + mod + "\" and the bottom bar shows DISABLE. Nothing was changed yet.", beforePath);

            // Step 6: press Enter to disable
            if (!run.Announce("turn off 6", "Step 6 of 8: I will press Enter to turn off \"" + mod + "\", then check the screen. I will not press T or Delete.", 900)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-6-before-disable", out err);
            if (s == null || !s.Ok) { return run.Failed("I could not take a screenshot before pressing Enter. " + (s != null ? s.Error : err), s); }
            modRow = FindTokensLeft(s, mod);
            if (!IsLoadOrderArchive(s) || modRow == null || FindTokens(s, "DISABLE") == null || FindTokensRight(s, mod) == null)
            {
                run.LogCheck("Turn off " + mod + ": disable", s, "FAILED: The right panel for \"" + mod + "\" and DISABLE were not confirmed before Enter. I saw: " + s.Saw(12));
                return run.Failed("I could not confirm the selected row for \"" + mod + "\" before pressing Enter, so I did not press it. I saw: " + s.Saw(12), s);
            }
            int beforeCount, beforeTotal;
            bool hadCount = ParseEnabledCount(s, out beforeCount, out beforeTotal);
            if (!hadCount)
            {
                run.LogCheck("Turn off " + mod + ": disable", s, "FAILED: I could not read the Creations enabled count before pressing Enter, so I did not press it. I saw: " + s.Saw(12));
                return run.Failed("I could not read the Creations enabled count before pressing Enter, so I did not press it. I saw: " + s.Saw(12), s);
            }
            run.LogCheck("Turn off " + mod + ": disable", s, "OK. Hovered row \"" + mod + "\", right panel confirmed it, DISABLE was shown, and Creations enabled was " + beforeCount + " of " + beforeTotal + " before pressing Enter.");
            beforePath = s.ImagePath;
            if (!run.Pause(350)) return run.Stopped();
            if (!SendKey(win, VkReturn, out err))
            {
                run.LogInput("Turn off " + mod + ": disable", s, "Press Enter (Disable)", "FAILED: " + err, beforePath);
                return run.Failed("I did not press Enter. " + err, s);
            }
            s = WaitForScreen(run, "turnoff-6-after-disable", 5000, delegate(OcrScreen x)
            {
                if (LooksLikeDisableDialog(x)) return true;
                int c, t;
                return IsLoadOrderArchive(x) && ParseEnabledCount(x, out c, out t) && c < beforeCount && FindTokensLeft(x, mod) != null;
            });
            if (s == null || !s.Ok)
            {
                run.LogInput("Turn off " + mod + ": disable", s, "Press Enter with SendInput", "FAILED: Could not read the screen after Enter.", beforePath);
                UiResult ur = run.Failed("I pressed Enter, but I could not read the screen afterwards. I did not click anything else. Check the Load Order Archive.", s);
                ur.Uncertain = true;
                return ur;
            }
            if (LooksLikeDisableDialog(s))
            {
                // A confirmation screen opened. Only click YES if its words clearly match a disable prompt.
                run.LogInput("Turn off " + mod + ": disable", s, "Press Enter with SendInput", "A confirmation screen appeared. I will check for YES and DISABLE before clicking.", beforePath);
                if (!run.Announce("turn off 6b", "Skyrim is asking me to confirm. I will check the prompt and click YES.", 800)) return run.Stopped();
                s = CaptureAttempt(run, "turnoff-6b-confirm", out err);
                if (s == null || !s.Ok || !LooksLikeDisableDialog(s))
                {
                    run.LogCheck("Turn off " + mod + ": confirm", s, "FAILED: The confirmation screen did not match the expected words. I did not click. I saw: " + (s != null ? s.Saw(12) : "(no screen)"));
                    UiResult ur = run.Failed("Skyrim showed a confirmation screen that did not match what I expected. I did not click anything else. I saw: " + (s != null ? s.Saw(12) : "(no screen)"), s);
                    ur.Uncertain = true;
                    return ur;
                }
                OcrMatch yes = FindExactLine(s, "YES");
                if (yes == null) yes = FindTokens(s, "CONFIRM");
                if (yes == null)
                {
                    run.LogCheck("Turn off " + mod + ": confirm", s, "FAILED: I could not find a YES or CONFIRM button. I did not click. I saw: " + s.Saw(12));
                    UiResult ur = run.Failed("Skyrim is asking to confirm, but I could not find a YES button, so I did not click. I saw: " + s.Saw(12), s);
                    ur.Uncertain = true;
                    return ur;
                }
                run.LogCheck("Turn off " + mod + ": confirm", s, "OK. Disable confirmation screen and YES button confirmed before clicking.");
                beforePath = s.ImagePath;
                Point yesPoint = new Point(win.Bounds.Left + yes.Box.X + yes.Box.Width / 2, win.Bounds.Top + yes.Box.Y + yes.Box.Height / 2);
                if (!run.Pause(300)) return run.Stopped();
                if (!SendClick(win, yesPoint, out err))
                {
                    run.LogInput("Turn off " + mod + ": confirm", s, "Click " + yes.Expected + " at (" + yesPoint.X + "," + yesPoint.Y + ")", "FAILED: " + err, beforePath);
                    UiResult ur = run.Failed("I did not click the confirmation button. " + err, s);
                    ur.Uncertain = true;
                    return ur;
                }
                s = WaitForScreen(run, "turnoff-6b-after-confirm", 5000, new Func<OcrScreen, bool>(IsLoadOrderArchive));
                if (s == null || !s.Ok || !IsLoadOrderArchive(s))
                {
                    run.LogInput("Turn off " + mod + ": confirm", s, "Click YES with SendInput", "FAILED: Load Order Archive did not come back after confirming. I saw: " + (s != null ? s.Saw(12) : "(no screen)"), beforePath);
                    UiResult ur = run.Failed("I clicked YES, but Load Order Archive did not come back. I did not click anything else. I saw: " + (s != null ? s.Saw(12) : "(no screen)"), s);
                    ur.Uncertain = true;
                    return ur;
                }
                run.LogInput("Turn off " + mod + ": confirm", s, "Click YES with SendInput", "OK. Confirmation accepted; Load Order Archive is back.", beforePath);
            }
            else if (!IsLoadOrderArchive(s))
            {
                run.LogInput("Turn off " + mod + ": disable", s, "Press Enter with SendInput", "FAILED: Skyrim showed an unexpected screen after Enter. I did not click anything else. I saw: " + s.Saw(12), beforePath);
                UiResult ur = run.Failed("After I pressed Enter, Skyrim showed a screen I did not expect. I did not click anything else. I saw: " + s.Saw(12), s);
                ur.Uncertain = true;
                return ur;
            }
            else
            {
                run.LogInput("Turn off " + mod + ": disable", s, "Press Enter with SendInput", "Enter sent. Checking the enabled count and the mod row.", beforePath);
            }

            // Confirm the mod is off by checking the enabled count decreased and the row is still listed.
            int afterCount, afterTotal;
            bool hasAfterCount = ParseEnabledCount(s, out afterCount, out afterTotal);
            bool rowStillThere = FindTokensLeft(s, mod) != null;
            if (!hadCount || !hasAfterCount || !rowStillThere || afterCount >= beforeCount)
            {
                string reason = "I could not confirm that \"" + mod + "\" is turned off. " +
                    (hadCount && hasAfterCount ? "The enabled count was " + beforeCount + " of " + beforeTotal + " and is now " + afterCount + " of " + afterTotal + ". " : "I could not read the enabled count. ") +
                    (rowStillThere ? "" : "The row for \"" + mod + "\" is no longer visible. ") +
                    "I did not click anything else. I saw: " + s.Saw(12);
                run.LogInput("Turn off " + mod + ": verify disabled", s, "None (check after Enter)", "FAILED: " + reason, "");
                UiResult ur = run.Failed(reason, s);
                ur.Uncertain = true;
                return ur;
            }
            run.LogInput("Turn off " + mod + ": verify disabled", s, "None (check after Enter)", "OK. Creations enabled changed from " + beforeCount + " of " + beforeTotal + " to " + afterCount + " of " + afterTotal + ", and the row for \"" + mod + "\" is still listed.", "");

            // Step 7: close Load Order Archive
            bool closeWarning = false;
            string closeWarningText = "";
            if (!run.Announce("turn off 7", "Step 7 of 8: I will press Escape to close Load Order Archive, then check the Creations screen.", 800)) return run.Stopped();
            s = CaptureAttempt(run, "turnoff-7-before-escape", out err);
            if (s == null || !s.Ok || !IsLoadOrderArchive(s))
            {
                run.LogCheck("Turn off " + mod + ": close Load Order Archive", s, "Could not confirm Load Order Archive before Escape. I saw: " + (s != null ? s.Saw(10) : "(no screen)"));
                closeWarning = true;
                closeWarningText = "I could not confirm the menu before pressing Escape, so I left it open. Press Esc to return to the main menu.";
            }
            else
            {
                run.LogCheck("Turn off " + mod + ": close Load Order Archive", s, "OK. Load Order Archive confirmed before Escape.");
                beforePath = s.ImagePath;
                if (!run.Pause(300)) return run.Stopped();
                if (!SendKey(win, VkEscape, out err))
                {
                    closeWarning = true;
                    closeWarningText = "I could not press Escape to close Load Order Archive. Press Esc to return to the main menu.";
                }
                else
                {
                    s = WaitForScreen(run, "turnoff-7-after-escape", 4500, new Func<OcrScreen, bool>(IsCreationsStore));
                    if (s == null || !s.Ok || !IsCreationsStore(s))
                    {
                        run.LogInput("Turn off " + mod + ": close Load Order Archive", s, "Press Escape with SendInput", "FAILED: The Creations screen did not come back. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), beforePath);
                        closeWarning = true;
                        closeWarningText = "The mod is off, but I could not confirm the Creations screen came back. Press Esc to return to the main menu.";
                    }
                    else
                    {
                        run.LogInput("Turn off " + mod + ": close Load Order Archive", s, "Press Escape with SendInput", "OK. Creations screen is back.", beforePath);
                    }
                }
            }

            // Step 8: close Creations to main menu
            if (!closeWarning)
            {
                if (!run.Announce("turn off 8", "Step 8 of 8: I will press Escape to close Creations and check that the main menu is back.", 800)) return run.Stopped();
                s = CaptureAttempt(run, "turnoff-8-before-escape", out err);
                if (s == null || !s.Ok || !IsCreationsStore(s))
                {
                    run.LogCheck("Turn off " + mod + ": close Creations", s, "Could not confirm the Creations screen before Escape. I saw: " + (s != null ? s.Saw(10) : "(no screen)"));
                    closeWarning = true;
                    closeWarningText = "The mod is off, but I could not confirm the Creations screen. Press Esc to return to the main menu.";
                }
                else
                {
                    run.LogCheck("Turn off " + mod + ": close Creations", s, "OK. Creations screen confirmed before Escape.");
                    beforePath = s.ImagePath;
                    if (!run.Pause(300)) return run.Stopped();
                    if (!SendKey(win, VkEscape, out err))
                    {
                        closeWarning = true;
                        closeWarningText = "The mod is off, but I could not press Escape. Press Esc to return to the main menu.";
                    }
                    else
                    {
                        string parkErr;
                        if (!ParkCursor(win, out parkErr)) { closeWarning = true; closeWarningText = "The mod is off, but I could not move the cursor away to check the main menu. Press Esc to return to the main menu."; }
                        else s = WaitForScreen(run, "turnoff-8-after-escape", 5000, new Func<OcrScreen, bool>(IsMainMenu));
                        if (closeWarning) { }
                        else if (s == null || !s.Ok || !IsMainMenu(s))
                        {
                            run.LogInput("Turn off " + mod + ": close Creations", s, "Press Escape, then move game cursor to top-left corner with SendInput (no click)", "FAILED: The main menu did not come back. I saw: " + (s != null ? s.Saw(10) : "(no screen)"), beforePath);
                            closeWarning = true;
                            closeWarningText = "The mod is off, but I could not confirm the main menu came back. Press Esc to return to the main menu.";
                        }
                        else
                        {
                            run.LogInput("Turn off " + mod + ": close Creations", s, "Press Escape, then move game cursor to top-left corner with SendInput (no click)", "OK. Main menu is back.", beforePath);
                        }
                    }
                }
            }

            res = new UiResult();
            res.Success = true;
            res.DisabledConfirmed = true;
            res.Summary = "I turned off \"" + mod + "\" in Skyrim's Creations Load Order Archive and confirmed it: Creations enabled changed from " + beforeCount + " of " + beforeTotal + " to " + afterCount + " of " + afterTotal + ".";
            if (closeWarning) res.Reason = closeWarningText;
            else res.Summary += " I closed the menus and returned to the main menu.";
            res.LastScreen = s != null ? s.ImagePath : "";
            FixEngine.LogUiEntry("Turn off " + mod + ": finished", run.WindowText(), res.LastScreen, s != null ? s.SawAll() : "(no screen)", "None (final check)",
                "PASS. \"" + mod + "\" is off in the game UI. Enabled count: " + afterCount + " of " + afterTotal + "." + (closeWarning ? " " + closeWarningText : " Main menu restored. No save file was touched."));
            return res;
        }

        private static string RowSignature(OcrScreen s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder();
            int used = 0;
            foreach (OcrLine line in s.Lines)
            {
                if (line.Box.X > (int)(s.Width * 0.50)) continue;
                if (line.Box.Y < (int)(s.Height * 0.12) || line.Box.Y > (int)(s.Height * 0.84)) continue;
                sb.Append(line.Text).Append("|");
                used++;
                if (used >= 10) break;
            }
            return sb.ToString();
        }

        private static bool LooksLikeDisableDialog(OcrScreen s)
        {
            if (s == null) return false;
            bool disable = FindTokens(s, "DISABLE") != null || FindTokens(s, "DISABLING") != null;
            bool yes = FindExactLine(s, "YES") != null || FindTokens(s, "ARE YOU SURE") != null;
            bool no = FindExactLine(s, "NO") != null || FindTokens(s, "CANCEL") != null;
            bool question = FindTokens(s, "ARE YOU SURE") != null || FindTokens(s, "CONFIRM") != null || FindTokens(s, "WARNING") != null;
            return disable && yes && no && question;
        }
    }
}
