using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SkyrimModCheck
{
    /// <summary>
    /// Exact, numbered manual steps for every problem. Buffy always offers these steps,
    /// and shows them automatically after a failed game-UI attempt.
    /// </summary>
    public static class ManualGuide
    {
        public static string ForProblem(CheckResult r, Problem p)
        {
            List<string> steps = Build(r, p);
            return Format(steps);
        }

        public static string ForTurnOff(string modName, string saveName, string altSaveName)
        {
            string mod = string.IsNullOrEmpty(modName) ? "the Creation" : modName;
            string save = string.IsNullOrEmpty(saveName) ? "the bad save" : saveName;
            string alt = string.IsNullOrEmpty(altSaveName) ? "your newest good save" : altSaveName;
            List<string> steps = new List<string>();
            steps.Add("Start Skyrim Special Edition and wait for the main menu.");
            steps.Add("At the main menu, click Creations.");
            steps.Add("Press T to open Load Order Archive. The bottom bar says LOAD ORDER ARCHIVE.");
            steps.Add("Scroll the list and find \"" + mod + "\".");
            steps.Add("Move the mouse pointer over \"" + mod + "\" and wait until the right panel shows its name. Do not click the row.");
            steps.Add("Check that the bottom bar shows DISABLE, then press Enter once to turn it off. If Skyrim asks you to confirm, choose Yes.");
            steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete. Never delete or overwrite a save file.");
            steps.Add("Press Esc twice to go back to the main menu. Do not choose Load, Save, or Delete.");
            steps.Add("In Buffy chat, mark " + save + " as skipped, then load " + alt + " to play.");
            return Format(steps);
        }

        public static string ForCreationsTest()
        {
            List<string> steps = new List<string>();
            steps.Add("Start Skyrim Special Edition and wait for the main menu.");
            steps.Add("At the main menu, click Creations.");
            steps.Add("Check that the Creations screen opens and LOAD ORDER is shown at the bottom.");
            steps.Add("Press Escape to close Creations and return to the main menu. Nothing is changed.");
            return Format(steps);
        }

        public static string ForTurnOn(string modName, string pluginName, string nextStep)
        {
            string mod = string.IsNullOrEmpty(modName) ? "the mod" : modName;
            List<string> steps = new List<string>();
            steps.Add("Start Skyrim Special Edition and wait for the main menu.");
            steps.Add("At the main menu, click Creations.");
            steps.Add("Press T to open Load Order Archive.");
            steps.Add("Scroll the list and find \"" + mod + "\" (" + pluginName + ").");
            steps.Add("Move the mouse pointer over it and wait until the right panel shows its name. Do not click the row.");
            steps.Add("If the bottom bar shows ENABLE, press Enter once to turn it on. If Skyrim asks you to confirm, choose Yes.");
            steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete.");
            steps.Add("Press Esc twice to go back to the main menu.");
            steps.Add(string.IsNullOrEmpty(nextStep) ? "Click Check my mods in Skyrim Mod Check, then start Skyrim and load your save." : nextStep);
            return Format(steps);
        }

        private static List<string> Build(CheckResult r, Problem p)
        {
            BuffyTask t = p != null && p.Task != null ? p.Task : new BuffyTask();
            string mod = string.IsNullOrEmpty(t.ModName) ? "the mod" : t.ModName;
            string save = string.IsNullOrEmpty(t.SaveName) ? "the bad save" : t.SaveName;
            string alt = string.IsNullOrEmpty(t.AltSaveName) ? "your newest good save" : t.AltSaveName;
            List<string> steps = new List<string>();

            if (t.Kind == "disable_and_skip" || t.Kind == "skip_saves_alt_disable")
            {
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("At the main menu, click Creations.");
                steps.Add("Press T to open Load Order Archive. The bottom bar says LOAD ORDER ARCHIVE.");
                steps.Add("Scroll the list and find \"" + mod + "\".");
                steps.Add("Move the mouse pointer over \"" + mod + "\" and wait until the right panel shows its name. Do not click the row.");
                steps.Add("Check that the bottom bar shows DISABLE, then press Enter once to turn it off. If Skyrim asks you to confirm, choose Yes.");
                steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete. The " + mod + " house and stored items will be lost from your game.");
                steps.Add("Press Esc twice to go back to the main menu. Do not choose Load, Save, or Delete.");
                steps.Add("In Buffy chat, mark " + save + " as skipped. Then start Skyrim, choose Load, click " + alt + " (do not click " + (string.IsNullOrEmpty(t.SaveName) ? save : t.SaveLabelForSteps()) + "), and choose Play.");
                return steps;
            }
            if (t.Kind == "skip_saves")
            {
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("At the main menu, click Load.");
                if (!string.IsNullOrEmpty(t.ModName) && t.ModName != "removed plugins")
                {
                    steps.Add("Do not click " + save + ". Install \"" + mod + "\" in Creations if you want that save later: choose Creations, find \"" + mod + "\", choose Download, then press Esc.");
                }
                steps.Add("Click " + alt + " in the Load list, then choose Play.");
                steps.Add("In Buffy chat, click Yes, skip " + t.SaveLabelForSteps() + " so Skyrim Mod Check stops warning about it. The bad save file stays on disk.");
                steps.Add("Never delete a save file. Old saves stay in the Saves folder.");
                return steps;
            }
            if (t.Kind == "enable_plugin")
            {
                string plugin = t.Plugins != null && t.Plugins.Count > 0 ? string.Join(", ", t.Plugins.ToArray()) : "the plugin";
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("At the main menu, click Creations.");
                steps.Add("Press T to open Load Order Archive.");
                steps.Add("Scroll the list and find \"" + mod + "\" (" + plugin + ").");
                steps.Add("Move the mouse pointer over it and wait until the right panel shows its name. Do not click the row.");
                steps.Add("If the bottom bar shows ENABLE, press Enter once to turn it back on. If Skyrim asks you to confirm, choose Yes.");
                steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete.");
                steps.Add("Press Esc twice to go back to the main menu.");
                steps.Add("Click Check my mods in Skyrim Mod Check. If a load-order warning shows, click Fix with Buffy on it. Then start Skyrim and load " + save + ".");
                return steps;
            }
            if (t.Kind == "order")
            {
                string anchor = string.IsNullOrEmpty(t.AnchorSaveName) ? "your newest good save" : t.AnchorSaveName;
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("At the main menu, click Creations.");
                steps.Add("Press T to open Load Order Archive.");
                steps.Add("Use X REORDER and the arrow keys to put your plugins in the same order as " + anchor + ". Keep all the same mods turned on.");
                steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete.");
                steps.Add("Press Esc twice to go back to the main menu.");
                steps.Add("Click Check my mods in Skyrim Mod Check, then load " + anchor + ".");
                return steps;
            }
            if (t.Kind == "master_order" || t.Kind == "master_off")
            {
                string master = string.IsNullOrEmpty(t.PluginName) ? "the master" : t.PluginName;
                string dependent = string.IsNullOrEmpty(t.DependentPlugin) ? "the plugin that needs it" : t.DependentPlugin;
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("At the main menu, click Creations.");
                steps.Add("Press T to open Load Order Archive.");
                steps.Add("Scroll the list and find \"" + master + "\".");
                steps.Add("Move the mouse pointer over it and wait until the right panel shows its name. Do not click the row.");
                steps.Add("If the bottom bar shows ENABLE, press Enter once to turn it on.");
                steps.Add("Use X REORDER and the arrow keys to move " + master + " above " + dependent + ".");
                steps.Add("Do not press T in Load Order Archive: T is DELETE. Do not choose Delete.");
                steps.Add("Press Esc twice to go back to the main menu. Click Check my mods in Skyrim Mod Check.");
                return steps;
            }
            if (t.Kind == "cleanup_files")
            {
                steps.Add("Close Skyrim Special Edition.");
                steps.Add("Open File Explorer and go to: " + (r != null && r.Paths != null ? r.Paths.DataFolder : "the Data folder"));
                steps.Add("Select only these leftover files: " + FileNames(t.Files));
                steps.Add("Delete only those files. Do not delete any .ess save file or any plugin you still use.");
                steps.Add("Open the Recycle Bin and empty it if you do not want the files back.");
                steps.Add("Click Check my mods in Skyrim Mod Check again.");
                return steps;
            }
            if (t.Kind == "cleanup_tmp")
            {
                steps.Add("Close Skyrim Special Edition.");
                steps.Add("Open File Explorer and go to: " + (r != null && r.Paths != null ? r.Paths.SavesFolder : "the Saves folder"));
                steps.Add("Find only these zero-byte .tmp files: " + FileNames(t.Files));
                steps.Add("Delete only the .tmp file or files. Do not delete, open, or move any .ess save file.");
                steps.Add("Click Check my mods in Skyrim Mod Check again.");
                return steps;
            }

            // Manual-only problems. Use the tag for exact menu and button names where possible.
            string tag = p != null && p.Tag != null ? p.Tag : "";
            string fix = p != null && p.Fix != null ? p.Fix.Trim() : "";
            string detail = p != null && p.Detail != null ? p.Detail.Trim() : "";
            if (tag == "FOLDER")
            {
                steps.Add("In Skyrim Mod Check, click Folders...");
                steps.Add("Pick the correct Game folder, Plugins.txt, and Saves folder for Skyrim Special Edition, then click Save.");
                steps.Add("Click Check my mods again.");
                return steps;
            }
            if (tag == "PLUGINS.TXT")
            {
                steps.Add("Close Skyrim Special Edition.");
                steps.Add("Open File Explorer and go to: " + (r != null && r.Paths != null ? r.Paths.PluginsTxt : "Plugins.txt"));
                steps.Add("Check that the file is not open in another program.");
                steps.Add("Start Skyrim Special Edition once, wait for the main menu, then close Skyrim normally so it can rewrite Plugins.txt.");
                steps.Add("Click Check my mods in Skyrim Mod Check again.");
                return steps;
            }
            if (tag == "BASE MISSING")
            {
                steps.Add("Open Steam and open Library.");
                steps.Add("Right-click The Elder Scrolls V: Skyrim Special Edition, choose Properties, then Installed Files.");
                steps.Add("Click Verify integrity of game files and wait for Steam to finish.");
                steps.Add("Start Skyrim Special Edition once, then close it.");
                steps.Add("Click Check my mods in Skyrim Mod Check again. " + fix);
                return steps;
            }
            if (tag == "CREATION MISSING")
            {
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("Click Creations.");
                steps.Add("Find the missing Creation named in the problem above. Click it and choose Download.");
                steps.Add("If it is already installed, press T to open Load Order Archive and find it. Move the mouse pointer over it until the right panel shows its name, then press Enter once if the bottom bar shows ENABLE. Do not click the row. Do not press T in Load Order Archive.");
                steps.Add("Press Esc to go back, then click Check my mods in Skyrim Mod Check again.");
                return steps;
            }
            if (tag == "PLUGIN MISSING" || tag == "CREATION MISSING" || tag == "PLUGIN BROKEN")
            {
                if (detail.IndexOf("Silverlock", StringComparison.OrdinalIgnoreCase) >= 0 || detail.IndexOf("Creations", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                    steps.Add("Click Creations and find the mod named in the problem above.");
                    steps.Add("Click it and choose Download. Wait until the download finishes.");
                }
                else
                {
                    steps.Add("Close Skyrim Special Edition.");
                    steps.Add("Open Steam, open Library, right-click The Elder Scrolls V: Skyrim Special Edition, choose Properties, then Installed Files.");
                    steps.Add("Click Verify integrity of game files and wait for Steam to finish.");
                    steps.Add("Download or reinstall the mod named in the problem above, then replace the broken file in the Data folder.");
                }
                steps.Add("Click Check my mods in Skyrim Mod Check again. Do not delete any save file.");
                return steps;
            }
            if (tag == "MASTER MISSING")
            {
                steps.Add("Start Skyrim Special Edition and wait for the main menu.");
                steps.Add("Click Creations. Find and download the missing master named in the problem above, or the mod that supplies it.");
                steps.Add("Press T to open Load Order Archive. Find the missing master and move the mouse pointer over it until the right panel shows its name. If the bottom bar shows ENABLE, press Enter once to turn it on. Do not click the row.");
                steps.Add("Do not press T in Load Order Archive: T is DELETE.");
                steps.Add("Press Esc twice to go back to the main menu. Click Check my mods in Skyrim Mod Check again.");
                return steps;
            }
            if (tag == "CATALOGUE")
            {
                steps.Add("Close Skyrim Special Edition.");
                steps.Add("Open File Explorer and go to: " + (r != null && r.Paths != null ? r.Paths.ContentCatalog : "ContentCatalog.txt"));
                steps.Add("Do not edit ContentCatalog.txt by hand. Check that the file is readable and not locked by another program.");
                steps.Add("Start Skyrim Special Edition once so it can update the file, then close it.");
                steps.Add("Click Check my mods in Skyrim Mod Check again.");
                return steps;
            }

            // General manual safety net. Every problem always gets numbered steps.
            if (detail.Length > 0) steps.Add("Read the problem above: " + detail);
            if (fix.Length > 0)
            {
                string[] parts = fix.Replace("\r\n", "\n").Split(new char[] { '.', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string s = part.Trim();
                    if (s.Length > 0) steps.Add(s + ".");
                }
            }
            if (steps.Count == 0) steps.Add("Follow the safe fix shown for this problem in Skyrim Mod Check.");
            steps.Add("Use the menu or button names shown in the steps above. Do not click Delete, and never delete or overwrite a save file.");
            steps.Add("Click Check my mods in Skyrim Mod Check again when you are done.");
            return steps;
        }

        private static string FileNames(List<string> files)
        {
            if (files == null || files.Count == 0) return "(none listed)";
            List<string> names = new List<string>();
            for (int i = 0; i < files.Count; i++)
            {
                if (i >= 10)
                {
                    names.Add("+" + (files.Count - i).ToString() + " more");
                    break;
                }
                names.Add(Path.GetFileName(files[i]));
            }
            return string.Join(", ", names.ToArray());
        }

        private static string SaveLabelForSteps(this BuffyTask t)
        {
            if (!string.IsNullOrEmpty(t.SaveName)) return t.SaveName;
            return "this save";
        }

        private static string Format(List<string> steps)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Steps to do it by hand:");
            for (int i = 0; i < steps.Count; i++)
            {
                sb.Append((i + 1).ToString()).Append(". ").AppendLine(steps[i]);
            }
            sb.Append("Do not delete a save file. Do not choose Delete in Creations.");
            return sb.ToString();
        }
    }
}
