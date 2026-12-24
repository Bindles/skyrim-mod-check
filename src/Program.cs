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
            string renderFoldersPath = null;
            string scrollTo = null;
            string gameOverride = null;
            string pluginsOverride = null;
            string savesOverride = null;
            bool ignoreSettings = false;
            bool showAllSaves = false;
            bool isolate = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--report" && i + 1 < args.Length) { reportPath = args[++i]; }
                else if (a == "--render" && i + 1 < args.Length) { renderPath = args[++i]; }
                else if (a == "--render-folders" && i + 1 < args.Length) { renderFoldersPath = args[++i]; }
                else if (a == "--scroll-to" && i + 1 < args.Length) { scrollTo = args[++i]; }
                else if (a == "--game" && i + 1 < args.Length) { gameOverride = args[++i]; }
                else if (a == "--plugins-txt" && i + 1 < args.Length) { pluginsOverride = args[++i]; }
                else if (a == "--saves" && i + 1 < args.Length) { savesOverride = args[++i]; }
                else if (a == "--ignore-settings") { ignoreSettings = true; }
                else if (a == "--show-all-saves") { showAllSaves = true; }
                else if (a == "--isolate") { isolate = true; }
            }

            AppPaths paths = PathFinder.Load(!ignoreSettings);
            if (!string.IsNullOrEmpty(gameOverride)) paths.GameFolder = PathFinder.NormalizeGameFolder(gameOverride);
            if (!string.IsNullOrEmpty(pluginsOverride)) paths.PluginsTxt = pluginsOverride;
            if (!string.IsNullOrEmpty(savesOverride)) paths.SavesFolder = savesOverride;

            // Read-only command line report path. No window is created.
            if (reportPath != null)
            {
                CheckResult result = Checker.Run(paths);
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

            // Off-screen render mode for documentation screenshots.
            if (renderPath != null)
            {
                try
                {
                    using (MainForm form = new MainForm(paths, true))
                    {
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new Point(-3200, -3200);
                        form.Show();
                        form.RunCheckSyncForRender();
                        if (showAllSaves) form.ToggleAllSavesForRender();
                        if (isolate) form.IsolateSectionForRender(scrollTo);
                        if (!string.IsNullOrEmpty(scrollTo)) form.ScrollToSection(scrollTo);
                        Application.DoEvents();
                        using (Bitmap bmp = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                        {
                            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                            bmp.Save(renderPath, ImageFormat.Png);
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
