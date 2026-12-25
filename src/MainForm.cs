using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SkyrimModCheck
{
    public class MainForm : Form, IMessageFilter
    {
        private AppPaths _paths;
        private readonly bool _renderMode;
        private CheckResult _result;
        private bool _busy;
        private bool _filterAdded;

        private HeaderPanel _header;
        private CommandBar _commandBar;
        private BufferedPanel _contentHost;
        private BufferedPanel _body;
        private ChatPanel _chatPanel;
        private RoundedButton _checkBtn;
        private RoundedButton _foldersBtn;
        private RoundedButton _reportBtn;
        private RoundedButton _buffyBtn;
        private Label _lastChecked;
        private readonly List<CardBase> _cards = new List<CardBase>();

        private const int WmMouseWheel = 0x020A;

        public MainForm(AppPaths paths, bool renderMode)
        {
            _paths = paths == null ? new AppPaths() : paths.Clone();
            _renderMode = renderMode;

            Text = "Skyrim Mod Check";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.BoxBody;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            Icon = AppIcon.Create();

            if (_renderMode)
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                ClientSize = new Size(1180, 900);
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
                ClientSize = new Size(1180, 900);
                MinimumSize = new Size(1010, 720);
                ShowInTaskbar = true;
                Shown += delegate
                {
                    RunCheckAsync();
                };
                FormClosed += delegate
                {
                    RemoveFilter();
                };
            }

            BuildLayout();
        }

        protected override bool ShowWithoutActivation
        {
            get { return _renderMode; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (_renderMode)
                {
                    cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                }
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!_renderMode && !_filterAdded)
            {
                Application.AddMessageFilter(this);
                _filterAdded = true;
            }
        }

        private void RemoveFilter()
        {
            if (_filterAdded)
            {
                Application.RemoveMessageFilter(this);
                _filterAdded = false;
            }
        }

        private void BuildLayout()
        {
            _header = new HeaderPanel();

            _commandBar = new CommandBar();
            _checkBtn = new RoundedButton();
            _checkBtn.Kind = ButtonKind.Primary;
            _checkBtn.Text = "Check my mods";
            _checkBtn.Font = Theme.ButtonPrimary;
            _checkBtn.BackColor = Theme.CommandBg;
            _checkBtn.Click += delegate { RunCheckAsync(); };

            _foldersBtn = new RoundedButton();
            _foldersBtn.Kind = ButtonKind.Secondary;
            _foldersBtn.Text = "Folders...";
            _foldersBtn.Font = Theme.ButtonSecondary;
            _foldersBtn.BackColor = Theme.CommandBg;
            _foldersBtn.Click += OnFoldersClick;

            _reportBtn = new RoundedButton();
            _reportBtn.Kind = ButtonKind.Secondary;
            _reportBtn.Text = "Save report";
            _reportBtn.Font = Theme.ButtonSecondary;
            _reportBtn.BackColor = Theme.CommandBg;
            _reportBtn.Enabled = false;
            _reportBtn.Click += OnReportClick;

            _buffyBtn = new RoundedButton();
            _buffyBtn.Kind = ButtonKind.Secondary;
            _buffyBtn.Text = "Buffy chat";
            _buffyBtn.Font = Theme.ButtonSecondary;
            _buffyBtn.BackColor = Theme.CommandBg;
            _buffyBtn.Enabled = false;
            _buffyBtn.Click += OnBuffyClick;

            _lastChecked = new Label();
            _lastChecked.AutoSize = false;
            _lastChecked.BackColor = Theme.CommandBg;
            _lastChecked.ForeColor = Theme.Muted;
            _lastChecked.Font = Theme.RowSmall;
            _lastChecked.TextAlign = ContentAlignment.MiddleRight;
            _lastChecked.Text = "";

            _commandBar.Controls.Add(_checkBtn);
            _commandBar.Controls.Add(_foldersBtn);
            _commandBar.Controls.Add(_reportBtn);
            _commandBar.Controls.Add(_buffyBtn);
            _commandBar.Controls.Add(_lastChecked);
            _commandBar.Resize += delegate { LayoutCommandBar(); };

            _contentHost = new BufferedPanel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Theme.Bg;

            _body = new BufferedPanel();
            _body.Dock = DockStyle.Fill;
            _body.AutoScroll = true;
            _body.BackColor = Theme.Bg;
            _body.Resize += delegate { LayoutCards(true); };

            _chatPanel = new ChatPanel();
            _chatPanel.CloseRequested += delegate { CloseChat(); };
            _chatPanel.ResultUpdated += OnChatResultUpdated;

            _contentHost.Controls.Add(_body);
            _contentHost.Controls.Add(_chatPanel);
            Controls.Add(_contentHost);
            Controls.Add(_commandBar);
            Controls.Add(_header);

            LayoutCommandBar();
        }

        private void LayoutCommandBar()
        {
            if (_commandBar == null) return;
            _checkBtn.SetBounds(28, 14, 214, 48);
            _foldersBtn.SetBounds(254, 16, 112, 44);
            _reportBtn.SetBounds(376, 16, 128, 44);
            _buffyBtn.SetBounds(514, 16, 126, 44);
            int lw = 290;
            int x = Math.Max(654, _commandBar.Width - 28 - lw);
            int w = Math.Max(100, _commandBar.Width - 28 - x);
            _lastChecked.SetBounds(x, 16, w, 44);
        }

        private void AddCard(CardBase card)
        {
            card.FixRequested += OnFixRequested;
            _cards.Add(card);
            _body.Controls.Add(card);
        }

        private void OnFixRequested(object sender, ProblemEventArgs e)
        {
            if (e == null || e.Problem == null) return;
            OpenChat(e.Problem);
        }

        private void OnBuffyClick(object sender, EventArgs e)
        {
            if (_result == null || _busy) return;
            if (_chatPanel.Visible) return;
            OpenChat(null);
        }

        private void OpenChat(Problem problem)
        {
            if (_result == null) return;
            _body.Visible = false;
            _chatPanel.Visible = true;
            _chatPanel.BringToFront();
            _chatPanel.Start(_paths.Clone(), _result, problem);
        }

        private void CloseChat()
        {
            _chatPanel.Visible = false;
            _body.Visible = true;
            _body.BringToFront();
            _body.AutoScrollPosition = new Point(0, 0);
            LayoutCards(false);
            _body.Invalidate(true);
        }

        private void OnChatResultUpdated(object sender, ChatResultEventArgs e)
        {
            if (e == null || e.Result == null) return;
            _result = e.Result;
            _lastChecked.Text = "Last checked " + Util.FormatTime(_result.CheckedAt);
            _reportBtn.Enabled = true;
            _buffyBtn.Enabled = true;
            RebuildCards();
        }

        private void RebuildCards()
        {
            if (_body == null) return;
            _body.SuspendLayout();
            _body.AutoScrollPosition = new Point(0, 0);
            foreach (Control c in _cards)
            {
                _body.Controls.Remove(c);
                c.Dispose();
            }
            _cards.Clear();

            if (_busy || _result == null)
            {
                AddCard(new SummaryCard(null, _busy));
            }
            else
            {
                AddCard(new SummaryCard(_result, false));
                AddCard(new PluginsCard(_result));
                AddCard(new OrderCard(_result));
                SavesCard sc = new SavesCard(_result);
                sc.ToggleAllRequested += delegate { ToggleAllSaves(); };
                AddCard(sc);
                AddCard(new ModFilesCard(_result));
            }
            _body.ResumeLayout(false);
            _body.AutoScrollPosition = new Point(0, 0);
            LayoutCards(false);
        }

        private void LayoutCards(bool keepScroll)
        {
            if (_body == null || _cards.Count == 0) return;
            int savedY = 0;
            if (keepScroll) savedY = Math.Max(0, -_body.AutoScrollPosition.Y);
            _body.AutoScrollPosition = new Point(0, 0);

            int width = Math.Max(640, _body.ClientSize.Width - 52);
            int x = 26;
            int y = 22;
            foreach (CardBase c in _cards)
            {
                int h = c.ComputeHeight(width);
                c.SetBounds(x, y, width, h);
                c.Visible = true;
                y += h + 14;
            }
            int total = y + 10;
            _body.AutoScrollMinSize = new Size(0, total);
            if (keepScroll)
            {
                int max = Math.Max(0, total - _body.ClientSize.Height);
                if (savedY > max) savedY = max;
                _body.AutoScrollPosition = new Point(0, savedY);
            }
            _body.Invalidate(true);
        }

        private void ToggleAllSaves()
        {
            SavesCard sc = null;
            foreach (CardBase c in _cards)
            {
                if (c is SavesCard) { sc = (SavesCard)c; break; }
            }
            if (sc != null) sc.ToggleAll();
            LayoutCards(true);
        }

        private void SetCheckingState()
        {
            _checkBtn.Text = "Checking...";
            _checkBtn.Enabled = false;
            _foldersBtn.Enabled = false;
            _reportBtn.Enabled = false;
            _buffyBtn.Enabled = false;
            _lastChecked.Text = "";
        }

        private void SetReadyState()
        {
            _checkBtn.Text = "Check my mods";
            _checkBtn.Enabled = true;
            _foldersBtn.Enabled = true;
            _reportBtn.Enabled = _result != null;
            _buffyBtn.Enabled = _result != null;
            _lastChecked.Text = _result == null ? "" : "Last checked " + Util.FormatTime(_result.CheckedAt);
        }

        private async void RunCheckAsync()
        {
            if (_busy) return;
            _busy = true;
            _result = null;
            SetCheckingState();
            RebuildCards();

            CheckResult res = null;
            string error = null;
            try
            {
                AppPaths copy = _paths.Clone();
                res = await Task.Run(delegate { return Checker.Run(copy, FixEngine.LoadSkipped()); });
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            _result = res;
            _busy = false;
            SetReadyState();
            RebuildCards();
            if (error != null)
            {
                MessageBox.Show(this,
                    "The check could not finish:\n\n" + error + "\n\nNo files were changed.",
                    "Skyrim Mod Check", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnFoldersClick(object sender, EventArgs e)
        {
            if (_busy) return;
            using (FoldersForm f = new FoldersForm(_paths))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    _paths = f.ResultPaths.Clone();
                    RunCheckAsync();
                }
            }
        }

        private void OnReportClick(object sender, EventArgs e)
        {
            if (_result == null) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save your Skyrim mod report";
                dlg.Filter = "Text file (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.DefaultExt = "txt";
                dlg.AddExtension = true;
                dlg.OverwritePrompt = true;
                dlg.FileName = "Skyrim Mod Check Report - " + DateTime.Now.ToString("yyyy-MM-dd") + ".txt";
                try
                {
                    string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    if (!string.IsNullOrEmpty(docs) && Directory.Exists(docs)) dlg.InitialDirectory = docs;
                }
                catch
                {
                }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string report = ReportBuilder.Build(_result);
                    File.WriteAllText(dlg.FileName, report, new UTF8Encoding(true));
                    MessageBox.Show(this,
                        "Report saved to:\n\n" + dlg.FileName + "\n\nSend this text file to Bear Bear if you want help.",
                        "Report saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this,
                        "Could not save the report:\n\n" + ex.Message,
                        "Skyrim Mod Check", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // ------------------------------------------------------------------
        // Scroll wheel support for the card area, even though cards do not take focus.
        // ------------------------------------------------------------------

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WmMouseWheel || _body == null || !_body.IsHandleCreated) return false;
            if (Form.ActiveForm != this) return false;
            try
            {
                if (_chatPanel != null && _chatPanel.Visible)
                {
                    Rectangle chatRect = _chatPanel.RectangleToScreen(_chatPanel.ClientRectangle);
                    if (!chatRect.Contains(Cursor.Position)) return false;
                    int wheelDelta = (short)(((long)m.WParam >> 16) & 0xFFFF);
                    _chatPanel.HandleWheel(wheelDelta);
                    return true;
                }
                Rectangle screenRect = _body.RectangleToScreen(_body.ClientRectangle);
                if (!screenRect.Contains(Cursor.Position)) return false;
                int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
                int cur = Math.Max(0, -_body.AutoScrollPosition.Y);
                int max = Math.Max(0, _body.AutoScrollMinSize.Height - _body.ClientSize.Height);
                if (max <= 0) return false;
                int next = cur - delta;
                if (next < 0) next = 0;
                if (next > max) next = max;
                _body.AutoScrollPosition = new Point(0, next);
                return true;
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------
        // Render helpers used for README screenshots. They do not change files.
        // ------------------------------------------------------------------

        public void RunCheckSyncForRender()
        {
            _busy = true;
            _result = null;
            SetCheckingState();
            RebuildCards();
            _result = Checker.Run(_paths.Clone(), FixEngine.LoadSkipped());
            _busy = false;
            SetReadyState();
            RebuildCards();
            Application.DoEvents();
        }

        public void OpenChatForRender(int problemNumber)
        {
            if (_result == null) return;
            Problem target = null;
            foreach (Problem p in _result.Problems)
            {
                if (p.Number == problemNumber) { target = p; break; }
            }
            if (target == null && problemNumber > 0 && _result.Problems.Count >= problemNumber)
            {
                target = _result.Problems[problemNumber - 1];
            }
            OpenChat(target);
            Application.DoEvents();
        }

        public void OpenBuffyForRender()
        {
            OpenChat(null);
            Application.DoEvents();
        }

        public void AnswerChatForRender(string optionId)
        {
            if (_chatPanel == null || !_chatPanel.Visible) return;
            _chatPanel.DebugChoose(optionId);
            Application.DoEvents();
        }

        public void TypeChatForRender(string text)
        {
            if (_chatPanel == null || !_chatPanel.Visible) return;
            _chatPanel.DebugType(text);
            Application.DoEvents();
        }

        public void ScrollToSection(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            string k = key.ToLowerInvariant();
            CardBase target = null;
            if (k == "overview" || k == "summary")
            {
                target = _cards.Count > 0 ? _cards[0] : null;
            }
            else if (k == "plugins")
            {
                target = FindCard(typeof(PluginsCard));
            }
            else if (k == "order" || k == "creations")
            {
                target = FindCard(typeof(OrderCard));
            }
            else if (k == "saves")
            {
                target = FindCard(typeof(SavesCard));
            }
            else if (k == "modfiles" || k == "files")
            {
                target = FindCard(typeof(ModFilesCard));
            }
            if (target == null) return;
            _body.AutoScrollPosition = new Point(0, Math.Max(0, target.Top - 16));
            _body.PerformLayout();
            Application.DoEvents();
        }

        public void ToggleAllSavesForRender()
        {
            ToggleAllSaves();
            Application.DoEvents();
        }

        public void IsolateSectionForRender(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            string k = key.ToLowerInvariant();
            Type t = null;
            if (k == "plugins") t = typeof(PluginsCard);
            else if (k == "order" || k == "creations") t = typeof(OrderCard);
            else if (k == "saves") t = typeof(SavesCard);
            else if (k == "modfiles" || k == "files") t = typeof(ModFilesCard);
            else if (k == "overview" || k == "summary") t = typeof(SummaryCard);
            if (t == null) return;
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                if (_cards[i].GetType() == t) continue;
                _body.Controls.Remove(_cards[i]);
                _cards[i].Dispose();
                _cards.RemoveAt(i);
            }
            _body.AutoScrollPosition = new Point(0, 0);
            LayoutCards(false);
            Application.DoEvents();
        }

        private CardBase FindCard(Type t)
        {
            foreach (CardBase c in _cards)
            {
                if (c.GetType() == t) return c;
            }
            return null;
        }
    }
}
