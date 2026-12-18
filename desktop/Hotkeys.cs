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
                key == Keys.Insert || key == Keys.Delete || (key >= Keys.PageUp && key <= Keys.Down);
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

    internal sealed class HotkeyDialog : Form
    {
        public readonly Keys[] Bindings;
        private readonly Button[] buttons;
        private readonly Label feedback = Theme.Label("", Theme.Accent);
        private int capturing = -1;

        public HotkeyDialog(Skill[] skills, Keys[] bindings)
        {
            Bindings = (Keys[])bindings.Clone();
            Text = "招式快捷鍵設定";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(470, 475);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(17), ColumnCount = 2, RowCount = skills.Length + 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var intro = Theme.Label("全域快捷鍵可與遊戲共用，可搭配 Ctrl、Alt、Shift。\n支援英數字、F 鍵、數字鍵盤、Ins、Del、Home、End。\n也支援方向鍵及 Page Up、Page Down。", Theme.Muted);
            intro.Margin = new Padding(0, 4, 0, 10);
            layout.Controls.Add(intro, 0, 0);
            layout.SetColumnSpan(intro, 2);
            buttons = skills.Select((skill, index) =>
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / skills.Length));
                layout.Controls.Add(Theme.Label(skill.Name, Theme.Text), 0, index + 1);
                var button = Theme.Button("", () =>
                {
                    capturing = index;
                    feedback.Text = "請按新快捷鍵。Esc 取消這次輸入。";
                    ShowBindings();
                });
                button.Dock = DockStyle.Fill;
                layout.Controls.Add(button, 1, index + 1);
                return button;
            }).ToArray();

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
            layout.Controls.Add(feedback, 0, skills.Length + 1);
            layout.SetColumnSpan(feedback, 2);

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
                capturing = -1;
                feedback.Text = "";
                ShowBindings();
            }));
            layout.Controls.Add(actions, 0, skills.Length + 2);
            layout.SetColumnSpan(actions, 2);
            Controls.Add(layout);
            ShowBindings();
        }

        private void ShowBindings()
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].Text = i == capturing ? "等待輸入…" : Hotkeys.Name(Bindings[i]);
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if (capturing < 0) return base.ProcessCmdKey(ref message, keyData);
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
