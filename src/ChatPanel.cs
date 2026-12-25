using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace SkyrimModCheck
{
    public class ChatResultEventArgs : EventArgs
    {
        public CheckResult Result { get; set; }
    }

    /// <summary>
    /// Painted conversation area for Buffy chat. Messages wrap inside soft bubbles.
    /// </summary>
    public class ChatCanvas : Control
    {
        private class BubbleLayout
        {
            public ChatMessage Message;
            public Rectangle Bubble;
            public Rectangle TextRect;
            public Rectangle RoleRect;
            public bool HasAvatar;
        }

        private readonly List<ChatMessage> _messages = new List<ChatMessage>();
        private readonly List<BubbleLayout> _layouts = new List<BubbleLayout>();
        private int _canvasWidth = 700;

        public ChatCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            TabStop = false;
        }

        public void SetMessages(List<ChatMessage> messages)
        {
            _messages.Clear();
            if (messages != null) _messages.AddRange(messages);
            RebuildLayout();
        }

        public void SetCanvasWidth(int width)
        {
            int w = Math.Max(320, width);
            if (_canvasWidth == w)
            {
                RebuildLayout();
                return;
            }
            _canvasWidth = w;
            RebuildLayout();
        }

        private static string Normalize(string text)
        {
            return (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        }

        private static int MeasureMultiline(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string[] lines = Normalize(text).Split('\n');
            int total = 0;
            foreach (string line in lines)
            {
                if (line.Length == 0) total += 8;
                else total += Draw.Measure(line, font, width) + 2;
            }
            if (total > 2) total -= 2;
            return total;
        }

        private static int MeasureWidestLine(string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string[] lines = Normalize(text).Split('\n');
            int max = 0;
            foreach (string line in lines)
            {
                if (line.Length == 0) continue;
                int w = Draw.MeasureSingle(line, font);
                if (w > max) max = w;
            }
            return max;
        }

        private static int DrawMultiline(Graphics g, string text, Font font, Color color, int x, int y, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string[] lines = Normalize(text).Split('\n');
            int cy = y;
            foreach (string line in lines)
            {
                if (line.Length == 0)
                {
                    cy += 8;
                    continue;
                }
                int lh = Draw.Measure(line, font, width);
                Draw.Text(g, line, font, color, x, cy, width, lh + 2);
                cy += lh + 2;
            }
            return cy - y;
        }

        private static Font MessageFont(string role)
        {
            if (role == "success") return Theme.ChatBubbleBold;
            if (role == "system") return Theme.RowSmall;
            return Theme.ChatBubble;
        }

        private static string RoleLabel(ChatMessage m)
        {
            string t = m.Time.ToString("h:mm tt");
            if (m.Role == "user") return "YOU  \u00b7  " + t;
            if (m.Role == "system") return "LOGGED  \u00b7  " + t;
            if (m.Role == "danger") return "BUFFY  \u00b7  RISK  \u00b7  " + t;
            if (m.Role == "success") return "BUFFY  \u00b7  DONE  \u00b7  " + t;
            return "BUFFY  \u00b7  " + t;
        }

        private void RebuildLayout()
        {
            _layouts.Clear();
            int y = 0;
            const int roleH = 14;
            foreach (ChatMessage m in _messages)
            {
                BubbleLayout b = new BubbleLayout();
                b.Message = m;
                bool user = m.Role == "user";
                bool system = m.Role == "system";
                b.HasAvatar = !user && !system;
                Font font = MessageFont(m.Role);

                int repX = user ? _canvasWidth - 110 : (system ? 40 : 40);
                b.RoleRect = new Rectangle(repX, y, user ? 110 : 420, roleH);
                if (user) b.RoleRect = new Rectangle(_canvasWidth - 150, y, 150, roleH);

                int textPad = 14;
                int maxBubble;
                if (system) maxBubble = Math.Max(300, _canvasWidth - 80);
                else if (user) maxBubble = Math.Max(240, Math.Min(560, _canvasWidth - 102));
                else maxBubble = Math.Max(260, Math.Min(700, _canvasWidth - 88));

                int natural = MeasureWidestLine(m.Text, font) + textPad * 2 + 4;
                int bubbleW;
                if (system) bubbleW = maxBubble;
                else bubbleW = Math.Max(190, Math.Min(maxBubble, natural));

                int bubbleX;
                if (user) bubbleX = _canvasWidth - 40 - bubbleW;
                else if (system) bubbleX = 40;
                else bubbleX = 40;

                int bubbleY = y + roleH + 3;
                int textW = bubbleW - textPad * 2;
                int textH = MeasureMultiline(m.Text, font, textW);
                int bubbleH = Math.Max(32, textH + 18);

                b.Bubble = new Rectangle(bubbleX, bubbleY, bubbleW, bubbleH);
                b.TextRect = new Rectangle(bubbleX + textPad, bubbleY + 9, textW, textH);
                _layouts.Add(b);
                y = bubbleY + bubbleH + 10;
            }
            int total = Math.Max(0, y + 4);
            if (Width != _canvasWidth) Width = _canvasWidth;
            if (Height != total) Height = total;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            foreach (BubbleLayout b in _layouts)
            {
                ChatMessage m = b.Message;
                bool user = m.Role == "user";
                bool system = m.Role == "system";

                // Role and time
                TextFormatFlags roleFlags = user ? (TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix) : Draw.SingleLeftNoEllipsis;
                Color roleColor = m.Role == "success" ? Theme.GreenText : Theme.Muted;
                Draw.Single(g, RoleLabel(m), Theme.ChatRole, roleColor, b.RoleRect, roleFlags);

                // Avatar
                if (b.HasAvatar)
                {
                    int ay = b.Bubble.Y + 1;
                    if (m.Role == "success")
                    {
                        Draw.GlyphCircle(g, 2, ay, 30, Theme.Green, "\u2713", Color.White);
                    }
                    else
                    {
                        using (SolidBrush sb = new SolidBrush(Theme.GoldSoft))
                        {
                            g.FillEllipse(sb, 2, ay, 30, 30);
                        }
                        using (Pen p = new Pen(Color.FromArgb(228, 196, 128), 1f))
                        {
                            g.DrawEllipse(p, 2, ay, 29, 29);
                        }
                        Draw.BrandShield(g, 8f, ay + 6f, 18f, false);
                    }
                }
                else if (user)
                {
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(221, 228, 235)))
                    {
                        g.FillEllipse(sb, _canvasWidth - 32, b.Bubble.Y + 1, 30, 30);
                    }
                    Draw.Single(g, "Y", Theme.ChatRole, Theme.TextSoft, new Rectangle(_canvasWidth - 32, b.Bubble.Y, 30, 30), Draw.Center);
                }

                // Bubble
                Color fill, border, textColor;
                if (user)
                {
                    fill = Color.FromArgb(31, 46, 62);
                    border = Color.FromArgb(25, 38, 52);
                    textColor = Color.White;
                }
                else if (m.Role == "danger")
                {
                    fill = Theme.AmberBg;
                    border = Theme.AmberBorder;
                    textColor = Theme.AmberText;
                }
                else if (m.Role == "success")
                {
                    fill = Theme.GreenBg;
                    border = Theme.GreenBorder;
                    textColor = Theme.GreenText;
                }
                else if (system)
                {
                    fill = Color.FromArgb(242, 239, 233);
                    border = Theme.Hairline;
                    textColor = Theme.TextSoft;
                }
                else
                {
                    fill = Color.White;
                    border = Theme.CardBorder;
                    textColor = Theme.Text;
                }
                Theme.FillRound(g, b.Bubble, 14, fill);
                Theme.StrokeRound(g, new Rectangle(b.Bubble.X, b.Bubble.Y, b.Bubble.Width - 1, b.Bubble.Height - 1), 14, border, 1f);
                if (system)
                {
                    DrawMultiline(g, m.Text, Theme.RowSmall, textColor, b.TextRect.X, b.TextRect.Y, b.TextRect.Width);
                }
                else
                {
                    DrawMultiline(g, m.Text, MessageFont(m.Role), textColor, b.TextRect.X, b.TextRect.Y, b.TextRect.Width);
                }
            }
        }
    }

    /// <summary>
    /// The Buffy chat panel shown above the check results.
    /// </summary>
    public class ChatPanel : Panel
    {
        private BuffyBrain _brain;
        private Panel _header;
        private BufferedPanel _scroll;
        private ChatCanvas _canvas;
        private Panel _footer;
        private TextBox _input;
        private RoundedButton _sendBtn;
        private RoundedButton _logBtn;
        private RoundedButton _backupBtn;
        private RoundedButton _backBtn;
        private RoundedButton _stopBtn;
        private int _headerLeft;
        private VScrollBar _vbar;
        private int _scrollY;
        private readonly List<RoundedButton> _optionBtns = new List<RoundedButton>();

        public event EventHandler CloseRequested;
        public event EventHandler<ChatResultEventArgs> ResultUpdated;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, string lParam);
        private const int EmSetCueBanner = 0x1501;

        public ChatPanel()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Visible = false;
            DoubleBuffered = true;

            _header = new Panel();
            _header.Dock = DockStyle.Top;
            _header.Height = 88;
            _header.BackColor = Color.White;
            _header.Paint += PaintHeader;

            _backBtn = new RoundedButton();
            _backBtn.Kind = ButtonKind.Secondary;
            _backBtn.Text = "\u2190  Back to results";
            _backBtn.Font = Theme.ButtonSecondary;
            _backBtn.BackColor = Color.White;
            _backBtn.Click += delegate { RaiseClose(); };

            _logBtn = new RoundedButton();
            _logBtn.Kind = ButtonKind.Secondary;
            _logBtn.Text = "Activity log";
            _logBtn.Font = Theme.ButtonSecondary;
            _logBtn.BackColor = Color.White;
            _logBtn.Click += delegate { OpenLog(); };

            _backupBtn = new RoundedButton();
            _backupBtn.Kind = ButtonKind.Secondary;
            _backupBtn.Text = "Back up now";
            _backupBtn.Font = Theme.ButtonSecondary;
            _backupBtn.BackColor = Color.White;
            _backupBtn.Click += delegate
            {
                if (_brain == null) return;
                _brain.RequestBackupNow();
                RefreshChat();
            };

            _stopBtn = new RoundedButton();
            _stopBtn.Kind = ButtonKind.Danger;
            _stopBtn.Text = "Stop  (Ctrl+Alt+X)";
            _stopBtn.Font = Theme.ButtonSecondary;
            _stopBtn.BackColor = Color.White;
            _stopBtn.Visible = false;
            _stopBtn.Click += delegate
            {
                GameUi.RequestAbort("the Stop button");
            };

            _header.Controls.Add(_backBtn);
            _header.Controls.Add(_logBtn);
            _header.Controls.Add(_backupBtn);
            _header.Controls.Add(_stopBtn);

            _scroll = new BufferedPanel();
            _scroll.Dock = DockStyle.Fill;
            _scroll.AutoScroll = false;
            _scroll.BackColor = Theme.Bg;
            _scroll.Resize += delegate { LayoutConversation(); };

            _canvas = new ChatCanvas();
            _canvas.Location = new Point(24, 16);
            _canvas.Size = new Size(700, 100);
            _scroll.Controls.Add(_canvas);

            _vbar = new VScrollBar();
            _vbar.Visible = false;
            _vbar.TabStop = false;
            _vbar.Width = 14;
            _vbar.Scroll += delegate
            {
                _scrollY = _vbar.Value;
                ApplyScroll();
            };
            _scroll.Controls.Add(_vbar);

            _footer = new Panel();
            _footer.Dock = DockStyle.Bottom;
            _footer.BackColor = Color.White;
            _footer.Height = 66;
            _footer.Paint += delegate(object s, PaintEventArgs e) { Draw.Hairline(e.Graphics, 0, 0, _footer.Width, Theme.CardBorder); };

            _input = new TextBox();
            _input.Font = Theme.ChatInput;
            _input.BorderStyle = BorderStyle.FixedSingle;
            _input.BackColor = Color.FromArgb(252, 251, 248);
            _input.ForeColor = Theme.Text;
            _input.AutoSize = false;
            _input.HandleCreated += delegate
            {
                try { SendMessage(_input.Handle, EmSetCueBanner, 1, "Type yes or no, or type undo or backup..."); }
                catch { }
            };
            _input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SendTyped();
                }
            };

            _sendBtn = new RoundedButton();
            _sendBtn.Kind = ButtonKind.Secondary;
            _sendBtn.Text = "Send";
            _sendBtn.Font = Theme.ButtonSecondary;
            _sendBtn.BackColor = Color.White;
            _sendBtn.Click += delegate { SendTyped(); };

            _footer.Controls.Add(_input);
            _footer.Controls.Add(_sendBtn);

            Controls.Add(_scroll);
            Controls.Add(_footer);
            Controls.Add(_header);

            _header.Resize += delegate { LayoutHeaderButtons(); };
            Resize += delegate { LayoutHeaderButtons(); LayoutFooter(); LayoutConversation(); };
            LayoutHeaderButtons();
        }

        public BuffyBrain Brain { get { return _brain; } }

        public void Start(AppPaths paths, CheckResult result, Problem problem)
        {
            if (_brain != null)
            {
                _brain.ResultChanged -= OnBrainResultChanged;
                _brain.Updated -= OnBrainUpdated;
            }
            _brain = new BuffyBrain(paths, result, problem);
            _brain.ResultChanged += OnBrainResultChanged;
            _brain.Updated += OnBrainUpdated;
            _input.Text = "";
            RefreshChat();
        }

        // Light refresh while game input runs: updates messages and the Stop button without disposing the clicked button.
        private void OnBrainUpdated(object sender, EventArgs e)
        {
            if (_brain == null) return;
            SyncHeaderState();
            _canvas.SetMessages(_brain.Messages);
            LayoutConversation();
            ScrollToBottom();
            _header.Invalidate(true);
            _canvas.Invalidate();
        }

        private void SyncHeaderState()
        {
            if (_brain == null) return;
            bool ui = _brain.UiActive;
            _stopBtn.Visible = ui;
            _backBtn.Enabled = !ui;
            _logBtn.Enabled = !ui;
            _backupBtn.Enabled = !ui;
            _input.Enabled = !ui;
            _sendBtn.Enabled = !ui;
            foreach (RoundedButton b in _optionBtns) b.Visible = !ui;
            LayoutHeaderButtons();
        }

        private void OnBrainResultChanged(object sender, EventArgs e)
        {
            EventHandler<ChatResultEventArgs> h = ResultUpdated;
            if (h != null)
            {
                ChatResultEventArgs args = new ChatResultEventArgs();
                args.Result = _brain.Result;
                h(this, args);
            }
        }

        private void RaiseClose()
        {
            EventHandler h = CloseRequested;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            Draw.Hairline(g, 0, _header.Height - 1, _header.Width, Theme.CardBorder);

            int textW = Math.Max(180, _headerLeft - 18 - 86);
            using (SolidBrush sb = new SolidBrush(Theme.GoldSoft))
            {
                g.FillEllipse(sb, 24, 21, 46, 46);
            }
            using (Pen p = new Pen(Color.FromArgb(228, 196, 128), 1f))
            {
                g.DrawEllipse(p, 24, 21, 45, 45);
            }
            Draw.BrandShield(g, 36f, 31f, 23f, true);
            Draw.Single(g, "Buffy", Theme.ChatTitle, Theme.Text, new Rectangle(86, 16, textW, 34), Draw.SingleLeftNoEllipsis);
            Draw.Single(g, "Your fix helper  \u00b7  I explain, ask one yes, back up, then fix", Theme.ChatSub, Theme.Muted, new Rectangle(87, 50, textW, 20), Draw.SingleLeftNoEllipsis);
        }

        private void LayoutHeaderButtons()
        {
            if (_header == null || _backBtn == null) return;
            int h = 38;
            int y = (_header.Height - h) / 2;
            int gap = 10;
            int backW = 158;
            _backBtn.SetBounds(_header.Width - 24 - backW, y, backW, h);
            int logW = 118;
            _logBtn.SetBounds(_backBtn.Left - gap - logW, y, logW, h);
            int backupW = 126;
            _backupBtn.SetBounds(_logBtn.Left - gap - backupW, y, backupW, h);
            int left = _backupBtn.Left;
            if (_stopBtn != null && _stopBtn.Visible)
            {
                int stopW = Math.Max(170, Draw.MeasureSingle(_stopBtn.Text, Theme.ButtonSecondary) + 40);
                _stopBtn.SetBounds(_backupBtn.Left - gap - stopW, y, stopW, h);
                _stopBtn.BringToFront();
                left = _stopBtn.Left;
            }
            _headerLeft = left;
        }

        private void RefreshChat()
        {
            if (_brain == null) return;
            _canvas.SetMessages(_brain.Messages);
            RebuildOptionButtons();
            LayoutFooter();
            LayoutConversation();
            ScrollToBottom();
            SyncHeaderState();
            LayoutHeaderButtons();
            _footer.Invalidate(true);
            _header.Invalidate(true);
            Invalidate(true);
        }

        private void RebuildOptionButtons()
        {
            foreach (RoundedButton b in _optionBtns)
            {
                _footer.Controls.Remove(b);
                b.Dispose();
            }
            _optionBtns.Clear();
            if (_brain == null) return;

            foreach (ChatOption o in _brain.Options)
            {
                RoundedButton b = new RoundedButton();
                b.Kind = o.Primary ? ButtonKind.Primary : ButtonKind.Secondary;
                b.Text = o.Label;
                b.Font = Theme.ButtonSecondary;
                b.BackColor = Color.White;
                b.Tag = o.Id;
                b.Width = Math.Max(o.Primary ? 136 : 112, Draw.MeasureSingle(o.Label, Theme.ButtonSecondary) + 44);
                b.Height = 40;
                b.Click += OnOptionClick;
                _footer.Controls.Add(b);
                _optionBtns.Add(b);
            }
            if (_brain.ShowUndoShortcut)
            {
                RoundedButton u = new RoundedButton();
                u.Kind = ButtonKind.Secondary;
                u.Text = "Undo last fix";
                u.Font = Theme.ButtonSecondary;
                u.BackColor = Color.White;
                u.Tag = "undo";
                u.Width = Math.Max(120, Draw.MeasureSingle(u.Text, Theme.ButtonSecondary) + 44);
                u.Height = 40;
                u.Click += OnOptionClick;
                _footer.Controls.Add(u);
                _optionBtns.Add(u);
            }
        }

        private void OnOptionClick(object sender, EventArgs e)
        {
            RoundedButton b = sender as RoundedButton;
            if (b == null || _brain == null) return;
            string id = b.Tag as string;
            if (id == "close")
            {
                RaiseClose();
                return;
            }
            if (id == "undo")
            {
                _brain.RequestUndo();
                RefreshChat();
                return;
            }
            _brain.Choose(id);
            RefreshChat();
        }

        private void SendTyped()
        {
            if (_brain == null) return;
            string text = _input.Text;
            if (text == null || text.Trim().Length == 0) return;
            _input.Text = "";
            _brain.HandleText(text);
            RefreshChat();
        }

        private void LayoutFooter()
        {
            if (_footer == null) return;
            int padX = 24;
            int w = Math.Max(400, ClientSize.Width);
            int btnH = 40;
            int rowY = 14;
            int gap = 10;
            int x = padX;
            int row = 0;
            int avail = w - padX * 2;
            foreach (RoundedButton b in _optionBtns)
            {
                int bw = Math.Max(100, b.Width);
                if (x > padX && x + bw > padX + avail)
                {
                    row++;
                    x = padX;
                }
                b.SetBounds(x, rowY + row * (btnH + 10), bw, btnH);
                x += bw + gap;
            }
            int inputY;
            if (_optionBtns.Count == 0)
            {
                inputY = 14;
            }
            else
            {
                inputY = rowY + (row + 1) * (btnH + 10) + 2;
            }
            int sendW = 88;
            int inputX = padX;
            int inputW = Math.Max(160, w - padX * 2 - sendW - 10);
            _input.SetBounds(inputX, inputY + 4, inputW, 28);
            _sendBtn.SetBounds(w - padX - sendW, inputY, sendW, 36);
            int newH = inputY + 36 + 14;
            if (_footer.Height != newH) _footer.Height = newH;
        }

        private void ApplyScroll()
        {
            if (_canvas == null) return;
            _canvas.Location = new Point(24, 16 - _scrollY);
            _canvas.Invalidate();
        }

        private void LayoutConversation()
        {
            if (_scroll == null || _canvas == null) return;
            int viewW = _scroll.ClientSize.Width;
            int viewH = _scroll.ClientSize.Height;
            int baseW = Math.Max(360, viewW - 48);
            bool needBar = false;
            _vbar.Visible = false;
            _canvas.SetCanvasWidth(baseW);
            needBar = _canvas.Height + 32 > viewH;
            if (needBar)
            {
                _vbar.Visible = true;
                _canvas.SetCanvasWidth(Math.Max(360, viewW - 48 - 22));
                needBar = _canvas.Height + 32 > viewH;
                _vbar.Visible = needBar;
            }
            int contentH = _canvas.Height + 32;
            int maxScroll = Math.Max(0, contentH - viewH);
            if (_scrollY < 0) _scrollY = 0;
            if (_scrollY > maxScroll) _scrollY = maxScroll;
            _vbar.Minimum = 0;
            _vbar.LargeChange = Math.Max(1, viewH);
            _vbar.SmallChange = 40;
            _vbar.Maximum = Math.Max(0, contentH - 1);
            int barValue = Math.Min(_scrollY, Math.Max(0, contentH - viewH));
            if (_vbar.Value != barValue) _vbar.Value = barValue;
            _vbar.SetBounds(Math.Max(0, viewW - 16), 8, 14, Math.Max(24, viewH - 16));
            ApplyScroll();
        }

        private void ScrollToBottom()
        {
            if (_scroll == null || _canvas == null) return;
            int max = Math.Max(0, _canvas.Height + 32 - _scroll.ClientSize.Height);
            _scrollY = max;
            if (_vbar.Visible)
            {
                int v = Math.Min(_scrollY, Math.Max(0, _vbar.Maximum - _vbar.LargeChange + 1));
                if (_vbar.Value != v) _vbar.Value = v;
            }
            ApplyScroll();
        }

        public bool HandleWheel(int delta)
        {
            if (_scroll == null || _canvas == null) return false;
            int cur = _scrollY;
            int max = Math.Max(0, _canvas.Height + 32 - _scroll.ClientSize.Height);
            if (max <= 0) return false;
            int next = cur - delta;
            if (next < 0) next = 0;
            if (next > max) next = max;
            if (next != cur)
            {
                _scrollY = next;
                if (_vbar.Visible)
                {
                    int v = Math.Min(_scrollY, Math.Max(0, _vbar.Maximum - _vbar.LargeChange + 1));
                    if (_vbar.Value != v) _vbar.Value = v;
                }
                ApplyScroll();
            }
            return true;
        }

        public void OpenLog()
        {
            using (LogForm f = new LogForm(FixEngine.LogPath))
            {
                f.ShowDialog(FindForm());
            }
        }

        // Render/test helper: choose a button by id without a mouse click.
        public void DebugChoose(string id)
        {
            if (_brain == null) return;
            string lower = (id ?? "").ToLowerInvariant();
            if (lower == "undo") _brain.RequestUndo();
            else if (lower == "backup") _brain.RequestBackupNow();
            else if (lower == "stop") GameUi.RequestAbort("the Stop button");
            else _brain.Choose(id);
            RefreshChat();
        }

        // Render/test helper: type a chat line without a keyboard.
        public void DebugType(string text)
        {
            if (_brain == null) return;
            _brain.HandleText(text);
            RefreshChat();
        }
    }

    /// <summary>
    /// A window that shows Buffy's activity log and lets the user save a copy.
    /// </summary>
    public class LogForm : Form
    {
        private readonly string _logPath;
        private readonly bool _noActivate;
        private TextBox _box;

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

        public LogForm(string logPath, bool noActivate = false)
        {
            _logPath = logPath ?? FixEngine.LogPath;
            _noActivate = noActivate;
            Text = "Buffy activity log - Skyrim Mod Check";
            Font = Theme.BoxBody;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(900, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Icon = AppIcon.Create();
            if (_noActivate) FormBorderStyle = FormBorderStyle.None;

            Label title = new Label();
            title.AutoSize = false;
            title.Text = "Buffy activity log";
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.SetBounds(26, 18, 500, 32);
            Controls.Add(title);

            Label sub = new Label();
            sub.AutoSize = false;
            sub.Text = "Every fix, backup, and undo is listed with what changed before and after, and where the backup went.";
            sub.Font = Theme.BoxBody;
            sub.ForeColor = Theme.TextSoft;
            sub.BackColor = Theme.Bg;
            sub.SetBounds(27, 50, 840, 22);
            Controls.Add(sub);

            _box = new TextBox();
            _box.Multiline = true;
            _box.ReadOnly = true;
            _box.ScrollBars = ScrollBars.Both;
            _box.WordWrap = false;
            _box.Font = new Font("Consolas", 9.5f, FontStyle.Regular);
            _box.BackColor = Color.White;
            _box.ForeColor = Theme.Text;
            _box.BorderStyle = BorderStyle.FixedSingle;
            _box.SetBounds(26, 82, 848, 470);
            string log = FixEngine.ReadLog();
            if (log.Trim().Length == 0)
            {
                _box.Text = "No actions yet.\r\n\r\nUse Fix with Buffy on a problem, or click Back up now in Buffy chat.\r\nEvery action will be listed here with its backup folder path.";
            }
            else
            {
                _box.Text = log.Replace("\r\n", "\n").Replace("\n", "\r\n");
                _box.Select(0, 0);
            }
            Controls.Add(_box);

            Label pathLabel = new Label();
            pathLabel.AutoSize = false;
            pathLabel.AutoEllipsis = true;
            pathLabel.Text = "Log file: " + _logPath;
            pathLabel.Font = Theme.RowSmall;
            pathLabel.ForeColor = Theme.Muted;
            pathLabel.BackColor = Theme.Bg;
            pathLabel.SetBounds(27, 564, 848, 22);
            Controls.Add(pathLabel);

            RoundedButton close = new RoundedButton();
            close.Kind = ButtonKind.Secondary;
            close.Text = "Close";
            close.Font = Theme.ButtonSecondary;
            close.BackColor = Theme.Bg;
            close.SetBounds(640, 592, 100, 42);
            close.DialogResult = DialogResult.Cancel;
            Controls.Add(close);

            RoundedButton save = new RoundedButton();
            save.Kind = ButtonKind.Primary;
            save.Text = "Save log...";
            save.Font = Theme.ButtonSecondary;
            save.BackColor = Theme.Bg;
            save.SetBounds(752, 592, 122, 42);
            save.Click += OnSaveClick;
            Controls.Add(save);

            CancelButton = close;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save Buffy activity log";
                dlg.Filter = "Text file (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.DefaultExt = "txt";
                dlg.AddExtension = true;
                dlg.OverwritePrompt = true;
                dlg.FileName = "Buffy activity log - " + DateTime.Now.ToString("yyyy-MM-dd HHmm") + ".txt";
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
                    File.WriteAllText(dlg.FileName, _box.Text.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(true));
                    MessageBox.Show(this, "Activity log saved to:\n\n" + dlg.FileName, "Log saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not save the log:\n\n" + ex.Message, "Skyrim Mod Check", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
