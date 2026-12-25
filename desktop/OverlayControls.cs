using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Artale.Desktop
{
    internal sealed class MenuColors : ProfessionalColorTable
    {
        private static readonly Color Border = Color.FromArgb(104, 71, 94);
        private static readonly Color Selected = Color.FromArgb(78, 49, 67);
        public override Color ToolStripDropDownBackground => Theme.Panel;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Border;
        public override Color MenuItemSelected => Selected;
        public override Color ImageMarginGradientBegin => Theme.Panel;
        public override Color ImageMarginGradientMiddle => Theme.Panel;
        public override Color ImageMarginGradientEnd => Theme.Panel;
        public override Color CheckBackground => Selected;
        public override Color CheckSelectedBackground => Selected;
    }

    internal sealed class OverlayOpacitySlider : Control
    {
        public const int Minimum = 30;
        public const int Maximum = 100;
        private int value = Maximum;

        public event EventHandler ValueChanged;

        public OverlayOpacitySlider()
        {
            AccessibleName = "浮窗不透明度";
            AccessibleRole = AccessibleRole.Slider;
            TabStop = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int Value
        {
            get => value;
            set
            {
                int bounded = Math.Max(Minimum, Math.Min(Maximum, value));
                if (this.value == bounded) return;
                this.value = bounded;
                Invalidate();
                if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private int LabelWidth => TextRenderer.MeasureText("100%", Font).Width;
        private int TrackStart => LogicalToDeviceUnits(8);
        private int SliderChromeWidth => TrackStart + LabelWidth + LogicalToDeviceUnits(11);
        private int TrackLength => Math.Max(1, Width - SliderChromeWidth);

        public int MinimumUsableWidth => SliderChromeWidth + LogicalToDeviceUnits(30);

        protected override AccessibleObject CreateAccessibilityInstance() => new SliderAccessibleObject(this);

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 4 || Height < 4) return;
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var outline = Theme.Rounded(new Rectangle(1, 1, Width - 3, Height - 3), LogicalToDeviceUnits(8)))
            using (var fill = new SolidBrush(Theme.Panel))
            using (var border = new Pen(Focused || Capture ? Theme.Accent : Color.FromArgb(101, 69, 92)))
            {
                g.FillPath(fill, outline);
                g.DrawPath(border, outline);
            }

            int middle = Height / 2;
            int thumb = TrackStart + TrackLength * (value - Minimum) / (Maximum - Minimum);
            using (var track = new Pen(Color.FromArgb(93, 65, 89), LogicalToDeviceUnits(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var active = new Pen(Theme.Accent, LogicalToDeviceUnits(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var knob = new SolidBrush(Theme.Accent))
            {
                g.DrawLine(track, TrackStart, middle, TrackStart + TrackLength, middle);
                g.DrawLine(active, TrackStart, middle, thumb, middle);
                int radius = LogicalToDeviceUnits(4);
                g.FillEllipse(knob, thumb - radius, middle - radius, radius * 2, radius * 2);
            }
            var label = new Rectangle(TrackStart + TrackLength + LogicalToDeviceUnits(5), 0,
                LabelWidth, Height);
            TextRenderer.DrawText(g, $"{value}%", Font, label, Theme.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            Capture = true;
            SetPosition(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Capture) SetPosition(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) Capture = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        private void SetPosition(int x) => Value = Minimum +
            (int)Math.Round((x - TrackStart) * (Maximum - Minimum) / (double)TrackLength);

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                case Keys.Home: case Keys.End:
                    return true;
                default: return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: Value -= 5; break;
                case Keys.Right: case Keys.Up: Value += 5; break;
                case Keys.Home: Value = Minimum; break;
                case Keys.End: Value = Maximum; break;
                default: return;
            }
            e.SuppressKeyPress = true;
        }

        private sealed class SliderAccessibleObject : ControlAccessibleObject
        {
            private readonly OverlayOpacitySlider slider;

            public SliderAccessibleObject(OverlayOpacitySlider slider) : base(slider) => this.slider = slider;

            public override string Value
            {
                get => $"{slider.Value}%";
                set
                {
                    if (int.TryParse(value?.TrimEnd('%'), out int percent)) slider.Value = percent;
                }
            }
        }
    }

    internal abstract class OverlayVisualWindow : Form
    {
        protected OverlayVisualWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int transparent = 0x20;
                const int noActivate = 0x08000000;
                var parameters = base.CreateParams;
                parameters.ExStyle |= transparent | noActivate;
                return parameters;
            }
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            // The owner supplies the exact screen bounds after laying out its cards.
            e.Cancel = true;
            base.OnDpiChanged(e);
        }
    }

    // The input window fades independently. This owned window keeps only the timer readouts opaque.
    internal sealed class OverlayReadoutWindow : OverlayVisualWindow
    {
        private readonly Control grid;

        public OverlayReadoutWindow(Control grid)
        {
            this.grid = grid;
            BackColor = Color.FromArgb(23, 17, 28);
            TransparencyKey = BackColor;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            foreach (Control control in grid.Controls)
            {
                if (!(control is SkillCard card) || !e.ClipRectangle.IntersectsWith(card.Bounds)) continue;
                var state = e.Graphics.Save();
                e.Graphics.SetClip(card.Bounds, CombineMode.Intersect);
                e.Graphics.TranslateTransform(card.Left, card.Top);
                card.DrawOverlayReadout(e.Graphics);
                e.Graphics.Restore(state);
            }
        }
    }

    internal sealed class OverlayLiftWindow : OverlayVisualWindow
    {
        private readonly Bitmap cardImage;

        public OverlayLiftWindow(Bitmap cardImage)
        {
            this.cardImage = cardImage;
            Opacity = .96;
            ClientSize = cardImage.Size;
            Theme.ClipCorners(this, 10);
        }

        protected override void OnPaint(PaintEventArgs e) => e.Graphics.DrawImageUnscaled(cardImage, Point.Empty);

        protected override void Dispose(bool disposing)
        {
            if (disposing) cardImage.Dispose();
            base.Dispose(disposing);
        }
    }
}
