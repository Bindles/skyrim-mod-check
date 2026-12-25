using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string reportPath = null;
            string renderPath = null;
            string renderChatPath = null;
            string renderLogPath = null;
            string renderFoldersPath = null;
            string scrollTo = null;
            string gameOverride = null;
            string pluginsOverride = null;
            string savesOverride = null;
            string backupDir = null;
            string logFile = null;
            string skippedFile = null;
            string actionsDir = null;
            string uiScreensDir = null;
            string chatAnswer = null;
            string chatActions = null;
            string chatType = null;
            int problemNumber = 0;
            bool openBuffy = false;
            bool ignoreSettings = false;
            bool showAllSaves = false;
            bool isolate = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--report" && i + 1 < args.Length) { reportPath = args[++i]; }
                else if (a == "--render" && i + 1 < args.Length) { renderPath = args[++i]; }
                else if (a == "--render-chat" && i + 1 < args.Length) { renderChatPath = args[++i]; }
                else if (a == "--render-log" && i + 1 < args.Length) { renderLogPath = args[++i]; }
                else if (a == "--render-folders" && i + 1 < args.Length) { renderFoldersPath = args[++i]; }
                else if (a == "--scroll-to" && i + 1 < args.Length) { scrollTo = args[++i]; }
                else if (a == "--game" && i + 1 < args.Length) { gameOverride = args[++i]; }
                else if (a == "--plugins-txt" && i + 1 < args.Length) { pluginsOverride = args[++i]; }
                else if (a == "--saves" && i + 1 < args.Length) { savesOverride = args[++i]; }
                else if (a == "--backup-dir" && i + 1 < args.Length) { backupDir = args[++i]; }
                else if (a == "--log-file" && i + 1 < args.Length) { logFile = args[++i]; }
                else if (a == "--skipped-file" && i + 1 < args.Length) { skippedFile = args[++i]; }
                else if (a == "--actions-dir" && i + 1 < args.Length) { actionsDir = args[++i]; }
                else if (a == "--ui-screens-dir" && i + 1 < args.Length) { uiScreensDir = args[++i]; }
                else if (a == "--problem" && i + 1 < args.Length) { int.TryParse(args[++i], out problemNumber); }
                else if (a == "--chat-answer" && i + 1 < args.Length) { chatAnswer = args[++i]; }
                else if (a == "--chat-actions" && i + 1 < args.Length) { chatActions = args[++i]; }
                else if (a == "--chat-type" && i + 1 < args.Length) { chatType = args[++i]; }
                else if (a == "--buffy") { openBuffy = true; }
                else if (a == "--ignore-settings") { ignoreSettings = true; }
                else if (a == "--show-all-saves") { showAllSaves = true; }
                else if (a == "--isolate") { isolate = true; }
            }

            FixEngine.ConfigureOverrides(backupDir, logFile, skippedFile, actionsDir);
            if (!string.IsNullOrEmpty(uiScreensDir)) FixEngine.UiScreensDirOverride = Path.GetFullPath(uiScreensDir);

            AppPaths paths = PathFinder.Load(!ignoreSettings);
            if (!string.IsNullOrEmpty(gameOverride)) paths.GameFolder = PathFinder.NormalizeGameFolder(gameOverride);
            if (!string.IsNullOrEmpty(pluginsOverride)) paths.PluginsTxt = pluginsOverride;
            if (!string.IsNullOrEmpty(savesOverride)) paths.SavesFolder = savesOverride;

            // Read-only command line report path. No window is created.
            if (reportPath != null)
            {
                CheckResult result = Checker.Run(paths, FixEngine.LoadSkipped());
                string report = ReportBuilder.Build(result);
                try
                {
                    string dir = Path.GetDirectoryName(Path.GetFullPath(reportPath));
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(reportPath, report, new UTF8Encoding(true));
                }
                catch
                {
                    return 2;
                }
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Off-screen render of the Folders dialog for documentation.
            if (renderFoldersPath != null)
            {
                try
                {
                    using (FoldersForm f = new FoldersForm(paths, true))
                    {
                        f.StartPosition = FormStartPosition.Manual;
                        f.Location = new Point(-3200, -3200);
                        f.Show();
                        Application.DoEvents();
                        using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                        {
                            f.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                            bmp.Save(renderFoldersPath, ImageFormat.Png);
                        }
                        f.Close();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    try { Console.Error.WriteLine(ex.ToString()); } catch { }
                    return 4;
                }
            }

            // Off-screen render of Buffy's activity log.
            if (renderLogPath != null)
            {
                try
                {
                    using (LogForm f = new LogForm(FixEngine.LogPath, true))
                    {
                        f.StartPosition = FormStartPosition.Manual;
                        f.Location = new Point(-3200, -3200);
                        f.Show();
                        Application.DoEvents();
                        using (Bitmap bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height))
                        {
                            f.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                            bmp.Save(renderLogPath, ImageFormat.Png);
                        }
                        f.Close();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    try { Console.Error.WriteLine(ex.ToString()); } catch { }
                    return 6;
                }
            }

            // Off-screen render mode for documentation screenshots.
            if (renderPath != null || renderChatPath != null)
            {
                try
                {
                    using (MainForm form = new MainForm(paths, true))
                    {
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new Point(-3200, -3200);
                        form.Show();
                        form.RunCheckSyncForRender();
                        if (renderChatPath != null || openBuffy || problemNumber > 0 || !string.IsNullOrEmpty(chatAnswer) || !string.IsNullOrEmpty(chatActions) || !string.IsNullOrEmpty(chatType))
                        {
                            if (problemNumber > 0) form.OpenChatForRender(problemNumber);
                            else form.OpenBuffyForRender();
                            if (!string.IsNullOrEmpty(chatAnswer)) form.AnswerChatForRender(chatAnswer);
                            if (!string.IsNullOrEmpty(chatActions))
                            {
                                string[] acts = chatActions.Split(',');
                                foreach (string rawAct in acts)
                                {
                                    string act = rawAct.Trim();
                                    if (act.Length > 0) form.AnswerChatForRender(act);
                                }
                            }
                            if (!string.IsNullOrEmpty(chatType)) form.TypeChatForRender(chatType);
                        }
                        if (showAllSaves) form.ToggleAllSavesForRender();
                        if (isolate) form.IsolateSectionForRender(scrollTo);
                        if (!string.IsNullOrEmpty(scrollTo)) form.ScrollToSection(scrollTo);
                        Application.DoEvents();
                        string outPath = renderChatPath != null ? renderChatPath : renderPath;
                        using (Bitmap bmp = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                        {
                            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                            bmp.Save(outPath, ImageFormat.Png);
                        }
                        form.Close();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    try { Console.Error.WriteLine(ex.ToString()); } catch { }
                    return 3;
                }
            }

            using (MainForm form = new MainForm(paths, false))
            {
                Application.Run(form);
            }
            return 0;
        }
    }
}
