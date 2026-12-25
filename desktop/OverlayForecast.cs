using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Artale.Desktop
{
    internal sealed class OverlayForecastSwitch : Control
    {
        private bool pressed;
        private int pressX;
        private bool hasDragged;
        public bool Checked { get; private set; }
        public event Action<bool> ChangeRequested;

        public OverlayForecastSwitch()
        {
            AccessibleName = "浮窗出招順序";
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleDescription = "向右滑開啟，向左滑關閉，也可按空白鍵切換。";
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        }

        public void SetChecked(bool value)
        {
            Checked = value;
            AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
            Invalidate();
        }

        protected override AccessibleObject CreateAccessibilityInstance() => new ForecastAccessibleObject(this);

        private sealed class ForecastAccessibleObject : ControlAccessibleObject
        {
            private readonly OverlayForecastSwitch toggle;
            public ForecastAccessibleObject(OverlayForecastSwitch toggle) : base(toggle) => this.toggle = toggle;
            public override AccessibleStates State => base.State | (toggle.Checked ? AccessibleStates.Checked : AccessibleStates.None);
            public override string DefaultAction => toggle.Checked ? "關閉出招順序" : "開啟出招順序";
            public override void DoDefaultAction() => toggle.Request(!toggle.Checked);
        }

        private void Request(bool value)
        {
            if (value != Checked) ChangeRequested?.Invoke(value);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            pressed = true;
            hasDragged = false;
            pressX = e.X;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!pressed) return;
            hasDragged |= Math.Abs(e.X - pressX) >= LogicalToDeviceUnits(4);
            if (hasDragged) Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!pressed || e.Button != MouseButtons.Left) return;
            pressed = false;
            Capture = false;
            Invalidate();
            int dx = e.X - pressX;
            if (hasDragged || Math.Abs(dx) >= LogicalToDeviceUnits(4)) Request(dx == 0 ? Checked : dx > 0);
            else if (ClientRectangle.Contains(e.Location)) Request(!Checked);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (Capture || !pressed) return;
            pressed = false;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                Request(e.KeyCode == Keys.Space ? !Checked : e.KeyCode == Keys.Right);
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 4 || Height < 4) return;
            bool on = pressed && hasDragged ? PointToClient(Cursor.Position).X > pressX : Checked;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new Rectangle(1, 2, Width - 3, Height - 5);
            int margin = LogicalToDeviceUnits(3);
            int dot = Math.Max(2, track.Height - 2 * margin);
            int dotX = on ? track.Right - margin - dot : track.Left + margin;
            using (var outline = Theme.Rounded(track, track.Height / 2))
            using (var fill = new SolidBrush(on ? Theme.Accent : Theme.Panel))
            using (var border = new Pen(Focused ? Theme.Text : Color.FromArgb(104, 76, 94)))
            using (var thumb = new SolidBrush(on ? Theme.Background : Theme.Muted))
            {
                g.FillPath(fill, outline);
                g.DrawPath(border, outline);
                g.FillEllipse(thumb, dotX, track.Top + margin, dot, dot);
            }

            var arrowArea = new Rectangle(on ? track.Left + margin : dotX + dot, track.Top,
                Math.Max(0, track.Width - margin * 2 - dot), track.Height);
            TextRenderer.DrawText(g, on ? "‹" : "›", Font, arrowArea, on ? Theme.Background : Theme.Muted,
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class OverlayForecast : Control
    {
        private readonly Bitmap[] icons = BossOrderWindow.LoadSkillIcons();
        private readonly Stopwatch motion = new Stopwatch();
        private readonly Timer animation = new Timer { Interval = 20 };
        private readonly float[] previousSlots = new float[TimerState.BossSkillCount];
        private int[] order = Array.Empty<int>();
        private bool vertical;
        private const int MotionMilliseconds = 140;

        public OverlayForecast()
        {
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "目前沒有已啟動的 BOSS 招式倒數";
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            animation.Tick += (sender, args) =>
            {
                if (!Visible || motion.ElapsedMilliseconds >= MotionMilliseconds) animation.Stop();
                Invalidate();
            };
        }

        public void SetVertical(bool value)
        {
            if (vertical == value) return;
            vertical = value;
            motion.Reset();
            animation.Stop();
            Invalidate();
        }

        public void SetOrder(int[] next)
        {
            if (order.SequenceEqual(next)) return;
            var origins = new float[previousSlots.Length];
            for (int slot = 0; slot < order.Length; slot++) origins[order[slot]] = AnimatedSlot(slot);
            for (int slot = 0; slot < next.Length; slot++)
                previousSlots[next[slot]] = Array.IndexOf(order, next[slot]) < 0 ? slot : origins[next[slot]];

            order = next;
            AccessibleName = order.Length == 0 ? "目前沒有已啟動的 BOSS 招式倒數"
                : "預計出招順序，" + string.Join("，", order.Select(BossOrderWindow.SkillName));
            motion.Restart();
            animation.Enabled = order.Length > 1 && Visible && SystemInformation.IsMenuAnimationEnabled;
            Invalidate();
        }

        private float AnimatedSlot(int slot)
        {
            if (!animation.Enabled) return slot;
            float rest = 1f - Math.Min(1f, motion.ElapsedMilliseconds / (float)MotionMilliseconds);
            return slot + (previousSlots[order[slot]] - slot) * rest * rest;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (order.Length == 0 || Width < 4 || Height < 4) return;

            int length = vertical ? Height : Width;
            int cross = vertical ? Width : Height;
            int padding = LogicalToDeviceUnits(4);
            int arrow = order.Length == 1 ? 0 : Math.Min(LogicalToDeviceUnits(14), length / (order.Length * 2));
            int icon = Math.Min(LogicalToDeviceUnits(24), Math.Min(cross - 2 * padding,
                (length - 2 * padding - (order.Length - 1) * arrow) / order.Length));
            if (icon <= 0) return;
            int start = (length - order.Length * icon - (order.Length - 1) * arrow) / 2;
            int across = (cross - icon) / 2;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            using (var border = new Pen(Theme.Accent, LogicalToDeviceUnits(2)))
            using (var pen = new Pen(Theme.Muted, Math.Max(1, LogicalToDeviceUnits(1))) { EndCap = LineCap.ArrowAnchor })
            {
                for (int i = 0; i < order.Length - 1; i++)
                {
                    int edge = start + i * (icon + arrow) + icon;
                    int middle = cross / 2;
                    if (arrow < 5) continue;
                    int stem = edge + 2;
                    int tip = edge + arrow - 2;
                    if (vertical) g.DrawLine(pen, middle, stem, middle, tip);
                    else g.DrawLine(pen, stem, middle, tip, middle);
                }

                for (int slot = order.Length - 1; slot >= 0; slot--)
                {
                    int along = start + (int)Math.Round(AnimatedSlot(slot) * (icon + arrow));
                    var bounds = vertical ? new Rectangle(across, along, icon, icon) : new Rectangle(along, across, icon, icon);
                    g.DrawImage(icons[order[slot]], bounds);
                    if (slot == 0)
                    {
                        bounds.Inflate(1, 1);
                        using (var outline = Theme.Rounded(bounds, padding))
                            g.DrawPath(border, outline);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animation.Dispose();
                foreach (var icon in icons) icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
