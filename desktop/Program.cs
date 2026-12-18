using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Artale.Desktop
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            using (var instance = new System.Threading.Mutex(true, "Artale.Arkarium.Desktop", out firstInstance))
            {
                if (!firstInstance) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainWindow());
            }
        }
    }

    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(19, 16, 23);
        public static readonly Color Panel = Color.FromArgb(38, 29, 41);
        public static readonly Color Text = Color.FromArgb(246, 235, 244);
        public static readonly Color Muted = Color.FromArgb(213, 190, 207);
        public static readonly Color Accent = Color.FromArgb(255, 183, 142);
        public static readonly Color[] SkillColors =
        {
            Color.FromArgb(202, 174, 255), Color.FromArgb(144, 177, 255),
            Color.FromArgb(235, 163, 248), Color.FromArgb(132, 216, 255),
            Color.FromArgb(245, 208, 134), Color.FromArgb(255, 163, 139)
        };

        public static GraphicsPath Rounded(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 0) return path;
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void ClipCorners(Control control, int radius)
        {
            if (control.ClientSize.Width <= 1 || control.ClientSize.Height <= 1) return;
            using (var path = Rounded(control.ClientRectangle, radius))
                control.Region = new Region(path);
        }

        public static Button Button(string text, Action click)
        {
            var button = new Button
            {
                Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlatStyle = FlatStyle.Flat, ForeColor = Text,
                BackColor = Panel, Margin = new Padding(0, 0, 8, 5), Padding = new Padding(8, 2, 8, 2)
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(98, 68, 87);
            button.Resize += (sender, args) => ClipCorners(button, 7);
            ClipCorners(button, 7);
            button.Click += (sender, args) => click();
            return button;
        }

        public static Label Label(string text, Color color) => new Label
        {
            Text = text, ForeColor = color, AutoSize = true, Margin = new Padding(0, 4, 8, 4)
        };

        public static Image LoadPortrait()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArkariumPortrait"))
            using (var image = Image.FromStream(stream))
                return new Bitmap(image);
        }

        public static Icon LoadIcon()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArkariumIcon"))
            using (var icon = new Icon(stream))
                return (Icon)icon.Clone();
        }
    }

    internal sealed class SkillCard : Button
    {
        private readonly Skill skill;
        private readonly bool compact;
        private readonly int index;
        private readonly Font titleFont;
        private readonly Font numberFont;
        private string previousLabel;

        public SkillCard(Skill skill, int index, bool compact, Action start)
        {
            this.skill = skill;
            this.index = index;
            this.compact = compact;
            titleFont = new Font("Microsoft JhengHei UI", compact ? 10 : 12, FontStyle.Bold);
            numberFont = new Font("Consolas", compact ? 21 : 32, FontStyle.Bold);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Dock = DockStyle.Fill;
            Margin = new Padding(4);
            Click += (sender, args) => start();
            RefreshState();
        }

        private string shortcut = "";
        private static readonly string[] Symbols = { "◎", "ϟ", "∿", "◇", "✦", "✸" };

        public void RefreshState(string key = null)
        {
            if (key != null) shortcut = key;
            string label = $"{skill.Name}，{skill.Remaining} 秒，{skill.Status}，{shortcut}";
            if (previousLabel == label) return;
            AccessibleName = previousLabel = label;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int inset = compact ? 10 : 15;
            int width = ClientSize.Width, height = ClientSize.Height;
            if (width < inset * 2 + 4 || height < 45) return;
            bool imminent = skill.Running && skill.Remaining <= 10;
            Color accent = imminent ? Theme.Accent : Theme.SkillColors[index];
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Background);
            var bounds = new Rectangle(1, 1, width - 3, height - 3);
            using (var outline = Theme.Rounded(bounds, compact ? 10 : 13))
            using (var fill = new LinearGradientBrush(bounds, Color.FromArgb(48, 36, 49), Theme.Panel, 32f))
            using (var border = new Pen(Focused || skill.Running ? accent : Color.FromArgb(79, 58, 77)))
            {
                g.FillPath(fill, outline);
                g.DrawPath(border, outline);
            }

            int titleStart = inset;
            if (!compact)
            {
                var badge = new Rectangle(inset, inset, 32, 30);
                using (var path = Theme.Rounded(badge, 7))
                using (var brush = new SolidBrush(Color.FromArgb(42, accent)))
                    g.FillPath(brush, path);
                TextRenderer.DrawText(g, Symbols[index], titleFont, badge, accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                titleStart += 40;
            }
            TextRenderer.DrawText(g, skill.Name, titleFont, new Rectangle(titleStart, inset + (compact ? 0 : 5), width - titleStart - inset, 24),
                Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            int badgeTop = compact ? 35 : 48;
            int keyboardWidth = Math.Min(width - 2 * inset, TextRenderer.MeasureText(shortcut, Font).Width + 12);
            var keyBounds = new Rectangle(width - inset - keyboardWidth, badgeTop, keyboardWidth, 21);
            using (var path = Theme.Rounded(keyBounds, 5))
            using (var brush = new SolidBrush(Color.FromArgb(24, 18, 29)))
                g.FillPath(brush, path);
            TextRenderer.DrawText(g, shortcut, Font, keyBounds, accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(g, skill.Remaining.ToString(), numberFont,
                new Point(inset, compact ? 30 : 44), imminent ? accent : Theme.Text, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, skill.Status, Font, new Point(inset, height - 26),
                imminent ? accent : Theme.Muted, TextFormatFlags.NoPadding);
            var track = new Rectangle(inset, height - 8, width - 2 * inset, 4);
            using (var path = Theme.Rounded(track, 2))
            using (var brush = new SolidBrush(Color.FromArgb(73, 56, 75)))
                g.FillPath(brush, path);
            track.Width = track.Width * skill.Remaining / skill.Duration;
            if (track.Width > 0)
            {
                using (var path = Theme.Rounded(track, 2))
                using (var brush = new SolidBrush(accent))
                    g.FillPath(brush, path);
            }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { titleFont.Dispose(); numberFont.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal class TimerWindow : Form
    {
        protected readonly TimerState State;
        private readonly MainWindow main;
        protected readonly SkillCard[] Cards;
        protected readonly Label Phase = Theme.Label("", Theme.Accent);
        private readonly Icon windowIcon = Theme.LoadIcon();

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr action, IntPtr parameter);

        protected TimerWindow(TimerState state, MainWindow main, bool compact)
        {
            State = state;
            this.main = main;
            Icon = windowIcon;
            FormBorderStyle = FormBorderStyle.None;
            Padding = new Padding(5);
            Resize += (sender, args) => Theme.ClipCorners(this, LogicalToDeviceUnits(compact ? 16 : 19));
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);
            StartPosition = FormStartPosition.CenterScreen;
            Cards = state.Skills.Select((skill, i) => new SkillCard(skill, i, compact,
                () => Controller.StartSkill(i))).ToArray();
        }

        private MainWindow Controller => main ?? (MainWindow)this;

        protected Control TitleBar(string title, bool canMinimize)
        {
            var bar = new Panel { Height = 42, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 4, 3), BackColor = Theme.Panel };
            bar.Resize += (sender, args) => Theme.ClipCorners(bar, 10);
            MouseEventHandler move = (sender, args) =>
            {
                if (args.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
            };
            bar.MouseDown += move;
            var brand = Theme.Label(title, Theme.Text);
            brand.Location = new Point(44, 10);
            brand.MouseDown += move;
            var icon = new PictureBox { Location = new Point(9, 7), Size = new Size(26, 26), SizeMode = PictureBoxSizeMode.Zoom };
            var image = windowIcon.ToBitmap();
            icon.Image = image;
            icon.Disposed += (sender, args) => image.Dispose();
            icon.MouseDown += move;
            bar.Controls.Add(brand);
            bar.Controls.Add(icon);

            var controls = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, Width = canMinimize ? 91 : 45, FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, Padding = new Padding(0, 4, 2, 0)
            };
            var close = Theme.Button("×", Close);
            close.AccessibleName = "關閉視窗";
            controls.Controls.Add(close);
            if (canMinimize)
            {
                var minimize = Theme.Button("−", () => WindowState = FormWindowState.Minimized);
                minimize.AccessibleName = "最小化";
                controls.Controls.Add(minimize);
            }
            bar.Controls.Add(controls);
            return bar;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width < 6 || ClientSize.Height < 6) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Theme.Rounded(new Rectangle(2, 2, ClientSize.Width - 4, ClientSize.Height - 4), 16))
            using (var pen = new Pen(Color.FromArgb(99, 63, 82)))
                e.Graphics.DrawPath(pen, path);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var styles = base.CreateParams;
                styles.Style |= 0x00040000 | 0x00020000 | 0x00080000;
                return styles;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0083)
            {
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
            if (message.Msg != 0x0084 || (int)message.Result != 1 || WindowState != FormWindowState.Normal) return;
            long packed = message.LParam.ToInt64();
            Point point = PointToClient(new Point((short)(packed & 0xffff), (short)((packed >> 16) & 0xffff)));
            int horizontal = point.X < Padding.Left ? -1 : point.X >= ClientSize.Width - Padding.Right ? 1 : 0;
            int vertical = point.Y < Padding.Top ? -1 : point.Y >= ClientSize.Height - Padding.Bottom ? 1 : 0;
            if (horizontal == 0 && vertical == 0) return;
            int[,] hit = { { 13, 12, 14 }, { 10, 1, 11 }, { 16, 15, 17 } };
            message.Result = (IntPtr)hit[vertical + 1, horizontal + 1];
        }

        protected TableLayoutPanel CardGrid(int columns)
        {
            int rows = Cards.Length / columns;
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows, Margin = new Padding(0)
            };
            for (int i = 0; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            for (int i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
            for (int i = 0; i < Cards.Length; i++) grid.Controls.Add(Cards[i], i % columns, i / columns);
            return grid;
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            int index = Controller.SkillForShortcut(key);
            if (index >= 0)
            {
                if ((message.LParam.ToInt64() & (1L << 30)) == 0) Controller.StartSkill(index);
                return true;
            }
            switch (key)
            {
                case Keys.F7:
                    if ((message.LParam.ToInt64() & (1L << 30)) == 0) Controller.TogglePhase();
                    return true;
                case Keys.F12: Controller.Reset(); return true;
                case Keys.Pause: Controller.Stop(); return true;
                default: return base.ProcessCmdKey(ref message, key);
            }
        }

        public void RefreshTimers()
        {
            if (Phase.Text != State.Phase) Phase.Text = State.Phase;
            for (int i = 0; i < Cards.Length; i++) Cards[i].RefreshState(Controller.ShortcutLabel(i));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) windowIcon.Dispose();
        }
    }

    internal sealed class OverlayWindow : TimerWindow
    {
        public OverlayWindow(TimerState state, MainWindow main) : base(state, main, true)
        {
            Text = "阿卡伊農 · 浮動計時器";
            ClientSize = new Size(420, 418);
            MinimumSize = new Size(405, 405);
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            var workingArea = Screen.FromControl(main).WorkingArea;
            Location = new Point(workingArea.Right - Width - 20, workingArea.Top + 35);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(9), ColumnCount = 1, RowCount = 4
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(TitleBar("阿卡伊農 · 置頂浮窗", false), 0, 0);
            Phase.Margin = new Padding(7, 6, 0, 5);
            layout.Controls.Add(Phase, 0, 1);
            layout.Controls.Add(CardGrid(2), 0, 2);
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
            buttons.Controls.Add(Theme.Button("F7 階段", main.TogglePhase));
            buttons.Controls.Add(Theme.Button("全部重置", main.Reset));
            buttons.Controls.Add(Theme.Button("停止", main.Stop));
            layout.Controls.Add(buttons, 0, 3);
            Controls.Add(layout);
            RefreshTimers();
        }
    }

    internal sealed class MainWindow : TimerWindow
    {
        private const string SettingsPath = @"Software\Artale\ArkariumDesktop";
        private const int HotKeyMessage = 0x0312;
        private const int FirstHotkey = 80;
        private const uint NoRepeat = 0x4000;


        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);

        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer ticker = new Timer { Interval = 100 };
        private readonly Label notice = Theme.Label("", Theme.Muted);
        private readonly Label hotkeyStatus = Theme.Label("", Theme.Muted);
        private readonly ComboBox hotkeyMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205 };
        private readonly CheckBox voice = new CheckBox { Text = "語音提醒", Checked = true, AutoSize = true, Margin = new Padding(0, 6, 14, 4) };
        private readonly bool[] registered = new bool[6];
        private Keys[] bindings = ReadBindings();
        private int activeMode;
        private string[] shortcutLabels;
        private OverlayWindow overlay;
        private SpeechSynthesizer synthesizer;
        private readonly Image portrait = Theme.LoadPortrait();

        public MainWindow() : base(new TimerState(), null, false)
        {
            Text = "Artale · 阿卡伊農突襲計時器";
            ClientSize = new Size(940, 710);
            MinimumSize = new Size(755, 685);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 1, RowCount = 8
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 207));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(TitleBar("Artale  ·  突襲計時器", true), 0, 0);
            layout.Controls.Add(CreateHero(), 0, 1);

            var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 10, 0, 4) };
            controls.Controls.Add(Phase);
            controls.Controls.Add(Theme.Button("F7 切換階段", TogglePhase));
            controls.Controls.Add(Theme.Button("浮動視窗", ShowOverlay));
            controls.Controls.Add(Theme.Button("全部重置", Reset));
            layout.Controls.Add(controls, 0, 2);
            var skillHeading = Theme.Label("招式倒數", Theme.Text);
            skillHeading.Margin = new Padding(7, 3, 0, 0);
            layout.Controls.Add(skillHeading, 0, 3);
            layout.Controls.Add(CardGrid(3), 0, 4);

            var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 7, 4, 0) };
            hotkeyMode.Items.AddRange(new object[] { "全域 · 使用設定按鍵", "全域 · 加上 Ctrl＋Shift", "僅在計時器內" });
            activeMode = ReadHotkeyMode();
            if (Hotkeys.HasConflict(bindings, activeMode)) activeMode = 0;
            hotkeyMode.SelectedIndex = activeMode;
            UpdateShortcutLabels();
            hotkeyMode.SelectedIndexChanged += (sender, args) =>
            {
                int mode = hotkeyMode.SelectedIndex;
                if (mode == activeMode) return;
                if (Hotkeys.HasConflict(bindings, mode))
                {
                    hotkeyMode.SelectedIndex = activeMode;
                    notice.Text = "這個模式會讓兩個招式共用按鍵，請先到按鍵設定修改。";
                    return;
                }
                activeMode = mode;
                SaveSetting("HotkeyMode", activeMode);
                ConfigureHotkeys();
            };
            options.Controls.Add(Theme.Label("快捷鍵模式", Theme.Text));
            hotkeyMode.AccessibleName = "快捷鍵模式";
            options.Controls.Add(hotkeyMode);
            options.Controls.Add(Theme.Button("按鍵設定", EditHotkeys));
            options.Controls.Add(voice);
            options.Controls.Add(Theme.Button("試聽", () => Speak("語音測試，阿卡伊農的招式即將來臨。")));
            layout.Controls.Add(options, 0, 5);
            layout.Controls.Add(hotkeyStatus, 0, 6);
            layout.Controls.Add(notice, 0, 7);
            Controls.Add(layout);
            layout.SizeChanged += (sender, args) =>
            {
                var textSize = new Size(Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal - 20), 0);
                hotkeyStatus.MaximumSize = textSize;
                notice.MaximumSize = textSize;
            };

            voice.CheckedChanged += (sender, args) => { if (!voice.Checked) synthesizer?.SpeakAsyncCancelAll(); };
            Shown += (sender, args) => { ConfigureHotkeys(); ticker.Start(); };
            ticker.Tick += (sender, args) => Tick();
            RefreshTimers();
            notice.Text = "每輪剩 10 秒提醒一次 · F12 全部重置 · Pause 停止";
        }

        private Panel CreateHero()
        {
            var hero = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4), BackColor = Theme.Panel };
            hero.Resize += (sender, args) =>
            {
                Theme.ClipCorners(hero, 14);
                hero.Invalidate();
            };
            hero.Paint += (sender, args) =>
            {
                Rectangle bounds = hero.ClientRectangle;
                if (bounds.Width == 0 || bounds.Height == 0) return;
                using (var fill = new LinearGradientBrush(bounds, Color.FromArgb(36, 24, 39), Color.FromArgb(108, 48, 38), 12f))
                    args.Graphics.FillRectangle(fill, bounds);
                args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var ring = new Pen(Color.FromArgb(36, Theme.Accent)))
                    for (int radius = 48; radius < 245; radius += 22)
                        args.Graphics.DrawEllipse(ring, (int)(bounds.Width * .77) - radius,
                            bounds.Height / 2 - radius, radius * 2, radius * 2);
                int width = portrait.Width * bounds.Height / portrait.Height;
                args.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                args.Graphics.DrawImage(portrait, (int)(bounds.Width * .77) - width / 2, 4, width, bounds.Height - 8);
            };
            var caption = Theme.Label("◆  ARTALE RAID TIMER", Theme.Accent);
            caption.BackColor = Color.Transparent;
            caption.Location = new Point(24, 27);
            var title = Theme.Label("阿卡伊農", Theme.Text);
            title.Font = new Font("Microsoft JhengHei UI", 37, FontStyle.Bold);
            title.BackColor = Color.Transparent;
            title.Location = new Point(19, 51);
            var help = Theme.Label("看見出招按一次，下次再按立即重啟。", Theme.Muted);
            help.BackColor = Color.Transparent;
            help.Location = new Point(24, 132);
            hero.Controls.AddRange(new Control[] { caption, title, help });
            return hero;
        }

        public void StartSkill(int index)
        {
            State.Skills[index].Start(clock.ElapsedMilliseconds);
            RefreshBoth();
        }

        public void TogglePhase() { State.TogglePhase(); RefreshBoth(); }

        public void Reset()
        {
            foreach (var skill in State.Skills) skill.Reset();
            synthesizer?.SpeakAsyncCancelAll();
            notice.Text = "已重置所有招式倒數。";
            RefreshBoth();
        }

        public void Stop()
        {
            State.Advance(clock.ElapsedMilliseconds);
            foreach (var skill in State.Skills) skill.Stop();
            synthesizer?.SpeakAsyncCancelAll();
            notice.Text = "已停止目前的倒數。";
            RefreshBoth();
        }

        private void Tick()
        {
            string warnings = State.Advance(clock.ElapsedMilliseconds);
            if (warnings.Length > 0)
            {
                notice.Text = warnings + "即將來臨。";
                if (voice.Checked) Speak(notice.Text);
            }
            RefreshBoth();
        }

        private void Speak(string message)
        {
            try
            {
                if (synthesizer == null)
                {
                    var candidate = new SpeechSynthesizer();
                    try
                    {
                        var voices = candidate.GetInstalledVoices().Where(v => v.Enabled &&
                            v.VoiceInfo.Culture.TwoLetterISOLanguageName == "zh").ToArray();
                        var selected = voices.FirstOrDefault(v => v.VoiceInfo.Culture.Name == "zh-TW") ?? voices.FirstOrDefault();
                        if (selected == null) throw new InvalidOperationException();
                        candidate.SelectVoice(selected.VoiceInfo.Name);
                        synthesizer = candidate;
                    }
                    finally
                    {
                        if (synthesizer == null) candidate.Dispose();
                    }
                }
                synthesizer.SpeakAsync(message);
            }
            catch (InvalidOperationException)
            {
                SystemSounds.Exclamation.Play();
                notice.Text = message + " 系統中文語音不可用，已改用提示音。";
            }
        }

        private void RefreshBoth()
        {
            RefreshTimers();
            overlay?.RefreshTimers();
        }

        private void ShowOverlay()
        {
            if (overlay != null) { overlay.Activate(); return; }
            overlay = new OverlayWindow(State, this);
            overlay.FormClosed += (sender, args) => overlay = null;
            overlay.Show();
        }

        private static int ReadHotkeyMode()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(SettingsPath))
                {
                    var mode = key?.GetValue("HotkeyMode");
                    if (mode is int value && value >= 0 && value <= 2) return value;
                }
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            return 0;
        }

        private static Keys[] ReadBindings()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(SettingsPath))
                {
                    if (key?.GetValue("SkillKeys") is string[] stored && stored.Length == 6)
                    {
                        var result = new Keys[stored.Length];
                        for (int i = 0; i < result.Length; i++)
                        {
                            if (!int.TryParse(stored[i], out int value) || !Hotkeys.IsSupported((Keys)value))
                                return Hotkeys.Defaults();
                            result[i] = (Keys)value;
                        }
                        if (!Hotkeys.HasConflict(result, 0)) return result;
                    }
                }
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            return Hotkeys.Defaults();
        }

        private bool SaveSetting(string name, object value)
        {
            try
            {
                Registry.SetValue(@"HKEY_CURRENT_USER\" + SettingsPath, name, value);
                return true;
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            notice.Text = "Windows 無法儲存設定，本次開啟期間仍可使用。";
            return false;
        }

        private Keys EffectiveKey(int index) => Hotkeys.Effective(bindings[index], activeMode);

        private void UpdateShortcutLabels() => shortcutLabels = bindings
            .Select((key, index) => Hotkeys.Name(EffectiveKey(index))).ToArray();

        public string ShortcutLabel(int index) => shortcutLabels[index];

        public int SkillForShortcut(Keys key)
        {
            for (int i = 0; i < bindings.Length; i++)
                if (EffectiveKey(i) == key) return i;
            return -1;
        }

        private void EditHotkeys()
        {
            UnregisterHotkeys();
            try
            {
                using (var dialog = new HotkeyDialog(State.Skills, bindings, activeMode))
                {
                    dialog.TopMost = overlay != null;
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    bindings = dialog.Bindings;
                    if (SaveSetting("SkillKeys", bindings.Select(key => ((int)key).ToString()).ToArray()))
                        notice.Text = "已儲存招式快捷鍵。";
                }
            }
            finally
            {
                ConfigureHotkeys();
            }
        }

        private void ConfigureHotkeys()
        {
            UnregisterHotkeys();
            UpdateShortcutLabels();
            RefreshBoth();
            if (activeMode == 2)
            {
                hotkeyStatus.Text = "自訂按鍵只在計時器或浮窗取得焦點時生效。";
                return;
            }
            for (int i = 0; i < registered.Length; i++)
            {
                Keys key = EffectiveKey(i);
                registered[i] = RegisterHotKey(Handle, FirstHotkey + i, NoRepeat | Hotkeys.WindowsModifiers(key),
                    (uint)(key & Keys.KeyCode));
            }
            var unavailable = registered.Select((ok, i) => ok ? null : ShortcutLabel(i)).Where(key => key != null).ToArray();
            hotkeyStatus.Text = unavailable.Length == 0
                ? "全域快捷鍵已啟用。遊戲視窗取得焦點時也能操作。"
                : "無法註冊 " + string.Join("、", unavailable) + "。請更換按鍵或點擊招式卡片。";
        }

        private void UnregisterHotkeys()
        {
            if (!IsHandleCreated) return;
            for (int i = 0; i < registered.Length; i++)
            {
                if (!registered[i]) continue;
                UnregisterHotKey(Handle, FirstHotkey + i);
                registered[i] = false;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == HotKeyMessage)
            {
                int index = message.WParam.ToInt32() - FirstHotkey;
                if (index >= 0 && index < registered.Length && registered[index])
                {
                    long packed = message.LParam.ToInt64();
                    Keys key = EffectiveKey(index);
                    if ((packed & 0x0007) == Hotkeys.WindowsModifiers(key) &&
                        ((packed >> 16) & 0xffff) == (long)(key & Keys.KeyCode))
                        StartSkill(index);
                    return;
                }
            }
            base.WndProc(ref message);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UnregisterHotkeys();
            overlay?.Close();
            ticker.Stop();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ticker.Dispose();
                synthesizer?.Dispose();
                portrait.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
