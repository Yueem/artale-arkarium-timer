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

        public static Button Button(string text, Action click)
        {
            var button = new Button
            {
                Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = Text,
                BackColor = Panel, Margin = new Padding(0, 0, 8, 5), Padding = new Padding(8, 2, 8, 2)
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(98, 68, 87);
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

        public void RefreshState()
        {
            string label = $"{skill.Name}，{skill.Remaining} 秒，{skill.Status}";
            if (previousLabel == label) return;
            AccessibleName = previousLabel = label;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int inset = compact ? 9 : 14;
            int width = ClientSize.Width, height = ClientSize.Height;
            bool imminent = skill.Running && skill.Remaining <= 10;
            Color accent = imminent ? Theme.Accent : Theme.SkillColors[index];
            g.Clear(Theme.Panel);
            using (var border = new Pen(Focused || skill.Running ? accent : Color.FromArgb(76, 56, 75)))
                g.DrawRectangle(border, 0, 0, width - 1, height - 1);
            TextRenderer.DrawText(g, skill.Name, titleFont, new Rectangle(inset, inset, width - inset * 2, 23),
                Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, $"F{index + 1}", Font, new Rectangle(inset, height - 24, width - inset * 2, 16),
                accent, TextFormatFlags.Right | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, skill.Remaining.ToString(), numberFont,
                new Point(inset, inset + (compact ? 20 : 25)), imminent ? accent : Theme.Text, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, skill.Status, Font, new Point(inset, height - 24),
                imminent ? accent : Theme.Muted, TextFormatFlags.NoPadding);
            using (var track = new SolidBrush(Color.FromArgb(73, 56, 75)))
            using (var fill = new SolidBrush(accent))
            {
                int trackWidth = Math.Max(0, width - 2 * inset);
                g.FillRectangle(track, inset, height - 6, trackWidth, 3);
                g.FillRectangle(fill, inset, height - 6, trackWidth * skill.Remaining / skill.Duration, 3);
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

        protected TimerWindow(TimerState state, MainWindow main, bool compact)
        {
            State = state;
            this.main = main;
            Icon = windowIcon;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);
            StartPosition = FormStartPosition.CenterScreen;
            Cards = state.Skills.Select((skill, i) => new SkillCard(skill, i, compact,
                () => Controller.StartSkill(i))).ToArray();
        }

        private MainWindow Controller => main ?? (MainWindow)this;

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
            if (key >= Keys.F1 && key <= Keys.F6)
            {
                if ((message.LParam.ToInt64() & (1L << 30)) == 0) Controller.StartSkill(key - Keys.F1);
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
            foreach (var card in Cards) card.RefreshState();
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
            ClientSize = new Size(390, 350);
            MinimumSize = new Size(385, 375);
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            var workingArea = Screen.FromControl(main).WorkingArea;
            Location = new Point(workingArea.Right - Width - 20, workingArea.Top + 35);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(9), ColumnCount = 1, RowCount = 3
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(Phase, 0, 0);
            layout.Controls.Add(CardGrid(2), 0, 1);
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
            buttons.Controls.Add(Theme.Button("F7 階段", main.TogglePhase));
            buttons.Controls.Add(Theme.Button("全部重置", main.Reset));
            buttons.Controls.Add(Theme.Button("停止", main.Stop));
            layout.Controls.Add(buttons, 0, 2);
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
        private const uint ControlShift = 0x0002 | 0x0004;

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
        private OverlayWindow overlay;
        private SpeechSynthesizer synthesizer;
        private readonly Image portrait = Theme.LoadPortrait();

        public MainWindow() : base(new TimerState(), null, false)
        {
            Text = "Artale · 阿卡伊農突襲計時器";
            ClientSize = new Size(840, 650);
            MinimumSize = new Size(675, 600);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 6
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 172));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(CreateHero(), 0, 0);

            var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 10, 0, 4) };
            controls.Controls.Add(Phase);
            controls.Controls.Add(Theme.Button("F7 切換階段", TogglePhase));
            controls.Controls.Add(Theme.Button("浮動視窗", ShowOverlay));
            controls.Controls.Add(Theme.Button("全部重置", Reset));
            layout.Controls.Add(controls, 0, 1);
            layout.Controls.Add(CardGrid(3), 0, 2);

            var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 7, 4, 0) };
            hotkeyMode.Items.AddRange(new object[] { "全域 F1–F6", "全域 Ctrl+Shift+F1–F6", "僅在計時器內" });
            hotkeyMode.SelectedIndex = ReadHotkeyMode();
            hotkeyMode.SelectedIndexChanged += (sender, args) =>
            {
                ConfigureHotkeys();
                try { Registry.SetValue(@"HKEY_CURRENT_USER\" + SettingsPath, "HotkeyMode", hotkeyMode.SelectedIndex); }
                catch (UnauthorizedAccessException) {}
                catch (System.Security.SecurityException) {}
            };
            options.Controls.Add(Theme.Label("快捷鍵模式", Theme.Text));
            hotkeyMode.AccessibleName = "快捷鍵模式";
            options.Controls.Add(hotkeyMode);
            options.Controls.Add(voice);
            options.Controls.Add(Theme.Button("試聽", () => Speak("語音測試，阿卡伊農的招式即將來臨。")));
            layout.Controls.Add(options, 0, 3);
            layout.Controls.Add(hotkeyStatus, 0, 4);
            layout.Controls.Add(notice, 0, 5);
            Controls.Add(layout);

            voice.CheckedChanged += (sender, args) => { if (!voice.Checked) synthesizer?.SpeakAsyncCancelAll(); };
            Shown += (sender, args) => { ConfigureHotkeys(); ticker.Start(); };
            ticker.Tick += (sender, args) => Tick();
            RefreshTimers();
            notice.Text = "每輪剩 10 秒提醒一次 · F12 全部重置 · Pause 停止";
        }

        private Panel CreateHero()
        {
            var hero = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4), BackColor = Theme.Panel };
            hero.Paint += (sender, args) =>
            {
                Rectangle bounds = hero.ClientRectangle;
                if (bounds.Width == 0 || bounds.Height == 0) return;
                using (var fill = new LinearGradientBrush(bounds, Theme.Panel, Color.FromArgb(89, 42, 44), 4f))
                    args.Graphics.FillRectangle(fill, bounds);
                int width = portrait.Width * bounds.Height / portrait.Height;
                args.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                args.Graphics.DrawImage(portrait, bounds.Right - width - 40, 0, width, bounds.Height);
            };
            var caption = Theme.Label("ARTALE  ·  WINDOWS 桌面版", Theme.Accent);
            caption.BackColor = Color.Transparent;
            caption.Location = new Point(20, 24);
            var title = Theme.Label("阿卡伊農", Theme.Text);
            title.Font = new Font("Microsoft JhengHei UI", 31, FontStyle.Bold);
            title.BackColor = Color.Transparent;
            title.Location = new Point(16, 47);
            var help = Theme.Label("看見出招按一次，下次再按立即重啟。", Theme.Muted);
            help.BackColor = Color.Transparent;
            help.Location = new Point(20, 116);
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
            overlay.Show(this);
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

        private void ConfigureHotkeys()
        {
            UnregisterHotkeys();
            int mode = hotkeyMode.SelectedIndex;
            if (mode == 2)
            {
                hotkeyStatus.Text = "F1–F6 只在計時器或浮窗取得焦點時生效。";
                return;
            }
            uint modifiers = NoRepeat | (mode == 1 ? ControlShift : 0);
            for (int i = 0; i < registered.Length; i++)
                registered[i] = RegisterHotKey(Handle, FirstHotkey + i, modifiers, (uint)Keys.F1 + (uint)i);
            string unavailable = string.Join("、", registered.Select((ok, i) => ok ? null : $"F{i + 1}").Where(key => key != null));
            hotkeyStatus.Text = unavailable.Length == 0
                ? (mode == 0 ? "全域 F1–F6 已啟用，遊戲不會收到這六個鍵。" : "全域 Ctrl+Shift+F1–F6 已啟用。")
                : "無法註冊 " + unavailable + "，可切換快捷鍵模式或點招式卡片。";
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
                    StartSkill(index);
                    return;
                }
            }
            base.WndProc(ref message);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UnregisterHotkeys();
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
