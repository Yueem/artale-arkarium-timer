using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Artale.Desktop
{
    internal sealed class BossOrderWindow : Form
    {
        private readonly BossOrderTimeline timeline;

        public BossOrderWindow()
        {
            Text = "BOSS 出招順序參考";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);
            ClientSize = new Size(390, 447);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            var header = new Label
            {
                Dock = DockStyle.Fill, ForeColor = Theme.Accent,
                Text = "輔助參考 · 實際出招請自行判斷\n實際看到出招時，再按快捷鍵重新計時。"
            };
            var footer = new Label
            {
                Dock = DockStyle.Fill, ForeColor = Theme.Muted,
                Text = "3 秒內依優先順序排列\n反盾 › 小怪 › 白蛇 › 魅惑 › 活屍 › 閃電",
                TextAlign = ContentAlignment.BottomLeft
            };
            timeline = new BossOrderTimeline { Dock = DockStyle.Fill };
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(timeline, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            Controls.Add(layout);
        }

        private static readonly string[] Names = { "魅惑", "閃電", "白蛇", "反盾", "活屍", "小怪" };

        internal static string SkillName(int index) => Names[index];

        internal static Bitmap[] LoadSkillIcons() =>
            Enumerable.Range(1, TimerState.BossSkillCount).Select(index =>
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"SkillIcon.f{index}.png"))
                using (var image = Image.FromStream(stream)) return new Bitmap(image);
            }).ToArray();

        internal static bool ConfirmOpen(IWin32Window owner) => MessageBox.Show(owner,
            "預計順序根據玩家手動啟動的倒數推估，僅供輔助參考。請依遊戲畫面自行判斷 BOSS 是否實際出招，確認後才按下對應按鍵重新計時。\n\n要開啟出招順序提示嗎？",
            "開啟出招順序參考", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        public void RefreshOrder(Skill[] skills, long now) => timeline.SetForecast(BossCastOrder.Forecast(skills, now));

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
            Close();
            return true;
        }

        private sealed class BossOrderTimeline : Control
        {
            private const TextFormatFlags TextFlags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            private readonly Timer animation = new Timer { Interval = 25 };
            private readonly Stopwatch motion = new Stopwatch();
            private readonly float[] startRows = new float[TimerState.BossSkillCount];
            private readonly Bitmap[] icons;
            private readonly Font nameFont = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
            private readonly Font secondsFont = new Font("Consolas", 16, FontStyle.Bold);
            private BossCastOrder.Entry[] entries = Array.Empty<BossCastOrder.Entry>();

            public BossOrderTimeline()
            {
                AccessibleRole = AccessibleRole.Graphic;
                BackColor = Theme.Background;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                icons = LoadSkillIcons();
                animation.Tick += (sender, args) => UpdateAnimation();
                AccessibleName = "目前沒有已啟動的 BOSS 招式倒數";
            }

            public void SetForecast(BossCastOrder.Entry[] forecast)
            {
                if (entries.SequenceEqual(forecast)) return;
                if (!entries.Select(entry => entry.SkillIndex).SequenceEqual(forecast.Select(entry => entry.SkillIndex)))
                {
                    var previousRows = new float[TimerState.BossSkillCount];
                    for (int i = 0; i < entries.Length; i++) previousRows[entries[i].SkillIndex] = AnimatedRow(i);
                    for (int i = 0; i < forecast.Length; i++)
                    {
                        int index = forecast[i].SkillIndex;
                        startRows[index] = Array.Exists(entries, entry => entry.SkillIndex == index) ? previousRows[index] : i;
                    }
                    motion.Restart();
                }
                entries = forecast;
                AccessibleName = entries.Length == 0
                    ? "目前沒有已啟動的 BOSS 招式倒數"
                    : string.Join("，", entries.Select(entry => $"{Names[entry.SkillIndex]} {Status(entry)}"));
                UpdateAnimation();
            }

            private float AnimatedRow(int row)
            {
                double remainingMotion = 1 - Math.Min(1, motion.ElapsedMilliseconds / 175.0);
                return row + (startRows[entries[row].SkillIndex] - row) * (float)(remainingMotion * remainingMotion);
            }

            private bool PulseFirst => entries.Length > 0 && entries[0].Seconds >= 1 && entries[0].Seconds <= 3;

            private void UpdateAnimation()
            {
                animation.Enabled = PulseFirst || (motion.IsRunning && motion.ElapsedMilliseconds < 175);
                Invalidate();
            }

            private static string Status(BossCastOrder.Entry entry) => entry.Seconds == 0 ? "待確認" : $"{entry.Seconds} 秒";

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics graphics = e.Graphics;
                var canvas = ClientRectangle;
                if (entries.Length == 0)
                {
                    TextRenderer.DrawText(graphics, "啟動 BOSS 招式倒數後，就會顯示預計順序。",
                        Font, canvas, Theme.Muted, TextFlags | TextFormatFlags.HorizontalCenter);
                    return;
                }

                int Dpi(int value) => LogicalToDeviceUnits(value);
                int step = Math.Min(Dpi(57), canvas.Height / TimerState.BossSkillCount);
                int height = step - Dpi(7);
                if (height <= 0 || canvas.Width < Dpi(230)) return;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int pulse = PulseFirst ? (int)(28 * (1 + Math.Sin(motion.ElapsedMilliseconds / 110.0))) : 0;

                // Draw the next estimated skill last so it stays legible while rows slide past it.
                for (int i = entries.Length - 1; i >= 0; i--)
                {
                    var entry = entries[i];
                    Color tone = Theme.SkillColors[entry.SkillIndex];
                    Color border = i == 0 || entry.Seconds == 0 ? Theme.Accent : Color.FromArgb(87, 63, 83);
                    int top = (int)Math.Round(AnimatedRow(i) * step) + Dpi(2);
                    var bounds = new Rectangle(Dpi(2), top, canvas.Width - Dpi(4), height);
                    using (var outline = Theme.Rounded(bounds, Dpi(8)))
                    using (var fill = new SolidBrush(i == 0 ? Color.FromArgb(57 + pulse / 2, 37 + pulse / 4, 51) : Theme.Panel))
                    using (var stroke = new Pen(border, i == 0 ? Dpi(2) : 1))
                    {
                        graphics.FillPath(fill, outline);
                        graphics.DrawPath(stroke, outline);
                    }

                    var rank = new Rectangle(Dpi(11), top, Dpi(17), height);
                    TextRenderer.DrawText(graphics, (i + 1).ToString(), nameFont, rank, tone, TextFlags);
                    int iconSize = Math.Min(Dpi(27), height);
                    graphics.DrawImage(icons[entry.SkillIndex], new Rectangle(Dpi(36), top + (height - iconSize) / 2, iconSize, iconSize));
                    var name = new Rectangle(Dpi(73), top, Dpi(61), height);
                    TextRenderer.DrawText(graphics, Names[entry.SkillIndex], nameFont, name, Theme.Text, TextFlags);
                    if (entry.UsesPriority)
                    {
                        var badge = new Rectangle(Dpi(142), top, Dpi(52), height);
                        TextRenderer.DrawText(graphics, "相近", Font, badge, Theme.Muted, TextFlags);
                    }
                    var readout = new Rectangle(Dpi(194), top, canvas.Width - Dpi(207), height);
                    var readoutFont = entry.Seconds == 0 ? nameFont : secondsFont;
                    TextRenderer.DrawText(graphics, Status(entry), readoutFont, readout,
                        entry.Seconds == 0 ? Theme.Accent : tone, TextFlags | TextFormatFlags.Right);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    animation.Dispose();
                    foreach (var icon in icons) icon.Dispose();
                    nameFont.Dispose();
                    secondsFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
