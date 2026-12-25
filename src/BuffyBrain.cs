using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace SkyrimModCheck
{
    public class ChatOption
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public bool Primary { get; set; }
        public ChatOption() { Id = ""; Label = ""; }
    }

    public class ChatMessage
    {
        public string Role { get; set; }
        public string Text { get; set; }
        public DateTime Time { get; set; }
        public ChatMessage() { Role = "buffy"; Text = ""; Time = DateTime.Now; }
    }

    /// <summary>
    /// Buffy's chat logic: explains one problem, asks one clear question, and only changes files
    /// after the user clicks Yes or types yes.
    /// </summary>
    public class BuffyBrain
    {
        private readonly AppPaths _paths;
        private CheckResult _result;
        private Problem _problem;
        private BuffyTask _task;
        private string _state;
        private readonly List<ChatMessage> _messages;
        private List<ChatOption> _options;

        private string _backupReturnState;
        private List<ChatOption> _backupReturnOptions;
        private bool _uiActive;
        private bool _turnOffFromAlt;

        public event EventHandler ResultChanged;
        public event EventHandler Updated;

        public BuffyBrain(AppPaths paths, CheckResult result, Problem problem)
        {
            _paths = paths;
            _result = result;
            _problem = problem;
            _task = new BuffyTask();
            _state = "idle";
            _messages = new List<ChatMessage>();
            _options = new List<ChatOption>();
            _backupReturnState = "";
            _backupReturnOptions = new List<ChatOption>();
            if (problem != null) StartProblem(problem);
            else StartIdle();
        }

        public CheckResult Result { get { return _result; } }
        public List<ChatMessage> Messages { get { return _messages; } }
        public List<ChatOption> Options { get { return _options; } }
        public Problem Problem { get { return _problem; } }
        public BuffyTask Task { get { return _task; } }
        public string State { get { return _state; } }
        public bool UiActive { get { return _uiActive; } }

        public bool CanUndo
        {
            get { return FixEngine.PeekUndoable() != null; }
        }

        public bool ShowUndoShortcut
        {
            get
            {
                if (_uiActive) return false;
                if (_state != null && _state.StartsWith("await_")) return false;
                return CanUndo;
            }
        }

        private static ChatOption Opt(string id, string label, bool primary)
        {
            ChatOption o = new ChatOption();
            o.Id = id;
            o.Label = label;
            o.Primary = primary;
            return o;
        }

        private void SetOptions(params ChatOption[] options)
        {
            _options = new List<ChatOption>();
            if (options != null) _options.AddRange(options);
        }

        private void SetDoneOptions()
        {
            SetOptions(Opt("close", "Back to results", true));
        }

        private ChatOption FindOption(string id)
        {
            foreach (ChatOption o in _options)
            {
                if (o.Id == id) return o;
            }
            return null;
        }

        private void Add(string role, string text)
        {
            ChatMessage m = new ChatMessage();
            m.Role = role;
            m.Text = text ?? "";
            m.Time = DateTime.Now;
            _messages.Add(m);
        }

        private void RaiseUpdated()
        {
            EventHandler h = Updated;
            if (h != null) h(this, EventArgs.Empty);
        }

        private bool IsTurnOffTask()
        {
            BuffyTask t = _task;
            if (t == null) return false;
            if (t.Kind == "disable_and_skip") return true;
            return t.Kind == "skip_saves_alt_disable" && t.AltKind == "disable_and_skip";
        }

        private void AskOneYes(string question, string primaryLabel, bool hasAlt, string altLabel, string noLabel)
        {
            List<ChatOption> list = new List<ChatOption>();
            list.Add(Opt("primary", string.IsNullOrEmpty(primaryLabel) ? "Yes, do it" : primaryLabel, true));
            if (hasAlt && !string.IsNullOrEmpty(altLabel)) list.Add(Opt("alt", altLabel, false));
            list.Add(Opt("steps", "Show me the steps", false));
            list.Add(Opt("no", string.IsNullOrEmpty(noLabel) ? "No, not now" : noLabel, false));
            _options = list;
        }

        // ------------------------------------------------------------------
        // Opening screens
        // ------------------------------------------------------------------

        private void StartIdle()
        {
            _state = "idle";
            Add("buffy", "Hi, I'm Buffy. I help fix Skyrim mod problems for real, with your okay.");
            Add("buffy", "Click Fix with Buffy on a problem. I will explain the problem in plain words, ask you one clear yes, back up your files first, and then do the fix. Every problem also has exact steps you can follow by hand.");
            Add("buffy", "I can also use the Skyrim Creations menu with real mouse and keyboard input for one step, like turning a mod off when Plugins.txt is locked. I ask one clear yes first, say each step before I do it, and stop at once if the screen does not match. A Stop button and Ctrl+Alt+X stop me. I never touch a save or press Delete.");
            if (CanUndo) Add("buffy", "You can also undo your last fix. Click Undo last fix when you are ready.");
            SetOptions(Opt("test_ui", "Test Skyrim input", false), Opt("close", "Back to results", true));
        }

        private void StartProblem(Problem p)
        {
            _problem = p;
            _task = p.Task ?? new BuffyTask();
            BuffyTask t = _task;
            Add("buffy", "Hi, I'm Buffy. Here is the problem: " + p.Title + ". " + p.Detail);

            if (t.Kind == "disable_and_skip")
            {
                string alt = string.IsNullOrEmpty(t.AltSaveName) ? "your newest good save" : t.AltSaveName;
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I turn off " + t.ModName + " in Plugins.txt. I keep its files on disk.\n3. I mark " + t.SaveName + " as skipped. I never delete a save file.\n4. You load " + alt + " to keep playing.");
                Add("buffy", "The file fix is my first choice when Plugins.txt is not locked. If Skyrim has Plugins.txt locked, I can turn off " + t.ModName + " in the Skyrim Creations menu with real mouse and keyboard input, one step at a time. You can also click Show me the steps at any time.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to do this now?");
                AskOneYes("Do you want me to do this now?", t.PrimaryLabel, true, t.AltLabel, "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "order")
            {
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I reorder the plugins in Plugins.txt so they match " + t.AnchorSaveName + ".\n3. I do not turn any mod on or off. I do not change any save.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to fix the plugin order now?");
                AskOneYes("Do you want me to fix the plugin order now?", t.PrimaryLabel, false, "", "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "skip_saves_alt_disable")
            {
                string alt = string.IsNullOrEmpty(t.AltSaveName) ? "your newest good save" : t.AltSaveName;
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I mark " + t.SaveName + " as skipped. The save file stays on disk, and I never delete saves.\n3. I leave " + t.ModName + " turned on, so " + alt + " keeps working.\n4. You load " + alt + " to keep playing.");
                Add("buffy", "If you pick the extra option to also turn off " + t.ModName + ", I try Plugins.txt first. If Skyrim has Plugins.txt locked, I can use the Skyrim Creations menu with real mouse and keyboard input. You can also click Show me the steps at any time.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                if (!string.IsNullOrEmpty(t.AltRisk)) Add("danger", "Only if you pick the extra option: " + t.AltRisk);
                Add("buffy", "Do you want me to do this now?");
                AskOneYes("Do you want me to do this now?", t.PrimaryLabel, true, t.AltLabel, "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "skip_saves")
            {
                bool oldGroup = t.Saves.Count > 1;
                string alt = string.IsNullOrEmpty(t.AltSaveName) ? "your newest save marked OK" : t.AltSaveName;
                StringBuilder sb = new StringBuilder();
                sb.Append("My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I mark ").Append(t.SaveName).Append(" as skipped in my list. The save file stays on disk, and I never delete saves.\n3. You load ").Append(alt).Append(" to keep playing.");
                if (!oldGroup && !string.IsNullOrEmpty(t.ModName) && t.ModName != "removed plugins")
                {
                    sb.Append("\nIf you reinstall \"").Append(t.ModName).Append("\" in Creations later, this save may load again.");
                }
                if (oldGroup)
                {
                    sb.Append("\nThe old save files stay on disk. You can undo this from the backup.");
                }
                Add("buffy", sb.ToString());
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to do this now?");
                AskOneYes("Do you want me to do this now?", t.PrimaryLabel, false, "", "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "enable_plugin")
            {
                string plugins = string.Join(", ", t.Plugins.ToArray());
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I turn " + plugins + " back on in Plugins.txt. The mod files are still in Data.\n3. I do not change any save.\n4. After that, click Check my mods again. If a load-order warning shows up, click Fix with Buffy on it.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to turn it back on?");
                AskOneYes("Do you want me to turn it back on?", t.PrimaryLabel, true, t.AltLabel, "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "master_order" || t.Kind == "master_off")
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. ");
                if (t.Kind == "master_off") sb.Append("I turn ").Append(t.PluginName).Append(" on in Plugins.txt.\n3. ");
                else sb.Append("I edit Plugins.txt.\n3. ");
                sb.Append("I put ").Append(t.PluginName).Append(" above ").Append(t.DependentPlugin).Append(".\n4. I do not change mod files or saves.");
                Add("buffy", sb.ToString());
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to do this now?");
                AskOneYes("Do you want me to do this now?", t.PrimaryLabel, false, "", "No, not now");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "cleanup_files")
            {
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I also back up these leftover files:\n" + FileListText(t.Files) + "\n3. I delete only those files from Data. I do not touch any save file or plugin.\n4. You can undo this from the backup.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to clean up these leftover files?");
                AskOneYes("Do you want me to clean up these leftover files?", t.PrimaryLabel, false, "", "No, leave them");
                _state = "await_primary";
                return;
            }
            if (t.Kind == "cleanup_tmp")
            {
                Add("buffy", "My fix, step by step:\n1. I back up your Saves folder and Plugins.txt.\n2. I delete only these zero-byte .tmp files:\n" + FileListText(t.Files) + "\nReal .ess save files are never touched.\n3. You can undo this from the backup.");
                if (!string.IsNullOrEmpty(t.Risk)) Add("danger", "Risk: " + t.Risk);
                Add("buffy", "Do you want me to remove " + (t.Files.Count == 1 ? "this temp file" : "these temp files") + "?");
                AskOneYes("Do you want me to remove the temp file?", t.PrimaryLabel, false, "", "No, leave it");
                _state = "await_primary";
                return;
            }

            // Manual only: explain and give the exact numbered steps. Nothing is changed.
            Add("buffy", "The safe fix is: " + p.Fix);
            Add("buffy", "I cannot do this one for you automatically, because it needs Steam, Creations, a download, or a file that is missing. Nothing has been changed. Here are the exact steps to do it by hand:");
            Add("buffy", ManualGuide.ForProblem(_result, p));
            _state = "manual";
            Add("buffy", "You can click Back to results when you are ready.");
            SetDoneOptions();
        }

        private static string FileListText(List<string> files)
        {
            StringBuilder sb = new StringBuilder();
            int shown = 0;
            foreach (string f in files)
            {
                if (shown >= 6)
                {
                    sb.Append("\n- +").Append((files.Count - shown).ToString(CultureInfo.InvariantCulture)).Append(" more");
                    break;
                }
                string size = "";
                try
                {
                    FileInfo fi = new FileInfo(f);
                    if (fi.Exists) size = " (" + Util.FormatBytes(fi.Length) + ")";
                }
                catch
                {
                }
                if (sb.Length > 0) sb.Append("\n");
                sb.Append("- ").Append(Path.GetFileName(f)).Append(size);
                shown++;
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // Choices
        // ------------------------------------------------------------------

        public void Choose(string optionId)
        {
            if (_uiActive) return;
            ChatOption o = FindOption(optionId);
            string label = o != null ? o.Label : optionId;
            Add("user", label);
            ExecuteChoice(optionId);
        }

        private void ExecuteChoice(string optionId)
        {
            if (_uiActive) return;
            if (optionId == "steps")
            {
                ShowManualSteps();
                return;
            }
            if (optionId == "test_ui")
            {
                BeginUiTestConfirm();
                return;
            }
            if (optionId == "test_ui_yes")
            {
                ExecuteUiTest();
                return;
            }
            if (optionId == "test_ui_no")
            {
                Add("buffy", "Okay, I did not test Skyrim input. Nothing was changed.");
                _state = "done";
                SetDoneOptions();
                return;
            }
            if (optionId == "ui_turnoff")
            {
                ExecuteTurnOffUi();
                return;
            }
            if (optionId == "manual_done")
            {
                ExecuteManualDone();
                return;
            }
            if (optionId == "primary")
            {
                ExecutePrimary();
                return;
            }
            if (optionId == "alt")
            {
                ExecuteAlt();
                return;
            }
            if (optionId == "no")
            {
                Add("buffy", "Okay, I did not change anything. All your files are safe.");
                if (_state == "await_primary" || _state == "await_turnoff_method")
                {
                    Add("buffy", "Click Fix with Buffy on any problem whenever you want another try.");
                }
                _state = "done";
                SetDoneOptions();
                return;
            }
            if (optionId == "undo_yes")
            {
                ExecuteUndo();
                return;
            }
            if (optionId == "no_undo")
            {
                Add("buffy", "Okay, I left the fix as it is. Nothing was changed.");
                _state = "done";
                SetDoneOptions();
                return;
            }
            if (optionId == "backup_yes")
            {
                ExecuteBackup();
                return;
            }
            if (optionId == "backup_no")
            {
                Add("buffy", "Okay, I did not make a backup.");
                RestoreAfterBackup(false);
                return;
            }
            if (optionId == "close")
            {
                return;
            }
        }

        public void RequestUndo()
        {
            if (_uiActive) return;
            Add("user", "Undo last fix");
            StartUndoConfirm();
        }

        private void StartUndoConfirm()
        {
            FixRecord rec = FixEngine.PeekUndoable();
            if (rec == null)
            {
                Add("buffy", "There is no fix to undo yet.");
                _state = "done";
                SetDoneOptions();
                return;
            }
            StringBuilder what = new StringBuilder();
            if (rec.PluginsChanged) what.Append("\n- Put Plugins.txt back from the backup.");
            if (rec.RestoreFiles.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (FileRestore fr in rec.RestoreFiles) names.Add(Path.GetFileName(fr.OriginalPath));
                what.Append("\n- Put these files back: ").Append(string.Join(", ", names.ToArray()));
            }
            if (rec.AddedSkips.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (SkipMark sm in rec.AddedSkips) names.Add(Path.GetFileName(sm.FileName));
                what.Append("\n- Remove the skipped mark from: ").Append(string.Join(", ", names.ToArray()));
            }
            if (what.Length == 0) what.Append("\n- Restore the files from the backup.");
            Add("buffy", "Your last fix was: " + rec.Title + ".\n\nDo you want me to undo it using the backup at:\n" + rec.BackupFolder + "?\n\nWhat I will do:" + what.ToString() + "\n\nSave files are never deleted.");
            SetOptions(Opt("undo_yes", "Yes, undo last fix", true), Opt("no_undo", "No, keep it", false));
            _state = "await_undo";
        }

        private void ExecuteUndo()
        {
            UndoResult u = FixEngine.UndoLast(_paths);
            if (!u.Success)
            {
                Add("buffy", u.Message);
                if (u.Message != null && u.Message.IndexOf("Skyrim is open") >= 0)
                {
                    SetOptions(Opt("undo_yes", "Yes, try undo again", true), Opt("no_undo", "No, keep it", false));
                    _state = "await_undo";
                    return;
                }
                _state = "done";
                SetDoneOptions();
                return;
            }
            Add("success", "Done. I undid: " + u.Record.Title);
            Add("buffy", u.AfterText);
            Add("buffy", "Backup folder used:\n" + u.Record.BackupFolder);
            Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  UNDO: " + u.Record.Title + "  |  Backup: " + u.Record.BackupFolder);
            Add("buffy", "The full log is in Activity log. You can save a copy there too.");
            _result = Checker.Run(_paths, FixEngine.LoadSkipped());
            RaiseResultChanged();
            _state = "done";
            SetDoneOptions();
        }

        // ------------------------------------------------------------------
        // Backup now
        // ------------------------------------------------------------------

        public void RequestBackupNow()
        {
            if (_uiActive) return;
            if (_state == "await_backup")
            {
                Add("buffy", "I am already asking about the backup. Please click Yes, back up now or No, not now.");
                return;
            }
            Add("user", "Back up now");
            PrepareBackupPrompt();
        }

        private void PrepareBackupPrompt()
        {
            _backupReturnState = _state;
            _backupReturnOptions = new List<ChatOption>(_options);
            Add("buffy", "I can back up your Saves folder and Plugins.txt now. I will put copies in a new timestamped folder in my Backups folder. I will not change any game file. Do you want me to do this?");
            SetOptions(Opt("backup_yes", "Yes, back up now", true), Opt("backup_no", "No, not now", false));
            _state = "await_backup";
        }

        private void ExecuteBackup()
        {
            FixResult r = FixEngine.DoBackupNow(_paths);
            if (!r.Success)
            {
                Add("buffy", r.Message);
                RestoreAfterBackup(false);
                return;
            }
            Add("success", "Done. I made a backup. Nothing was changed.");
            Add("buffy", "Backup folder:\n" + r.BackupFolder + "\n\n" + r.Record.After);
            Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  Backup: " + r.Record.Title + "  |  Backup: " + r.BackupFolder);
            RestoreAfterBackup(true);
        }

        private void RestoreAfterBackup(bool success)
        {
            string oldState = _backupReturnState;
            List<ChatOption> oldOptions = _backupReturnOptions;
            _backupReturnState = "";
            _backupReturnOptions = new List<ChatOption>();
            if (!string.IsNullOrEmpty(oldState) && oldState.StartsWith("await_") && oldOptions != null)
            {
                _state = oldState;
                _options = oldOptions;
                if (success) Add("buffy", "Back to your fix. Do you want me to continue?");
                return;
            }
            _state = "done";
            SetDoneOptions();
        }

        // ------------------------------------------------------------------
        // Primary and alternate actions
        // ------------------------------------------------------------------

        private void ExecutePrimary()
        {
            BuffyTask t = _task;
            if (t == null) { _state = "done"; SetDoneOptions(); return; }
            if (t.Kind == "disable_and_skip")
            {
                ExecuteTurnOffFile(false);
                return;
            }
            if (t.Kind == "order")
            {
                SaveInfo anchor = FindSave(t.AnchorSaveFile);
                FixResult r = FixEngine.DoOrderFix(_paths, _result, anchor);
                string anchorName = anchor != null ? anchor.DisplayName : t.AnchorSaveName;
                string success = "I fixed the plugin order in Plugins.txt so it matches " + anchorName + ". No mod was turned off and no save was changed.";
                string shortChange = "Before: Plugins.txt order did not match " + anchorName + ".\nAfter: Plugins.txt matches " + anchorName + ". Mod files and saves were not changed.";
                FinishFix(r, success, t.NextStep, shortChange, "");
                return;
            }
            if (t.Kind == "skip_saves" || t.Kind == "skip_saves_alt_disable")
            {
                bool keepMod = t.Kind == "skip_saves_alt_disable";
                List<string> notes = new List<string>();
                bool single = t.Saves.Count == 1;
                for (int i = 0; i < t.Saves.Count; i++)
                {
                    if (single)
                    {
                        string note = "Skipped";
                        if (!string.IsNullOrEmpty(t.AltSaveName)) note += ". Load " + t.AltSaveName + ".";
                        if (keepMod) note = "Skipped. " + t.ModName + " stays on. Load " + t.AltSaveName + ".";
                        else if (!string.IsNullOrEmpty(t.PluginName)) note = "Needs " + t.PluginName + " (not installed). " + note;
                        notes.Add(note);
                    }
                    else
                    {
                        notes.Add("Old save needs removed plugins.");
                    }
                }
                string title = "Skip " + t.SaveName;
                FixResult r = FixEngine.DoSkipSaves(_paths, title, t.SaveName, t.Saves, notes);
                string success = keepMod
                    ? "I marked " + t.SaveName + " as skipped and left " + t.ModName + " on. The save file is still on disk."
                    : "I marked " + t.SaveName + " as skipped. " + (single ? "The save file is still on disk." : "The old save files are still on disk.");
                string shortChange = keepMod
                    ? "Before: " + t.SaveName + " was not skipped.\nAfter: " + t.SaveName + " is marked SKIPPED; " + t.ModName + " stays ON. Its save file is still on disk."
                    : "Before: " + t.SaveName + " was not skipped.\nAfter: " + t.SaveName + " is marked SKIPPED. " + (single ? "Its save file is still on disk." : "The old save files are still on disk.");
                string extra = "";
                if (single && !keepMod && !string.IsNullOrEmpty(t.ModName) && t.ModName != "removed plugins")
                {
                    extra = "If you reinstall \"" + t.ModName + "\" in Creations later, this save may load again.";
                }
                FinishFix(r, success, t.NextStep, shortChange, extra);
                return;
            }
            if (t.Kind == "enable_plugin")
            {
                string names = string.Join(", ", t.Plugins.ToArray());
                string title = "Turn " + names + " back on in Plugins.txt";
                FixResult r = FixEngine.DoEnablePlugins(_paths, _result, t.Plugins, title);
                string success = "I turned " + names + " back on in Plugins.txt. The mod files are still in Data and no save was changed.";
                string shortChange = "Before: " + names + " was OFF or not listed in Plugins.txt.\nAfter: " + names + " is ON in Plugins.txt. Mod files and saves were not changed.";
                FinishFix(r, success, t.NextStep, shortChange, "");
                return;
            }
            if (t.Kind == "master_order" || t.Kind == "master_off")
            {
                bool enableFirst = t.Kind == "master_off";
                string title = enableFirst
                    ? "Turn on " + t.PluginName + " and move it above " + t.DependentPlugin
                    : "Move " + t.PluginName + " above " + t.DependentPlugin;
                FixResult r = FixEngine.DoMasterFix(_paths, _result, t.PluginName, t.DependentPlugin, enableFirst, title);
                string success = "I " + (enableFirst ? "turned " + t.PluginName + " on and " : "") + "put " + t.PluginName + " above " + t.DependentPlugin + " in Plugins.txt. No save was changed.";
                string shortChange = "Before: " + t.PluginName + " " + (enableFirst ? "was OFF and " : "") + "loaded after " + t.DependentPlugin + ".\nAfter: " + t.PluginName + " is ON and loads before " + t.DependentPlugin + ". Mod files and saves were not changed.";
                FinishFix(r, success, t.NextStep, shortChange, "");
                return;
            }
            if (t.Kind == "cleanup_files" || t.Kind == "cleanup_tmp")
            {
                bool temp = t.Kind == "cleanup_tmp";
                int count = t.Files.Count;
                string title = temp
                    ? "Remove zero-byte temp save " + (count == 1 ? "file" : "files")
                    : "Clean up " + count + " leftover .bsa " + (count == 1 ? "file" : "files");
                FixResult r = FixEngine.DoCleanupFiles(_paths, title, t.Files, temp);
                string word = count == 1 ? "file" : "files";
                string success = temp
                    ? "I backed up and removed the zero-byte temp " + word + ". No .ess save file was touched."
                    : "I backed up and deleted " + count + " leftover .bsa " + word + ". No save file or plugin was touched.";
                string shortChange = "Before: " + count + " " + word + " existed.\nAfter: " + count + " " + word + " deleted after backup. No .ess save file was touched.";
                FinishFix(r, success, t.NextStep, shortChange, "");
                return;
            }
            Add("buffy", "I cannot do this one automatically. Nothing was changed.");
            _state = "done";
            SetDoneOptions();
        }

        // ------------------------------------------------------------------
        // Turn off a mod: file first, Skyrim menu when Plugins.txt is locked
        // ------------------------------------------------------------------

        private void ExecuteTurnOffFile(bool fromAlt)
        {
            BuffyTask t = _task;
            if (t == null) { _state = "done"; SetDoneOptions(); return; }
            if (FixEngine.IsPluginsLocked(_paths))
            {
                StartTurnOffChoice(fromAlt);
                return;
            }
            DoTurnOffFileNow(fromAlt);
        }

        private void DoTurnOffFileNow(bool fromAlt)
        {
            BuffyTask t = _task;
            string alt = string.IsNullOrEmpty(t.AltSaveName) ? "a good save" : t.AltSaveName;
            string note = fromAlt
                ? "Skipped after turning off " + t.ModName + ". Load " + alt + "."
                : "Skipped so " + t.ModName + " can stay off. Load " + alt + ".";
            string title = fromAlt ? "Turn off " + t.ModName + " and skip " + t.SaveName : "Disable " + t.ModName + " and skip " + t.SaveName;
            FixResult r = FixEngine.DoDisableAndSkip(_paths, _result, t.PluginName, t.ModName, t.SaveFile, note, title);
            if (!r.Success && !r.NoChange && r.Message != null && r.Message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // The file became locked between the check and the edit. Offer the Skyrim menu.
                StartTurnOffChoice(fromAlt);
                return;
            }
            string success = "I turned off " + t.ModName + " in Plugins.txt (its files are still in Data) and marked " + t.SaveName + " as skipped.";
            string shortChange = "Before: " + t.ModName + " was ON in Plugins.txt; " + t.SaveName + " was not skipped.\nAfter: " + t.ModName + " is OFF in Plugins.txt (files kept); " + t.SaveName + " is marked SKIPPED. Its save file is still on disk.";
            string extra = "";
            string next = t.NextStep;
            if (fromAlt)
            {
                extra = string.IsNullOrEmpty(t.AltRisk) ? "" : "Remember: " + t.AltRisk + " If other saves now need " + t.ModName + ", click Fix with Buffy on their problems after this.";
                next = string.IsNullOrEmpty(t.AltNextStep) ? t.NextStep : t.AltNextStep;
            }
            FinishFix(r, success, next, shortChange, extra);
        }

        private void StartTurnOffChoice(bool fromAlt)
        {
            _turnOffFromAlt = fromAlt;
            BuffyTask t = _task;
            string mod = string.IsNullOrEmpty(t.ModName) ? "the mod" : t.ModName;
            Add("buffy", "Plugins.txt is locked for writing, probably because Skyrim is open. I did not change any file. I can turn off \"" + mod + "\" in Skyrim's Creations menu with real mouse and keyboard input, one step at a time.");
            Add("buffy", "I will say each step in this chat before it happens. The Stop button at the top and the Ctrl+Alt+X hotkey stop me at any time. I never open, overwrite, or delete a save, I never press Delete, and I never click on a guess. If the screen does not match what I expect, I stop and show you the steps.");
            UiWindowInfo win = GameUi.FindSkyrimWindow();
            if (win == null)
            {
                string why = GameUi.IsSkyrimRunning() ? "Skyrim is running, but I could not find its main window." : "Skyrim is not running.";
                Add("buffy", "I cannot use the Skyrim menu now. " + why + " Nothing was changed. Here are the exact steps to do it by hand:");
                Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
                SetOptions(Opt("ui_turnoff", "Try the Skyrim menu again", true), Opt("steps", "Show me the steps", false), Opt("no", "No, not now", false));
                _state = "await_turnoff_method";
                return;
            }
            Add("buffy", "I found the Skyrim window: " + win.Describe() + ".");
            Add("buffy", "Do you want me to turn off \"" + mod + "\" in the Skyrim Creations menu now? I will first make a backup, then use the mouse and keyboard for this one fix.");
            SetOptions(Opt("ui_turnoff", "Yes, use the Skyrim menu", true), Opt("steps", "No, show me the steps", false), Opt("no", "No, not now", false));
            _state = "await_turnoff_method";
        }

        private void ExecuteTurnOffUi()
        {
            BuffyTask t = _task;
            if (t == null || !IsTurnOffTask()) { _state = "done"; SetDoneOptions(); return; }
            bool fromAlt = _turnOffFromAlt;
            string mod = string.IsNullOrEmpty(t.ModName) ? "the mod" : t.ModName;

            // File path stays preferred: if Plugins.txt is not locked anymore, use it instead.
            if (!FixEngine.IsPluginsLocked(_paths))
            {
                Add("buffy", "Plugins.txt is not locked now, so I will use the file fix instead of the game menu.");
                DoTurnOffFileNow(fromAlt);
                return;
            }

            UiWindowInfo win = GameUi.FindSkyrimWindow();
            if (win == null)
            {
                string why = GameUi.IsSkyrimRunning() ? "Skyrim is running, but I could not find its main window." : "Skyrim is not running.";
                Add("buffy", "I did not use the Skyrim menu because " + why + " Nothing was changed. Here are the exact steps to do it by hand:");
                Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
                SetTurnOffFailedOptions();
                _state = "manual_shown";
                return;
            }
            string bringError;
            if (!GameUi.BringToFront(win, out bringError))
            {
                Add("buffy", "I did not use the Skyrim menu. " + bringError + " Nothing was changed. Here are the exact steps to do it by hand:");
                Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
                SetTurnOffFailedOptions();
                _state = "manual_shown";
                return;
            }
            Add("buffy", "The Skyrim window is in front. Before I touch the game menu, I will make a backup of your Saves folder and Plugins.txt.");
            FixResult backup = FixEngine.DoBackupNow(_paths);
            if (!backup.Success)
            {
                Add("buffy", "I could not make the backup, so I did not use the Skyrim menu. " + backup.Message + " Here are the exact steps to do it by hand:");
                Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
                SetTurnOffFailedOptions();
                _state = "manual_shown";
                return;
            }
            Add("buffy", "Backup made:\n" + backup.BackupFolder);

            _uiActive = true;
            _state = "ui_running";
            SetOptions();
            Add("buffy", "Yes. I will use the Skyrim window now, one step at a time. Click Stop at the top or press Ctrl+Alt+X to stop me. I will say each step before it happens. I never touch a save slot and I never press Delete.");
            RaiseUpdated();

            UiResult res;
            try
            {
                res = GameUi.TurnOffPlugin(win, t.PluginName, t.ModName, delegate(string text)
                {
                    Add("buffy", text);
                    RaiseUpdated();
                });
            }
            catch (Exception ex)
            {
                res = new UiResult();
                res.Success = false;
                res.Uncertain = true;
                res.Reason = "I hit an unexpected error while using the Skyrim window: " + ex.Message;
                FixEngine.LogUiEntry("Turn off " + mod + ": error", win.Describe(), "(none)", "(not read)", "None", "FAILED: " + ex.Message);
            }
            finally
            {
                _uiActive = false;
            }

            if (res.Success && res.DisabledConfirmed)
            {
                CompleteTurnOffSuccess(res, backup, fromAlt);
                return;
            }

            if (res.Stopped)
            {
                Add("buffy", "Stopped. " + res.Reason + " I did not send any more input.");
                Add("buffy", "I cannot confirm that \"" + mod + "\" is off. Look at the Skyrim screen, then use these exact steps to finish by hand:");
            }
            else
            {
                Add("buffy", "I stopped. " + res.Reason);
                if (res.Uncertain) Add("buffy", "I cannot confirm the final state of the Skyrim screen, so check it before you continue. I did not try again.");
                Add("buffy", "Here are the exact steps to finish by hand:");
            }
            Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
            SetTurnOffFailedOptions();
            _state = "manual_shown";
        }

        private void SetTurnOffFailedOptions()
        {
            SetOptions(Opt("manual_done", "I did it by hand: mark the save skipped", true),
                Opt("ui_turnoff", "Try the Skyrim menu again", false),
                Opt("steps", "Show me the steps", false),
                Opt("close", "Back to results", false));
        }

        private void CompleteTurnOffSuccess(UiResult res, FixResult backup, bool fromAlt)
        {
            BuffyTask t = _task;
            string mod = string.IsNullOrEmpty(t.ModName) ? "the mod" : t.ModName;
            string alt = string.IsNullOrEmpty(t.AltSaveName) ? "a good save" : t.AltSaveName;
            Add("success", "Done. I turned off \"" + mod + "\" in Skyrim's Creations menu and confirmed it.");
            Add("buffy", res.Summary);
            if (!string.IsNullOrEmpty(res.Reason)) Add("buffy", res.Reason);
            Add("buffy", "The Skyrim menu change was made with real mouse and keyboard input. Every screen check and input action is in Activity log.");

            string note = "Skipped after turning off " + mod + " in Skyrim's Creations menu. Load " + alt + ".";
            string title = "Turn off " + mod + " and skip " + t.SaveName;
            List<string> files = new List<string>();
            files.Add(t.SaveFile);
            List<string> notes = new List<string>();
            notes.Add(note);
            FixResult r = FixEngine.DoSkipSaves(_paths, title, t.SaveName, files, notes);
            if (r == null || (!r.Success && !r.NoChange))
            {
                Add("buffy", "The mod is off, but I could not mark the save skipped: " + (r != null ? r.Message : "unknown error") + " Here is what to do by hand:");
                Add("buffy", ManualGuide.ForTurnOff(t.ModName, t.SaveName, t.AltSaveName));
                SetTurnOffFailedOptions();
                _state = "manual_shown";
                return;
            }
            if (r.NoChange) Add("buffy", r.Message);
            else Add("success", "Done. I marked " + t.SaveName + " as skipped. The save file stays on disk.");

            Add("buffy", "Backup made before the game menu:\n" + backup.BackupFolder);
            Add("buffy", "What changed:\nBefore: " + mod + " was ON in Skyrim and " + t.SaveName + " was not skipped.\nAfter: " + mod + " is OFF in Skyrim (I turned it off in Creations and confirmed the enabled count went down), and " + t.SaveName + " is marked SKIPPED. Its save file is still on disk.");
            if (fromAlt && !string.IsNullOrEmpty(t.AltRisk)) Add("buffy", "Remember: " + t.AltRisk + " If other saves now need " + mod + ", click Fix with Buffy on their problems after this.");
            string next = fromAlt ? (string.IsNullOrEmpty(t.AltNextStep) ? t.NextStep : t.AltNextStep) : t.NextStep;
            if (!string.IsNullOrEmpty(next)) Add("buffy", "Next step: " + next);
            Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  GAME UI OFF: " + mod + "  |  Backup: " + backup.BackupFolder);
            _result = Checker.Run(_paths, FixEngine.LoadSkipped());
            RaiseResultChanged();
            _state = "done";
            SetDoneOptions();
        }

        private void ExecuteManualDone()
        {
            BuffyTask t = _task;
            if (t == null || !IsTurnOffTask())
            {
                Add("buffy", "There is nothing to mark skipped here.");
                _state = "done";
                SetDoneOptions();
                return;
            }
            bool fromAlt = _turnOffFromAlt;
            string mod = string.IsNullOrEmpty(t.ModName) ? "the mod" : t.ModName;
            string alt = string.IsNullOrEmpty(t.AltSaveName) ? "a good save" : t.AltSaveName;
            Add("buffy", "Okay. I will mark " + t.SaveName + " as skipped. I will not change Plugins.txt or the game menu, because you told me you turned \"" + mod + "\" off by hand.");
            string title = "Turn off " + mod + " by hand and skip " + t.SaveName;
            List<string> files = new List<string>();
            files.Add(t.SaveFile);
            List<string> notes = new List<string>();
            notes.Add("Skipped after turning off " + mod + " by hand in Skyrim. Load " + alt + ".");
            FixResult r = FixEngine.DoSkipSaves(_paths, title, t.SaveName, files, notes);
            if (r == null || (!r.Success && !r.NoChange))
            {
                Add("buffy", "I could not mark the save skipped: " + (r != null ? r.Message : "unknown error") + " Nothing else was changed.");
                SetTurnOffFailedOptions();
                _state = "manual_shown";
                return;
            }
            if (r.NoChange) Add("buffy", r.Message);
            else Add("success", "Done. I marked " + t.SaveName + " as skipped. The save file stays on disk.");
            Add("buffy", "What changed:\nBefore: " + t.SaveName + " was not skipped.\nAfter: " + t.SaveName + " is marked SKIPPED. I did not edit Plugins.txt or the game menu; you turned \"" + mod + "\" off by hand. Its save file is still on disk.");
            if (!string.IsNullOrEmpty(r.BackupFolder)) Add("buffy", "Backup folder:\n" + r.BackupFolder);
            if (fromAlt && !string.IsNullOrEmpty(t.AltRisk)) Add("buffy", "Remember: " + t.AltRisk);
            string next = fromAlt ? (string.IsNullOrEmpty(t.AltNextStep) ? t.NextStep : t.AltNextStep) : t.NextStep;
            if (!string.IsNullOrEmpty(next)) Add("buffy", "Next step: " + next);
            Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  " + title + "  |  Backup: " + r.BackupFolder);
            _result = Checker.Run(_paths, FixEngine.LoadSkipped());
            RaiseResultChanged();
            _state = "done";
            SetDoneOptions();
        }

        // ------------------------------------------------------------------
        // Manual steps and harmless Skyrim input test (idle chat)
        // ------------------------------------------------------------------

        private void ShowManualSteps()
        {
            if (_state == "await_ui_test")
            {
                Add("buffy", ManualGuide.ForCreationsTest());
                return;
            }
            if (_state == "await_turnoff_method" && _task != null)
            {
                Add("buffy", ManualGuide.ForTurnOff(_task.ModName, _task.SaveName, _task.AltSaveName));
                return;
            }
            if (_problem != null)
            {
                Add("buffy", ManualGuide.ForProblem(_result, _problem));
                return;
            }
            Add("buffy", "Pick a problem, click Fix with Buffy, and then click Show me the steps.");
        }

        private void BeginUiTestConfirm()
        {
            Add("buffy", "This is a harmless test of computer-use. I will find the Skyrim Special Edition window, bring it to the front, take a screenshot, click CREATIONS, check the Creations screen, then press Escape to close it. I will not turn any mod on or off, and I will not touch a save. Skyrim must be running and showing the main menu.");
            Add("buffy", "Do you want me to test Skyrim input now?");
            SetOptions(Opt("test_ui_yes", "Yes, test Skyrim input", true), Opt("steps", "Show me the steps", false), Opt("test_ui_no", "No, not now", false));
            _state = "await_ui_test";
        }

        private void ExecuteUiTest()
        {
            UiWindowInfo win = GameUi.FindSkyrimWindow();
            if (win == null)
            {
                string why = GameUi.IsSkyrimRunning() ? "Skyrim is running, but I could not find its main window." : "Skyrim is not running.";
                Add("buffy", "I did not test Skyrim input because " + why + " Nothing was changed. Here is how to check the Creations menu by hand:");
                Add("buffy", ManualGuide.ForCreationsTest());
                SetOptions(Opt("test_ui", "Try the Skyrim input test again", true), Opt("close", "Back to results", false));
                _state = "done";
                return;
            }
            string bringError;
            if (!GameUi.BringToFront(win, out bringError))
            {
                Add("buffy", "I did not test Skyrim input. " + bringError + " Nothing was changed. Here is how to check the Creations menu by hand:");
                Add("buffy", ManualGuide.ForCreationsTest());
                SetOptions(Opt("test_ui", "Try the Skyrim input test again", true), Opt("close", "Back to results", false));
                _state = "done";
                return;
            }
            Add("buffy", "I found the Skyrim window: " + win.Describe() + ". It is in front now.");
            _uiActive = true;
            _state = "ui_running";
            SetOptions();
            Add("buffy", "Yes. I will test the Skyrim window now, one step at a time. Click Stop at the top or press Ctrl+Alt+X to stop me. I never touch a save and I never press Delete.");
            RaiseUpdated();

            UiResult res;
            try
            {
                res = GameUi.TestCreationsHarmless(win, delegate(string text)
                {
                    Add("buffy", text);
                    RaiseUpdated();
                });
            }
            catch (Exception ex)
            {
                res = new UiResult();
                res.Success = false;
                res.Reason = "I hit an unexpected error while testing the Skyrim window: " + ex.Message;
                FixEngine.LogUiEntry("Harmless test: error", win.Describe(), "(none)", "(not read)", "None", "FAILED: " + ex.Message);
            }
            finally
            {
                _uiActive = false;
            }

            if (res.Success)
            {
                Add("success", "Done. " + res.Summary);
                Add("buffy", "Nothing was changed. Every screen check and input action is in Activity log (buffy-log.txt).");
                Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  GAME UI TEST: Creations opened and closed  |  No changes made");
                SetOptions(Opt("test_ui", "Test Skyrim input again", false), Opt("close", "Back to results", true));
                _state = "done";
                return;
            }
            if (res.Stopped) Add("buffy", "Stopped. " + res.Reason + " I did not send any more input.");
            else Add("buffy", "I stopped. " + res.Reason);
            Add("buffy", "Here are the exact steps to check the Creations menu by hand:");
            Add("buffy", ManualGuide.ForCreationsTest());
            SetOptions(Opt("test_ui", "Try the Skyrim input test again", true), Opt("close", "Back to results", false));
            _state = "done";
        }

        private void ExecuteAlt()
        {
            BuffyTask t = _task;
            if (t == null) { _state = "done"; SetDoneOptions(); return; }
            if (t.Kind == "skip_saves_alt_disable" && t.AltKind == "disable_and_skip")
            {
                ExecuteTurnOffFile(true);
                return;
            }
            if (t.Kind == "disable_and_skip" && t.AltKind == "skip_only")
            {
                string alt = string.IsNullOrEmpty(t.AltSaveName) ? "a good save" : t.AltSaveName;
                List<string> files = new List<string>();
                files.Add(t.SaveFile);
                List<string> notes = new List<string>();
                notes.Add("Kept " + t.ModName + " on. Skipped. Load " + alt + ".");
                string title = "Skip " + t.SaveName + " only (keep " + t.ModName + ")";
                FixResult r = FixEngine.DoSkipSaves(_paths, title, t.SaveName, files, notes);
                string success = "I left " + t.ModName + " turned on. I marked " + t.SaveName + " as skipped. The save file is still on disk.";
                string shortChange = "Before: " + t.ModName + " was ON; " + t.SaveName + " was not skipped.\nAfter: " + t.ModName + " is still ON; " + t.SaveName + " is marked SKIPPED. Its save file is still on disk.";
                string extra = string.IsNullOrEmpty(t.AltRisk) ? "" : "Remember: " + t.AltRisk;
                string next = string.IsNullOrEmpty(t.AltNextStep) ? t.NextStep : t.AltNextStep;
                FinishFix(r, success, next, shortChange, extra);
                return;
            }
            if (t.Kind == "enable_plugin" && t.AltKind == "skip_saves")
            {
                string names = string.Join(", ", t.Plugins.ToArray());
                string alt = string.IsNullOrEmpty(t.AltSaveName) ? "a good save" : t.AltSaveName;
                List<string> files = new List<string>();
                files.Add(t.SaveFile);
                List<string> notes = new List<string>();
                notes.Add("Skipped because " + names + " stays off. Load " + alt + ".");
                string title = "Skip " + t.SaveName + " (keep " + names + " off)";
                FixResult r = FixEngine.DoSkipSaves(_paths, title, t.SaveName, files, notes);
                string success = "I left " + names + " turned off. I marked " + t.SaveName + " as skipped. The save file is still on disk.";
                string shortChange = "Before: " + t.SaveName + " was not skipped.\nAfter: " + t.SaveName + " is marked SKIPPED; " + names + " stays OFF in Plugins.txt.";
                string extra = string.IsNullOrEmpty(t.AltRisk) ? "" : "Remember: " + t.AltRisk;
                string next = string.IsNullOrEmpty(t.AltNextStep) ? t.NextStep : t.AltNextStep;
                FinishFix(r, success, next, shortChange, extra);
                return;
            }
            Add("buffy", "I cannot do that option safely. Nothing was changed.");
            _state = "done";
            SetDoneOptions();
        }

        private SaveInfo FindSave(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || _result == null) return null;
            foreach (SaveInfo s in _result.Saves)
            {
                if (s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        private void FinishFix(FixResult r, string successLine, string nextStep, string shortChange, string extraNote)
        {
            if (r == null)
            {
                Add("buffy", "I could not do that. Nothing was changed.");
                _state = "done";
                SetDoneOptions();
                return;
            }
            if (r.NoChange)
            {
                Add("buffy", r.Message);
                _state = "done";
                SetDoneOptions();
                return;
            }
            if (!r.Success)
            {
                Add("buffy", r.Message);
                if (!string.IsNullOrEmpty(r.BackupFolder)) Add("buffy", "Backup folder:\n" + r.BackupFolder);
                bool locked = r.Message != null && r.Message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0;
                if (locked)
                {
                    Add("buffy", "Skyrim has Plugins.txt open, so I cannot edit it for this fix. I did not change anything. I can only explain this one with steps:");
                    Add("buffy", ManualGuide.ForProblem(_result, _problem));
                    _state = "done";
                    SetDoneOptions();
                    return;
                }
                bool blocked = r.Message != null && r.Message.IndexOf("Skyrim is open") >= 0;
                if (blocked)
                {
                    Add("buffy", "Close Skyrim, then click Yes again. I have not changed anything.");
                    return;
                }
                _state = "done";
                SetDoneOptions();
                return;
            }

            Add("success", "Done. " + successLine);
            Add("buffy", "I backed up your Saves folder and Plugins.txt to:\n" + r.BackupFolder);
            Add("buffy", "What changed:\n" + shortChange + "\n\nYou can click Undo last fix to put it back. The full log is in Activity log.");
            if (!string.IsNullOrEmpty(extraNote)) Add("buffy", extraNote);
            if (!string.IsNullOrEmpty(nextStep)) Add("buffy", "Next step: " + nextStep);
            Add("system", "Logged " + DateTime.Now.ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "  |  " + r.Record.Title + "  |  Backup: " + r.BackupFolder);

            _result = Checker.Run(_paths, FixEngine.LoadSkipped());
            RaiseResultChanged();
            _state = "done";
            SetDoneOptions();
        }

        private void RaiseResultChanged()
        {
            EventHandler h = ResultChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        // ------------------------------------------------------------------
        // Typed chat input
        // ------------------------------------------------------------------

        public void HandleText(string raw)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0) return;
            Add("user", text);
            string clean = CleanText(text);

            if (_uiActive || _state == "ui_running")
            {
                Add("buffy", "I am using the Skyrim window right now. Click Stop at the top or press Ctrl+Alt+X first.");
                return;
            }
            if (_state == "await_ui_test")
            {
                if (IsYes(clean)) { ExecuteChoice("test_ui_yes"); return; }
                if (IsNo(clean)) { ExecuteChoice("test_ui_no"); return; }
                if (IsStepsWord(clean)) { ShowManualSteps(); return; }
                Add("buffy", "I am asking about the harmless Skyrim input test. Please click Yes, test Skyrim input or No, not now, or type yes, steps, or no.");
                return;
            }
            if (_state == "await_turnoff_method")
            {
                if (IsYes(clean)) { ExecuteChoice("ui_turnoff"); return; }
                if (IsNo(clean)) { ExecuteChoice("no"); return; }
                if (IsStepsWord(clean)) { ShowManualSteps(); return; }
                Add("buffy", "I am asking how to turn off the mod. Please click Yes, use the Skyrim menu, or type yes, steps, or no.");
                return;
            }
            if (_state == "await_undo")
            {
                if (IsYes(clean)) { ExecuteChoice("undo_yes"); return; }
                if (IsNo(clean)) { ExecuteChoice("no_undo"); return; }
                Add("buffy", "I am asking about undo. Please click Yes, undo last fix or No, keep it, or type yes or no.");
                return;
            }
            if (_state == "await_backup")
            {
                if (IsYes(clean)) { ExecuteChoice("backup_yes"); return; }
                if (IsNo(clean)) { ExecuteChoice("backup_no"); return; }
                Add("buffy", "I am asking about a backup. Please click Yes, back up now or No, not now, or type yes or no.");
                return;
            }
            if (_state == "await_primary")
            {
                if (IsYes(clean)) { ExecuteChoice("primary"); return; }
                if (IsNo(clean)) { ExecuteChoice("no"); return; }
                if (IsStepsWord(clean)) { ShowManualSteps(); return; }
                if ((clean == "skip" || clean.StartsWith("skip ")) && FindOption("alt") != null) { ExecuteChoice("alt"); return; }
                if (IsUndoWord(clean)) { Add("buffy", "I am waiting for your yes or no on this fix. Click No, not now first if you want to undo an older fix."); return; }
                Add("buffy", "I did not understand that. Please click one of the buttons below, or type yes or no.");
                return;
            }
            if (IsUndoWord(clean))
            {
                StartUndoConfirm();
                return;
            }
            if (IsBackupWord(clean))
            {
                if (_state == "await_backup") { Add("buffy", "I am already asking about the backup. Please type yes or no."); return; }
                PrepareBackupPrompt();
                return;
            }
            if (IsYes(clean) || IsNo(clean))
            {
                Add("buffy", "I am not waiting for a yes or no right now. Click Fix with Buffy on a problem, or type undo or backup.");
                return;
            }
            if (clean == "test" || clean == "test input" || clean == "test skyrim" || clean == "test skyrim input" || clean == "test ui")
            {
                BeginUiTestConfirm();
                return;
            }
            if (IsStepsWord(clean))
            {
                Add("buffy", "Open a problem and click Fix with Buffy to see its steps.");
                return;
            }
            Add("buffy", "I did not understand that. Click Fix with Buffy on a problem, or type undo or backup.");
        }

        private static string CleanText(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s.Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c) || c == ' ') sb.Append(c);
            }
            string collapsed = sb.ToString();
            while (collapsed.IndexOf("  ") >= 0) collapsed = collapsed.Replace("  ", " ");
            return collapsed.Trim();
        }

        private static bool IsYes(string clean)
        {
            if (clean == "yes" || clean == "y" || clean == "yeah" || clean == "yep" || clean == "ok" || clean == "okay" || clean == "sure" || clean == "do it" || clean == "fix it" || clean == "go ahead" || clean == "yes please" || clean == "yes do it" || clean == "please do" || clean == "please do it" || clean == "yes fix it") return true;
            return clean.StartsWith("yes ");
        }

        private static bool IsNo(string clean)
        {
            if (clean == "no" || clean == "n" || clean == "nope" || clean == "not now" || clean == "cancel" || clean == "stop" || clean == "no thanks" || clean == "no thank you" || clean == "keep it" || clean == "leave it" || clean == "dont" || clean == "do not") return true;
            return clean.StartsWith("no ");
        }

        private static bool IsUndoWord(string clean)
        {
            return clean == "undo" || clean.StartsWith("undo ") || clean == "revert" || clean.StartsWith("revert ");
        }

        private static bool IsBackupWord(string clean)
        {
            return clean == "backup" || clean == "back up" || clean.StartsWith("backup ") || clean.StartsWith("back up ") || clean == "make a backup" || clean == "create a backup" || clean == "make backup";
        }

        private static bool IsStepsWord(string clean)
        {
            return clean == "steps" || clean == "step" || clean == "show steps" || clean == "show me the steps" || clean == "show me steps" || clean == "manual" || clean == "manual steps" || clean == "show manual steps" || clean == "help";
        }
    }
}
