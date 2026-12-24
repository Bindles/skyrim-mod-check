using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    public class FoldersForm : Form
    {
        private TextBox _gameBox;
        private TextBox _pluginsBox;
        private TextBox _savesBox;
        private RoundedButton _browseGame;
        private RoundedButton _browsePlugins;
        private RoundedButton _browseSaves;
        private RoundedButton _autoBtn;
        private RoundedButton _cancelBtn;
        private RoundedButton _saveBtn;
        private readonly bool _noActivate;

        public AppPaths ResultPaths { get; private set; }

        protected override bool ShowWithoutActivation
        {
            get { return _noActivate; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (_noActivate) cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return cp;
            }
        }

        public FoldersForm(AppPaths current, bool noActivate = false)
        {
            _noActivate = noActivate;
            Text = "Folders - Skyrim Mod Check";
            Font = Theme.BoxBody;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(740, 478);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Icon = AppIcon.Create();

            Label title = new Label();
            title.AutoSize = false;
            title.Text = "Where should Skyrim Mod Check look?";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.SetBounds(26, 20, 690, 32);
            Controls.Add(title);

            Label sub = new Label();
            sub.AutoSize = false;
            sub.Text = "It only reads these places. Pick another folder if Skyrim is installed somewhere else.";
            sub.Font = Theme.BoxBody;
            sub.ForeColor = Theme.TextSoft;
            sub.BackColor = Theme.Bg;
            sub.SetBounds(27, 54, 688, 22);
            Controls.Add(sub);

            _gameBox = AddRow("Skyrim game folder", "The folder that contains Data and SkyrimSE.exe.", 94, 134, out _browseGame);
            _pluginsBox = AddRow("Plugins.txt file", "Usually AppData\\Local\\Skyrim Special Edition\\Plugins.txt.", 180, 220, out _browsePlugins);
            _savesBox = AddRow("Saves folder", "Usually Documents\\My Games\\Skyrim Special Edition\\Saves (or OneDrive Documents).", 266, 306, out _browseSaves);

            Label info = new Label();
            info.AutoSize = false;
            info.Text = "Folder paths are saved only when you click Save. Nothing in your game folder, Plugins.txt, or Saves is changed.";
            info.Font = Theme.RowSmall;
            info.ForeColor = Theme.Muted;
            info.BackColor = Theme.Bg;
            info.SetBounds(27, 350, 686, 38);
            Controls.Add(info);

            _autoBtn = new RoundedButton();
            _autoBtn.Kind = ButtonKind.Secondary;
            _autoBtn.Text = "Use automatic paths";
            _autoBtn.Font = Theme.ButtonSecondary;
            _autoBtn.BackColor = Theme.Bg;
            _autoBtn.SetBounds(26, 412, 190, 42);
            _autoBtn.Click += OnAutoClick;
            Controls.Add(_autoBtn);

            _cancelBtn = new RoundedButton();
            _cancelBtn.Kind = ButtonKind.Secondary;
            _cancelBtn.Text = "Cancel";
            _cancelBtn.Font = Theme.ButtonSecondary;
            _cancelBtn.BackColor = Theme.Bg;
            _cancelBtn.SetBounds(510, 412, 94, 42);
            _cancelBtn.DialogResult = DialogResult.Cancel;
            Controls.Add(_cancelBtn);

            _saveBtn = new RoundedButton();
            _saveBtn.Kind = ButtonKind.Primary;
            _saveBtn.Text = "Save";
            _saveBtn.Font = Theme.ButtonSecondary;
            _saveBtn.BackColor = Theme.Bg;
            _saveBtn.SetBounds(616, 412, 98, 42);
            _saveBtn.Click += OnSaveClick;
            Controls.Add(_saveBtn);

            AcceptButton = _saveBtn;
            CancelButton = _cancelBtn;

            AppPaths p = current ?? PathFinder.AutoDetect();
            _gameBox.Text = p.GameFolder ?? "";
            _pluginsBox.Text = p.PluginsTxt ?? "";
            _savesBox.Text = p.SavesFolder ?? "";

            _browseGame.Click += OnBrowseGame;
            _browsePlugins.Click += OnBrowsePlugins;
            _browseSaves.Click += OnBrowseSaves;
        }

        private TextBox AddRow(string labelText, string helperText, int labelY, int boxY, out RoundedButton browse)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = labelText;
            label.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            label.ForeColor = Theme.Text;
            label.BackColor = Theme.Bg;
            label.SetBounds(27, labelY, 500, 20);
            Controls.Add(label);

            Label helper = new Label();
            helper.AutoSize = false;
            helper.Text = helperText;
            helper.Font = Theme.RowSmall;
            helper.ForeColor = Theme.Muted;
            helper.BackColor = Theme.Bg;
            helper.SetBounds(27, labelY + 18, 686, 18);
            Controls.Add(helper);

            TextBox box = new TextBox();
            box.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Color.White;
            box.ForeColor = Theme.Text;
            box.SetBounds(26, boxY, 574, 26);
            Controls.Add(box);

            browse = new RoundedButton();
            browse.Kind = ButtonKind.Secondary;
            browse.Text = "Browse...";
            browse.Font = Theme.ButtonSecondary;
            browse.BackColor = Theme.Bg;
            browse.SetBounds(612, boxY - 2, 102, 34);
            Controls.Add(browse);
            return box;
        }

        private void OnBrowseGame(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Choose the Skyrim Special Edition game folder (the one that contains Data).";
                dlg.ShowNewFolderButton = false;
                if (Directory.Exists(_gameBox.Text.Trim())) dlg.SelectedPath = _gameBox.Text.Trim();
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _gameBox.Text = PathFinder.NormalizeGameFolder(dlg.SelectedPath);
                }
            }
        }

        private void OnBrowsePlugins(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Choose Plugins.txt";
                dlg.Filter = "Plugins.txt (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.CheckFileExists = true;
                string current = _pluginsBox.Text.Trim().Trim('"');
                try
                {
                    if (File.Exists(current))
                    {
                        dlg.InitialDirectory = Path.GetDirectoryName(current);
                        dlg.FileName = Path.GetFileName(current);
                    }
                }
                catch
                {
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _pluginsBox.Text = dlg.FileName;
                }
            }
        }

        private void OnBrowseSaves(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Choose the Skyrim Special Edition Saves folder.";
                dlg.ShowNewFolderButton = false;
                if (Directory.Exists(_savesBox.Text.Trim())) dlg.SelectedPath = _savesBox.Text.Trim();
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _savesBox.Text = dlg.SelectedPath;
                }
            }
        }

        private void OnAutoClick(object sender, EventArgs e)
        {
            AppPaths p = PathFinder.AutoDetect();
            _gameBox.Text = p.GameFolder ?? "";
            _pluginsBox.Text = p.PluginsTxt ?? "";
            _savesBox.Text = p.SavesFolder ?? "";
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string game = PathFinder.NormalizeGameFolder((_gameBox.Text ?? "").Trim().Trim('"'));
            string plugins = (_pluginsBox.Text ?? "").Trim().Trim('"');
            string saves = (_savesBox.Text ?? "").Trim().Trim('"');
            if (game.Length == 0 || plugins.Length == 0 || saves.Length == 0)
            {
                MessageBox.Show(this,
                    "Please choose all three paths, or click Use automatic paths.",
                    "Skyrim Mod Check", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AppPaths chosen = new AppPaths();
            chosen.GameFolder = game;
            chosen.PluginsTxt = plugins;
            chosen.SavesFolder = saves;
            ResultPaths = chosen;

            AppPaths auto = PathFinder.AutoDetect();
            bool sameAsAuto =
                string.Equals(game, auto.GameFolder ?? "", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(plugins, auto.PluginsTxt ?? "", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(saves, auto.SavesFolder ?? "", StringComparison.OrdinalIgnoreCase);
            if (sameAsAuto) PathFinder.ClearSettings();
            else PathFinder.SaveSettings(chosen);

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
