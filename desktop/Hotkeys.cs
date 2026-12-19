using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Artale.Desktop
{
    internal static class Hotkeys
    {
        public static Keys[] Defaults() => Enumerable.Range(0, TimerState.SkillCount).Select(index => Keys.F1 + index).ToArray();

        public static bool IsSupported(Keys binding)
        {
            Keys key = binding & Keys.KeyCode;
            if ((binding & ~(Keys.KeyCode | Keys.Control | Keys.Shift | Keys.Alt)) != 0) return false;
            if (key == Keys.F12 || binding == (Keys.Alt | Keys.F4)) return false;

            return (key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9) ||
                (key >= Keys.NumPad0 && key <= Keys.NumPad9) || (key >= Keys.F1 && key <= Keys.F24) ||
                key == Keys.Insert || key == Keys.Delete || key == Keys.Decimal || (key >= Keys.PageUp && key <= Keys.Down);
        }

        public static Keys NormalizeDelete(Keys key, int scanCode, bool extended) =>
            extended && scanCode == 0x53 ? (key & Keys.Modifiers) | Keys.Delete : key;

        public static Keys NormalizeMessageKey(Keys key, IntPtr messageFlags)
        {
            long flags = messageFlags.ToInt64();
            return NormalizeDelete(key, (int)((flags >> 16) & 0xff), (flags & (1L << 24)) != 0);
        }

        public static bool HasConflict(Keys[] bindings) => bindings.Distinct().Count() != bindings.Length;

        public static Keys[] RestoreBindings(string[] stored)
        {
            var defaults = Defaults();
            if (stored == null || stored.Length < TimerState.BossSkillCount || stored.Length > defaults.Length)
                return defaults;
            var bindings = (Keys[])defaults.Clone();
            for (int i = 0; i < stored.Length; i++)
            {
                if (!int.TryParse(stored[i], out int value) || !IsSupported((Keys)value))
                    return defaults;
                bindings[i] = (Keys)value;
            }
            var used = new HashSet<Keys>(bindings.Take(stored.Length));
            if (used.Count != stored.Length) return defaults;

            for (int i = stored.Length; i < bindings.Length; i++)
            {
                Keys binding = defaults[i];
                if (used.Contains(binding))
                {
                    binding = Enumerable.Range((int)binding + 1, (int)Keys.F24 - (int)binding)
                        .Select(key => (Keys)key).First(key => IsSupported(key) && !used.Contains(key));
                }
                bindings[i] = binding;
                used.Add(binding);
            }
            return bindings;
        }

        public static string Name(Keys binding)
        {
            Keys key = binding & Keys.KeyCode;
            string name = key >= Keys.D0 && key <= Keys.D9 ? (key - Keys.D0).ToString() : key.ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) name = "Num " + (key - Keys.NumPad0);
            switch (key)
            {
                case Keys.Insert: name = "Ins"; break;
                case Keys.Delete: name = "Del"; break;
                case Keys.Decimal: name = "Num ."; break;
                case Keys.PageUp: name = "PgUp"; break;
                case Keys.PageDown: name = "PgDn"; break;
            }
            string prefix = "";
            if ((binding & Keys.Control) != 0) prefix += "Ctrl+";
            if ((binding & Keys.Alt) != 0) prefix += "Alt+";
            if ((binding & Keys.Shift) != 0) prefix += "Shift+";
            return prefix + name;
        }
    }

    internal sealed class HotkeyDialog : Form, IMessageFilter
    {
        private const int KeyDownMessage = 0x0100;
        private const int SystemKeyDownMessage = 0x0104;
        public readonly Keys[] Bindings;
        private readonly Button[] buttons;
        private readonly Button capacityButton;
        private readonly Label feedback = Theme.Label("", Theme.Accent);
        private Font bindingFont;
        private int capturing = -1;
        public int PoisonMistCapacity { get; private set; }

        public HotkeyDialog(Skill[] skills, Keys[] bindings, int capacity)
        {
            Bindings = (Keys[])bindings.Clone();
            Text = "招式快捷鍵設定";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(650, 360);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);
            PoisonMistCapacity = capacity;
            capacityButton = CreateCapacityButton();

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(17), ColumnCount = 1, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var intro = Theme.Label("快捷鍵可與遊戲共用，支援 Ctrl、Alt、Shift 組合鍵。\n可選英數字、F 鍵、數字鍵盤、方向鍵與編輯鍵。", Theme.Muted);
            var introFont = new Font(Font.FontFamily, 8.5f);
            intro.Font = introFont;
            intro.Disposed += (sender, args) => introFont.Dispose();
            intro.Margin = new Padding(0, 2, 0, 8);
            layout.Controls.Add(intro, 0, 0);
            layout.ClientSizeChanged += (sender, args) => intro.MaximumSize =
                new Size(Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal), 0);

            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            int rowCount = (skills.Length + 1) / 2;
            var rows = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0), ColumnCount = 5, RowCount = rowCount
            };
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            for (int i = 0; i < rowCount; i++) rows.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rowCount));
            layout.Controls.Add(rows, 0, 1);
            buttons = skills.Select((skill, index) =>
            {
                int column = index < rowCount ? 0 : 3;
                int row = index % rowCount;
                var name = Theme.Label(skill.Name, Theme.Text);
                name.Anchor = AnchorStyles.Left;
                name.Margin = new Padding(0, 0, 8, 0);
                rows.Controls.Add(name, column, row);
                var button = Theme.Button("", () =>
                {
                    capturing = index;
                    feedback.Text = "請按新快捷鍵。Esc 取消這次輸入。";
                    ShowBindings();
                });
                button.AutoSize = false;
                button.Padding = new Padding(8, 0, 8, 0);
                button.Margin = new Padding(0, 1, 0, 3);
                button.Dock = DockStyle.Fill;
                if (index == TimerState.PoisonMistIndex)
                {
                    var poisonRow = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0), ColumnCount = 2, RowCount = 1 };
                    poisonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                    poisonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46));
                    poisonRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                    button.Margin = new Padding(0, 1, 4, 3);
                    poisonRow.Controls.Add(button, 0, 0);
                    poisonRow.Controls.Add(capacityButton, 1, 0);
                    rows.Controls.Add(poisonRow, column + 1, row);
                }
                else rows.Controls.Add(button, column + 1, row);
                return button;
            }).ToArray();

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            layout.Controls.Add(feedback, 0, 2);

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            var actions = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, WrapContents = false };
            var save = Theme.Button("儲存", () =>
            {
                if (Hotkeys.HasConflict(Bindings))
                {
                    feedback.Text = "各招式需要不同的按鍵。";
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            });
            var cancel = Theme.Button("取消", Close);
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            actions.Controls.Add(save);
            actions.Controls.Add(cancel);
            actions.Controls.Add(Theme.Button("恢復預設", () =>
            {
                Array.Copy(Hotkeys.Defaults(), Bindings, Bindings.Length);
                SetPoisonMistCapacity(PoisonMist.MaximumCapacity);
                capturing = -1;
                feedback.Text = "";
                ShowBindings();
            }));
            layout.Controls.Add(actions, 0, 3);
            rows.SizeChanged += (sender, args) => FitBindingRows(rows, skills, rowCount);
            Controls.Add(layout);
            ShowBindings();
        }

        private Button CreateCapacityButton()
        {
            var menu = Theme.CreateMenu();
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            Button selector = null;
            void OpenMenu()
            {
                foreach (ToolStripMenuItem entry in menu.Items)
                {
                    entry.Checked = (int)entry.Tag == PoisonMistCapacity;
                    entry.ForeColor = entry.Checked ? Theme.Accent : Theme.Text;
                }
                menu.Font = selector.Font;
                menu.Show(selector, new Point(0, selector.Height), ToolStripDropDownDirection.BelowRight);
            }
            selector = Theme.Button($"{PoisonMistCapacity} ▾", OpenMenu);
            selector.AutoSize = false;
            selector.Dock = DockStyle.Fill;
            selector.Margin = new Padding(0, 1, 0, 3);
            selector.Padding = new Padding(0);
            selector.ForeColor = Theme.Accent;
            selector.AccessibleName = "毒霧庫存上限";
            selector.AccessibleDescription = $"目前 {PoisonMistCapacity} 個";
            selector.Enter += (sender, args) =>
            {
                if (capturing < 0) return;
                capturing = -1;
                feedback.Text = "";
                ShowBindings();
            };
            selector.PreviewKeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Down) args.IsInputKey = true;
            };
            selector.KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Down) return;
                args.SuppressKeyPress = true;
                OpenMenu();
            };
            for (int i = PoisonMist.MinimumCapacity; i <= PoisonMist.MaximumCapacity; i++)
            {
                var option = new ToolStripMenuItem($"{i} 個") { Tag = i };
                option.Click += (sender, args) => SetPoisonMistCapacity((int)option.Tag);
                menu.Items.Add(option);
            }
            var hint = new ToolTip();
            hint.SetToolTip(selector, "選擇毒霧庫存上限（1–6 個）");
            selector.Disposed += (sender, args) => { hint.Dispose(); menu.Dispose(); };
            return selector;
        }

        private void SetPoisonMistCapacity(int capacity)
        {
            PoisonMistCapacity = capacity;
            capacityButton.Text = $"{capacity} ▾";
            capacityButton.AccessibleDescription = $"目前 {capacity} 個";
        }

        private void FitBindingRows(TableLayoutPanel rows, Skill[] skills, int rowCount)
        {
            if (rowCount == 0 || rows.ClientSize.Height <= 0) return;
            int availableHeight = Math.Max(1, rows.ClientSize.Height / rowCount - LogicalToDeviceUnits(8));
            int availableWidth = Math.Max(1, rows.ClientSize.Width - LogicalToDeviceUnits(20));
            float scale;
            using (var graphics = rows.CreateGraphics())
            {
                int nameWidth = skills.Max(skill => TextRenderer.MeasureText(graphics, skill.Name, Font).Width);
                int keyWidth = TextRenderer.MeasureText(graphics, "Ctrl+Alt+Shift+Num 9", Font).Width;
                float nameScale = (availableWidth * .24f - LogicalToDeviceUnits(8)) / nameWidth;
                float keyScale = (availableWidth * .26f - LogicalToDeviceUnits(16)) / keyWidth;
                scale = Math.Min(availableHeight / Font.GetHeight(graphics), Math.Min(nameScale, keyScale));
            }
            float points = Math.Max(4.5f, Math.Min(Font.SizeInPoints, (float)Math.Floor(Font.SizeInPoints * scale * 2) / 2));
            if (bindingFont != null && bindingFont.SizeInPoints == points) return;

            var previous = bindingFont;
            bindingFont = new Font(Font.FontFamily, points);
            rows.Font = bindingFont;
            previous?.Dispose();
        }

        protected override void OnShown(EventArgs e)
        {
            var workArea = Screen.FromControl(this).WorkingArea;
            Height = Math.Min(Height, workArea.Height);
            Width = Math.Min(Width, workArea.Width);
            Top = Math.Max(workArea.Top, Math.Min(Top, workArea.Bottom - Height));
            Left = Math.Max(workArea.Left, Math.Min(Left, workArea.Right - Width));
            Application.AddMessageFilter(this);
            base.OnShown(e);
        }

        private void ShowBindings()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].BackColor = i == capturing ? Color.FromArgb(68, 44, 62) : Theme.Panel;
                buttons[i].Text = i == capturing ? "等待輸入…" : Hotkeys.Name(Bindings[i]);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Application.RemoveMessageFilter(this);
            base.Dispose(disposing);
            if (disposing) bindingFont?.Dispose();
        }

        bool IMessageFilter.PreFilterMessage(ref Message message)
        {
            if (capturing < 0 || !ContainsFocus || (message.Msg != KeyDownMessage && message.Msg != SystemKeyDownMessage))
                return false;
            var target = Control.FromChildHandle(message.HWnd);
            if (target == null || (target != this && !Contains(target))) return false;

            // Capture before focused controls can classify Delete as input or consume it as a command.
            var keyData = Hotkeys.NormalizeMessageKey((Keys)message.WParam.ToInt32() | ModifierKeys, message.LParam);
            if (keyData == Keys.Escape)
            {
                capturing = -1;
                feedback.Text = "";
                ShowBindings();
                return true;
            }
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                (message.LParam.ToInt64() & (1L << 30)) != 0) return true;
            if (!Hotkeys.IsSupported(keyData))
            {
                feedback.Text = "這個按鍵無法指定，請試試其他按鍵。";
                return true;
            }
            Bindings[capturing] = keyData;
            capturing = -1;
            feedback.Text = "";
            ShowBindings();
            return true;
        }
    }
}
