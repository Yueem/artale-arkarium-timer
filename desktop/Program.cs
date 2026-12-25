using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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
            Color.FromArgb(160, 223, 250), Color.FromArgb(255, 163, 139), Color.FromArgb(255, 218, 130),
            Color.FromArgb(182, 218, 198), Color.FromArgb(166, 218, 139), Color.FromArgb(255, 169, 97)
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

        public static ContextMenuStrip CreateMenu() => new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new MenuColors()),
            ForeColor = Text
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
        private readonly PoisonMist poisonMist;
        private readonly bool compact;
        private readonly int index;
        private Font titleFont;
        private Font compactDetailFont;
        private Font overlayNumberFont;
        private float activeTextScale;
        private float poisonMistTextScale;
        private Font poisonMistFont;
        private OverlayArrangement activeFontArrangement;
        private readonly Bitmap skillIcon;
        private readonly Font[] numberFonts;
        private OverlayArrangement arrangement;
        public OverlayArrangement Arrangement
        {
            get => arrangement;
            set
            {
                if (arrangement == value) return;
                arrangement = value;
                InvalidateReadout();
            }
        }
        private const TextFormatFlags CardText = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping |
            TextFormatFlags.PreserveGraphicsTranslateTransform;
        private string previousLabel;
        private int[] poisonCooldowns = Array.Empty<int>();
        private bool reorderMode;
        private float iconAngle;
        private Bitmap readoutBitmap;
        private bool readoutDirty = true;
        private int readoutDpi;
        private bool lifted;
        private bool validDrop;

        public int SkillIndex => index;
        public bool UseSeparateReadout { get; set; }
        public event EventHandler ReadoutChanged;

        public void SetReorderMode(bool enabled)
        {
            reorderMode = enabled;
            Cursor = enabled ? Cursors.SizeAll : Cursors.Default;
            if (!enabled) SetIconTilt(0);
        }

        public void SetIconTilt(float degrees)
        {
            if (iconAngle == degrees) return;
            iconAngle = degrees;
            Invalidate();
        }

        private void InvalidateReadout()
        {
            readoutDirty = true;
            Invalidate();
            ReadoutChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ShowDropSlot(bool visible, bool valid)
        {
            if (lifted == visible && validDrop == valid) return;
            lifted = visible;
            validDrop = valid;
            InvalidateReadout();
        }

        public SkillCard(Skill skill, int index, bool compact, Action start)
        {
            this.skill = skill;
            this.index = index;
            this.compact = compact;
            poisonMist = skill as PoisonMist;
            bool framedScreenshot = index >= TimerState.PoisonMistIndex;
            string extension = framedScreenshot ? "jpg" : "png";
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"SkillIcon.f{index + 1}.{extension}"))
            using (var bitmap = new Bitmap(stream))
            {
                // These two uploads include the gray game UI outside the original 76px icon frame.
                skillIcon = framedScreenshot
                    ? bitmap.Clone(new Rectangle(poisonMist != null ? 8 : 7, 6, 76, 76), PixelFormat.Format32bppPArgb)
                    : new Bitmap(bitmap);
            }
            titleFont = new Font("Microsoft JhengHei UI", compact ? 9.5f : 12, FontStyle.Bold);
            numberFonts = compact ? Array.Empty<Font>() : new[] { 32, 25, 20, 15, 12 }
                .Select(size => new Font("Consolas", size, FontStyle.Bold)).ToArray();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            if (!compact)
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor, true);
                SetStyle(ControlStyles.Opaque, false);
                BackColor = Color.Transparent;
            }
            Dock = DockStyle.Fill;
            Margin = new Padding(4);
            Click += (sender, args) => start();
            RefreshState();
        }

        private string shortcut = "";
        private bool inverted;

        public void RefreshState(string key = null, long now = 0)
        {
            if (key != null) shortcut = key;
            if (poisonMist != null)
            {
                poisonCooldowns = poisonMist.Cooldowns(now);
                string timers = string.Join("、", poisonCooldowns);
                string stockLabel = $"毒霧，庫存 {poisonMist.Available}／{poisonMist.Capacity}，回充秒數 {timers}，{shortcut}";
                if (previousLabel != stockLabel)
                {
                    AccessibleName = previousLabel = stockLabel;
                    InvalidateReadout();
                }
                return;
            }
            string name = compact ? skill.CompactName : skill.Name;
            string status = compact && (skill.IsIdle || skill.Remaining == 0 || (skill.Running && skill.Remaining > 10))
                ? "" : $"，{skill.Status}";
            string label = $"{name}，{skill.Remaining} 秒{status}，{shortcut}";
            bool nextInverted = skill.InvertReadout(now);
            if (previousLabel == label && inverted == nextInverted) return;
            if (previousLabel != label) AccessibleName = previousLabel = label;
            inverted = nextInverted;
            InvalidateReadout();
        }

        protected override void OnClick(EventArgs e)
        {
            if (!reorderMode) base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e) => DrawCard(e.Graphics, false);

        public void DrawOverlayReadout(Graphics graphics, Color transparencyKey)
        {
            if (Width <= 0 || Height <= 0 || lifted) return;
            if (readoutBitmap == null || readoutBitmap.Size != ClientSize || readoutDpi != DeviceDpi)
            {
                readoutBitmap?.Dispose();
                readoutBitmap = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
                readoutDpi = DeviceDpi;
                readoutBitmap.SetResolution(readoutDpi, readoutDpi);
                readoutDirty = true;
            }

            if (readoutDirty)
            {
                // Render GDI text in card-local coordinates before compositing the opaque readout layer.
                using (var buffer = Graphics.FromImage(readoutBitmap))
                {
                    buffer.Clear(transparencyKey);
                    DrawCard(buffer, true);
                }
                readoutDirty = false;
            }
            graphics.DrawImageUnscaled(readoutBitmap, Location);
        }

        public Bitmap CaptureLiftedCard()
        {
            var image = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            image.SetResolution(DeviceDpi, DeviceDpi);
            using (var graphics = Graphics.FromImage(image)) DrawCard(graphics, false, true);
            return image;
        }

        private void DrawCard(Graphics g, bool readoutOnly, bool liftImage = false)
        {
            bool drawReadout = readoutOnly || liftImage || !UseSeparateReadout;
            int width = ClientSize.Width, height = ClientSize.Height;
            if (width < 40 || height < (compact ? 34 : 45)) return;
            if (lifted && !liftImage)
            {
                if (!readoutOnly)
                {
                    g.Clear(Theme.Background);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var outline = Theme.Rounded(new Rectangle(2, 2, width - 5, height - 5), 10))
                    using (var fill = new SolidBrush(Theme.Panel))
                    using (var stroke = new Pen(validDrop ? Theme.Accent : Theme.Muted, LogicalToDeviceUnits(2)))
                    {
                        stroke.DashStyle = DashStyle.Dash;
                        g.FillPath(fill, outline);
                        g.DrawPath(stroke, outline);
                    }
                }
                return;
            }
            bool imminent = skill.Imminent;
            bool due = skill.Remaining == 0;
            Color tone = Theme.SkillColors[index];
            Color accent = imminent || due ? Theme.Accent : tone;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (compact && !readoutOnly) g.Clear(Theme.Background);
            var bounds = new Rectangle(1, 1, width - 3, height - 3);
            Color fillStart = imminent ? Color.FromArgb(86, 44, 38) : Color.FromArgb(47, 36, 51);
            Color fillEnd = Theme.Background;
            if (!compact)
            {
                fillStart = Color.FromArgb(228, fillStart);
                fillEnd = Color.FromArgb(218, fillEnd);
            }
            if (!readoutOnly)
            {
                using (var outline = Theme.Rounded(bounds, compact ? 10 : 13))
                using (var fill = new LinearGradientBrush(bounds, fillStart, fillEnd, 32f))
                using (var border = new Pen(liftImage ? Theme.Accent : Focused || skill.Running || due ? accent : Color.FromArgb(79, 58, 77),
                    liftImage ? LogicalToDeviceUnits(2) : 1))
                {
                    g.FillPath(fill, outline);
                    g.DrawPath(border, outline);
                }
            }

            if (poisonMist != null)
            {
                DrawPoisonMist(g, tone, readoutOnly, drawReadout, liftImage);
                return;
            }

            var layout = new CardLayout(ClientSize, DeviceDpi, compact, Arrangement);
            if (compact) UpdateOverlayFonts(layout.TextScale);
            var title = layout.Title;
            if (!compact) title.Width = Math.Max(0, title.Width - LogicalToDeviceUnits(30));
            if (!readoutOnly && layout.Symbol.Width > 0)
            {
                var symbol = layout.Symbol;
                var iconState = BeginIconRotation(g, symbol, liftImage);
                bool isSmokeBomb = index == TimerState.SmokeBombIndex;
                int radius = isSmokeBomb ? Math.Max(1, Math.Min(symbol.Width, symbol.Height) / 5) : 7;
                using (var path = Theme.Rounded(symbol, radius))
                using (var brush = new SolidBrush(Color.FromArgb(37, tone)))
                using (var stroke = new Pen(Color.FromArgb(95, tone)))
                {
                    g.FillPath(brush, path);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (isSmokeBomb)
                    {
                        // Round the supplied sprite at its displayed size without altering the original pixels.
                        DrawRoundedSkillIcon(g, symbol, path);
                    }
                    g.DrawPath(stroke, path);
                }
                if (!isSmokeBomb) DrawSkillIcon(g, symbol);
                if (iconState != null) g.Restore(iconState);
            }
            Font detailFont = compactDetailFont ?? Font;
            Color statusColor = skill.Running || due ? accent : Theme.Muted;
            string displayedName = layout.Narrow ? skill.NarrowName : compact ? skill.CompactName : skill.Name;
            Font nameFont = layout.Narrow ? detailFont : titleFont;
            if (compact && drawReadout)
            {
                bool stopped = !skill.Running && !skill.IsIdle && !due;
                string description = stopped ? (layout.Narrow ? "停" : "已停止") : "";
                DrawSkillHeading(g, title, displayedName, nameFont, description, detailFont,
                    statusColor, LogicalToDeviceUnits(layout.Narrow ? 2 : 5), tone);
            }
            else if (!compact)
            {
                TextRenderer.DrawText(g, displayedName, nameFont, title, Theme.Text, CardText);
            }

            var alignment = layout.Stacked ? TextFormatFlags.HorizontalCenter :
                compact ? TextFormatFlags.Right : TextFormatFlags.Left;
            var readout = layout.Number;
            Color secondsColor = imminent ? accent : compact ? NeonText(tone) : Theme.Text;
            if (drawReadout && inverted && readout.Width > LogicalToDeviceUnits(6) && readout.Height > LogicalToDeviceUnits(6))
            {
                using (var path = Theme.Rounded(readout, LogicalToDeviceUnits(5)))
                using (var fill = new SolidBrush(Theme.Accent))
                    g.FillPath(fill, path);
                secondsColor = Theme.Background;
            }
            float secondsSize = drawReadout ? DrawRemaining(g, readout, secondsColor, alignment) : 0;
            if (drawReadout && layout.Shortcut.Width > 0 && layout.Shortcut.Height > 0)
            {
                if (compact && Arrangement == OverlayArrangement.Horizontal && secondsSize > 0)
                {
                    using (var proportional = new Font(detailFont.FontFamily, Math.Max(5, secondsSize * .30f), detailFont.Style))
                        DrawShortcut(g, layout, proportional, accent);
                }
                else DrawShortcut(g, layout, detailFont, accent);
            }
            if (!compact && !imminent && layout.Status.Height > 0)
            {
                string status = skill.Status;
                if (due && TextRenderer.MeasureText(g, status, detailFont, Size.Empty, TextFormatFlags.NoPadding).Width > layout.Status.Width)
                    status = "等待出招";
                TextRenderer.DrawText(g, status, detailFont, layout.Status,
                    statusColor, CardText | TextFormatFlags.Right);
            }
            if (readoutOnly) return;
            var track = layout.Track;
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

        private void DrawPoisonMist(Graphics graphics, Color tone, bool readoutOnly, bool drawReadout, bool liftImage)
        {
            float scale = CardLayout.PoisonMistTextScale(ClientSize, DeviceDpi, compact, Arrangement);
            if (poisonMistFont == null || poisonMistTextScale != scale)
            {
                poisonMistFont?.Dispose();
                poisonMistFont = new Font(Font.FontFamily, Font.SizeInPoints * scale, Font.Style);
                poisonMistTextScale = scale;
            }

            int inset = LogicalToDeviceUnits(5);
            int ScaleText(int value) => Math.Max(1, (int)Math.Round(LogicalToDeviceUnits(value) * scale));
            int textHeight = Math.Min(ScaleText(compact ? 16 : 20), Math.Max(1, (ClientSize.Height - 2 * inset) / 4));
            int gap = LogicalToDeviceUnits(2);
            int width = ClientSize.Width - 2 * inset;
            int badgeSize = Math.Min(ScaleText(compact ? 14 : 18), textHeight);
            int badgeRight = ClientSize.Width - inset - (compact ? 0 : LogicalToDeviceUnits(38));
            var badge = new Rectangle(badgeRight - badgeSize, compact ? inset : LogicalToDeviceUnits(7), badgeSize, badgeSize);
            if (drawReadout)
            {
                using (var path = Theme.Rounded(badge, badgeSize / 2))
                using (var fill = new SolidBrush(Color.FromArgb(28, 49, 32)))
                using (var outline = new Pen(tone))
                {
                    graphics.FillPath(fill, path);
                    graphics.DrawPath(outline, path);
                }
                DrawFittedText(graphics, badge, poisonMist.Available.ToString(), poisonMistFont,
                    compact ? NeonText(tone) : Theme.Text, TextFormatFlags.HorizontalCenter);
            }

            int headerWidth = badge.Left - gap - inset;
            var heading = new Rectangle(inset, inset, headerWidth, textHeight);
            bool separateKey = headerWidth < ScaleText(92);
            int keyWidth = separateKey ? headerWidth : Math.Min(headerWidth / 2,
                TextRenderer.MeasureText(graphics, shortcut, poisonMistFont).Width + 2 * gap);
            int titleRight = separateKey ? heading.Right : heading.Right - keyWidth - gap;
            int iconSize = Math.Min(textHeight, headerWidth / 4);
            int titleLeft = heading.Left;
            if (iconSize > 0)
            {
                var icon = new Rectangle(heading.Left, heading.Top + (textHeight - iconSize) / 2, iconSize, iconSize);
                if (!readoutOnly)
                {
                    var iconState = BeginIconRotation(graphics, icon, liftImage);
                    DrawSkillIcon(graphics, icon);
                    if (iconState != null) graphics.Restore(iconState);
                }
                titleLeft = icon.Right + gap;
            }
            var title = new Rectangle(titleLeft, heading.Top, Math.Max(0, titleRight - titleLeft), textHeight);
            if (!drawReadout) return;

            DrawFittedText(graphics, title, skill.Name, poisonMistFont, compact ? NeonText(tone) : Theme.Text, TextFormatFlags.Left);
            var key = new Rectangle(heading.Right - keyWidth, separateKey ? heading.Bottom : heading.Top, keyWidth, textHeight);
            DrawFittedShortcut(graphics, key, poisonMistFont, tone);

            int slotCount = Math.Max(poisonMist.Capacity, poisonCooldowns.Length);
            int columns = Math.Min(slotCount, width >= LogicalToDeviceUnits(240) ? 6 : width >= LogicalToDeviceUnits(92) ? 3 : 2);
            int timerTop = key.Bottom + gap;
            int height = Math.Max(0, ClientSize.Height - timerTop - inset);
            var area = new Size(width, height);
            using (var fill = new SolidBrush(Color.FromArgb(34, 27, 36)))
            {
                for (int i = 0; i < slotCount; i++)
                {
                    var slot = OverlayLayout.CardBounds(area, slotCount, columns, i);
                    slot.Offset(inset, timerTop);
                    slot.Inflate(-gap, -gap);
                    if (slot.Width <= 0 || slot.Height <= 0) continue;
                    using (var path = Theme.Rounded(slot, gap)) graphics.FillPath(fill, path);
                    bool active = i < poisonCooldowns.Length;
                    string text = active ? poisonCooldowns[i].ToString() : "–";
                    DrawFittedText(graphics, slot, text, poisonMistFont, active ? (compact ? NeonText(tone) : tone) : Theme.Muted, TextFormatFlags.HorizontalCenter);
                }
            }
        }

        private GraphicsState BeginIconRotation(Graphics graphics, Rectangle bounds, bool liftImage)
        {
            if (iconAngle == 0 || liftImage) return null;
            var state = graphics.Save();
            float x = bounds.Left + bounds.Width / 2f;
            float y = bounds.Top + bounds.Height / 2f;
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform(iconAngle);
            graphics.TranslateTransform(-x, -y);
            return state;
        }

        private void DrawSkillIcon(Graphics graphics, Rectangle bounds)
        {
            if (index < TimerState.PoisonMistIndex)
            {
                graphics.DrawImage(skillIcon, bounds);
                return;
            }

            var previousInterpolation = graphics.InterpolationMode;
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            int radius = Math.Max(1, Math.Min(bounds.Width, bounds.Height) / 5);
            using (var path = Theme.Rounded(bounds, radius)) DrawRoundedSkillIcon(graphics, bounds, path);
            graphics.InterpolationMode = previousInterpolation;
        }

        private void DrawRoundedSkillIcon(Graphics graphics, Rectangle bounds, GraphicsPath path)
        {
            using (var art = new TextureBrush(skillIcon, WrapMode.Clamp))
            using (var scale = new Matrix(bounds.Width / (float)skillIcon.Width, 0, 0,
                bounds.Height / (float)skillIcon.Height, bounds.Left, bounds.Top))
            {
                art.Transform = scale;
                graphics.FillPath(art, path);
            }
        }

        private static void DrawSkillHeading(Graphics graphics, Rectangle bounds, string name, Font nameFont,
            string description, Font descriptionFont, Color statusColor, int gap, Color tone)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            if (description.Length == 0) gap = 0;
            if (bounds.Width <= gap) return;
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping |
                TextFormatFlags.PreserveGraphicsTranslateTransform;
            var unlimited = new Size(int.MaxValue, int.MaxValue);
            int Measure(string text, Font font) => text.Length == 0 ? 0 :
                TextRenderer.MeasureText(graphics, text, font, unlimited, flags).Width + 2;

            int nameWidth = Measure(name, nameFont);
            int descriptionWidth = Measure(description, descriptionFont);
            if (nameWidth + gap + descriptionWidth <= bounds.Width)
            {
                var heading = CardLayout.SplitHeading(bounds, nameWidth, descriptionWidth, gap);
                DrawOutlinedText(graphics, name, nameFont, heading.Name, NeonText(tone), flags);
                if (description.Length > 0)
                    DrawOutlinedText(graphics, description, descriptionFont, heading.Description, statusColor, flags);
                return;
            }

            float scale = (bounds.Width - gap) / (float)(nameWidth + descriptionWidth);
            using (var fittedName = new Font(nameFont.FontFamily, Math.Max(1, nameFont.SizeInPoints * scale * .94f), nameFont.Style))
            using (var fittedStatus = new Font(descriptionFont.FontFamily, Math.Max(1, descriptionFont.SizeInPoints * scale * .94f), descriptionFont.Style))
            {
                var heading = CardLayout.SplitHeading(bounds, Measure(name, fittedName), Measure(description, fittedStatus), gap);
                DrawOutlinedText(graphics, name, fittedName, heading.Name, NeonText(tone), flags);
                if (description.Length > 0)
                    DrawOutlinedText(graphics, description, fittedStatus, heading.Description, statusColor, flags);
            }
        }

        private void DrawShortcut(Graphics graphics, CardLayout layout, Font font, Color color)
        {
            int keyWidth = Math.Min(layout.Shortcut.Width,
                TextRenderer.MeasureText(graphics, shortcut, font).Width + LogicalToDeviceUnits(8));
            int left = layout.Stacked ? layout.Shortcut.Left + (layout.Shortcut.Width - keyWidth) / 2 :
                compact ? layout.Shortcut.Left : layout.Shortcut.Right - keyWidth;
            var bounds = new Rectangle(left, layout.Shortcut.Y, keyWidth, layout.Shortcut.Height);
            using (var path = Theme.Rounded(bounds, 5))
            using (var fill = new SolidBrush(Color.FromArgb(24, 18, 29)))
                graphics.FillPath(fill, path);
            DrawFittedShortcut(graphics, bounds, font, color);
        }

        private void DrawFittedShortcut(Graphics graphics, Rectangle bounds, Font font, Color color) =>
            DrawFittedText(graphics, bounds, shortcut, font, color, TextFormatFlags.HorizontalCenter);

        private void DrawFittedText(Graphics graphics, Rectangle bounds, string text, Font font, Color color,
            TextFormatFlags alignment)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0 || text.Length == 0) return;
            var flags = CardText | alignment;
            Size measured = TextRenderer.MeasureText(graphics, text, font, new Size(int.MaxValue, int.MaxValue), flags);
            if (measured.Width <= bounds.Width && measured.Height <= bounds.Height)
            {
                DrawCardText(graphics, text, font, bounds, color, flags);
                return;
            }

            float scale = Math.Min(bounds.Width / (float)Math.Max(1, measured.Width),
                bounds.Height / (float)Math.Max(1, measured.Height));
            float adjustedSize = Math.Max(4, font.SizeInPoints * scale * .94f);
            using (var fitted = new Font(font.FontFamily, adjustedSize, font.Style))
                DrawCardText(graphics, text, fitted, bounds, color, flags);
        }

        private static Color NeonText(Color tone) =>
            Color.FromArgb((tone.R + 255) / 2, (tone.G + 255) / 2, (tone.B + 255) / 2);

        private void DrawCardText(Graphics graphics, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            if (compact && color != Theme.Background)
                DrawOutlinedText(graphics, text, font, bounds, color, flags);
            else
                TextRenderer.DrawText(graphics, text, font, bounds, color, flags);
        }

        private static void DrawOutlinedText(Graphics graphics, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            const TextFormatFlags outlineFlags = TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform;
            var shadow = Color.FromArgb(24, 18, 29);
            var edge = bounds;
            edge.Offset(-1, 0);
            TextRenderer.DrawText(graphics, text, font, edge, shadow, flags | outlineFlags);
            edge.Offset(2, 0);
            TextRenderer.DrawText(graphics, text, font, edge, shadow, flags | outlineFlags);
            edge.Offset(-1, 1);
            TextRenderer.DrawText(graphics, text, font, edge, shadow, flags | outlineFlags);
            edge.Offset(0, -2);
            TextRenderer.DrawText(graphics, text, font, edge, shadow, flags | outlineFlags);
            TextRenderer.DrawText(graphics, text, font, bounds, color, flags | outlineFlags);
        }

        private void UpdateOverlayFonts(float scale)
        {
            if (activeTextScale == scale && activeFontArrangement == Arrangement) return;
            activeTextScale = scale;
            activeFontArrangement = Arrangement;

            titleFont.Dispose();
            compactDetailFont?.Dispose();
            overlayNumberFont?.Dispose();
            titleFont = new Font("Microsoft JhengHei UI", 9.5f * scale, FontStyle.Bold);
            compactDetailFont = new Font("Microsoft JhengHei UI", 8.5f * scale);
            float numberSize = Arrangement == OverlayArrangement.Horizontal ? 31 : 38;
            overlayNumberFont = new Font("Consolas", numberSize * scale, FontStyle.Bold);
        }

        private float DrawRemaining(Graphics graphics, Rectangle bounds, Color color, TextFormatFlags alignment)
        {
            if (bounds.Width < 1 || bounds.Height < 1) return 0;
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping |
                TextFormatFlags.PreserveGraphicsTranslateTransform;
            flags |= alignment;
            var unconstrained = new Size(int.MaxValue, int.MaxValue);
            string remaining = skill.Remaining.ToString();
            // Use the same font throughout the countdown, including as it drops below 100 and 10.
            const string sample = "888";
            foreach (var font in numberFonts)
            {
                Size fit = TextRenderer.MeasureText(graphics, sample, font, unconstrained, flags);
                if (fit.Width > bounds.Width || fit.Height > bounds.Height) continue;
                DrawCardText(graphics, remaining, font, bounds, color, flags);
                return font.SizeInPoints;
            }

            var smallest = compact ? overlayNumberFont : numberFonts[numberFonts.Length - 1];
            Size measured = TextRenderer.MeasureText(graphics, sample, smallest, unconstrained, flags);
            float scale = Math.Min(bounds.Width / (float)Math.Max(1, measured.Width),
                bounds.Height / (float)Math.Max(1, measured.Height));
            if (scale >= 1)
            {
                DrawCardText(graphics, remaining, smallest, bounds, color, flags);
                return smallest.SizeInPoints;
            }

            float adjustedSize = Math.Max(1, smallest.SizeInPoints * scale * .9f);
            using (var fitted = new Font(smallest.FontFamily, adjustedSize, smallest.Style))
                DrawCardText(graphics, remaining, fitted, bounds, color, flags);
            return adjustedSize;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                compactDetailFont?.Dispose();
                overlayNumberFont?.Dispose();
                skillIcon?.Dispose();
                readoutBitmap?.Dispose();
                poisonMistFont?.Dispose();
                foreach (var font in numberFonts) font.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class CaptionButton : Button
    {
        private readonly bool close;
        private bool hovered;

        public CaptionButton(bool close, Action click)
        {
            this.close = close;
            AccessibleName = close ? "關閉視窗" : "最小化";
            Size = new Size(36, 32);
            Margin = new Padding(2, 0, 2, 0);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Click += (sender, args) => click();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Panel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hovered || Focused)
            {
                using (var shape = Theme.Rounded(new Rectangle(1, 1, Width - 2, Height - 2), 7))
                using (var fill = new SolidBrush(close && hovered ? Color.FromArgb(134, 47, 59) : Color.FromArgb(72, 52, 69)))
                    g.FillPath(fill, shape);
            }
            float x = Width / 2f;
            float y = Height / 2f;
            float arm = LogicalToDeviceUnits(5);
            using (var pen = new Pen(Theme.Text, LogicalToDeviceUnits(2))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                if (close)
                {
                    g.DrawLine(pen, x - arm, y - arm, x + arm, y + arm);
                    g.DrawLine(pen, x + arm, y - arm, x - arm, y + arm);
                }
                else
                {
                    g.DrawLine(pen, x - arm, y + 3, x + arm, y + 3);
                }
            }
        }
    }

    internal sealed class EyeButton : Button
    {
        private readonly string skillName;
        private bool shown = true;
        private bool hovered;

        public EyeButton(string skillName, Action toggle)
        {
            this.skillName = skillName;
            Size = new Size(30, 25);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetShown(true);
            Click += (sender, args) => toggle();
            Resize += (sender, args) => Theme.ClipCorners(this, LogicalToDeviceUnits(6));
            Theme.ClipCorners(this, 6);
        }

        public void SetShown(bool value)
        {
            if (shown == value && AccessibleName != null) return;
            shown = value;
            AccessibleName = $"在浮窗{(shown ? "隱藏" : "顯示")}{skillName}";
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(hovered || Focused ? Color.FromArgb(83, 58, 75) : Theme.Panel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = Width / 2f, y = Height / 2f;
            float w = LogicalToDeviceUnits(9), h = LogicalToDeviceUnits(6);
            using (var outline = new GraphicsPath())
            using (var pen = new Pen(shown ? Theme.Accent : Theme.Muted, LogicalToDeviceUnits(1)))
            {
                outline.AddBezier(x-w, y, x-w/2, y-h, x+w/2, y-h, x+w, y);
                outline.AddBezier(x+w, y, x+w/2, y+h, x-w/2, y+h, x-w, y);
                outline.CloseFigure();
                g.DrawPath(pen, outline);
                float pupil = LogicalToDeviceUnits(2);
                g.DrawEllipse(pen, x-pupil, y-pupil, pupil*2, pupil*2);
                if (!shown) g.DrawLine(pen, x-w, y+h, x+w, y-h);
            }
        }
    }

    internal class TimerWindow : Form
    {
        protected readonly TimerState State;
        private readonly MainWindow main;
        protected readonly SkillCard[] Cards;
        private readonly Control[] cardTiles;
        private readonly EyeButton[] overlayEyes;
        protected readonly Label RunningSummary = Theme.Label("", Theme.Muted);
        private readonly Icon windowIcon = Theme.LoadIcon();

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr action, IntPtr parameter);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        protected TimerWindow(TimerState state, MainWindow main, bool compact)
        {
            State = state;
            this.main = main;
            Icon = windowIcon;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            Padding = new Padding(compact ? 8 : 5);
            Resize += (sender, args) =>
            {
                Theme.ClipCorners(this, LogicalToDeviceUnits(compact ? 16 : 19));
                Invalidate(true);
            };
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft JhengHei UI", 10);
            StartPosition = FormStartPosition.CenterScreen;
            Cards = state.Skills.Select((skill, i) => new SkillCard(skill, i, compact,
                () => Controller.StartSkill(i))).ToArray();
            cardTiles = Cards;
            if (!compact)
            {
                overlayEyes = new EyeButton[Cards.Length];
                cardTiles = Cards.Select((card, i) =>
                {
                    var tile = new Panel { Dock = DockStyle.Fill, Margin = card.Margin, BackColor = Color.Transparent };
                    var eye = new EyeButton(state.Skills[i].Name, () => Controller.ToggleOverlaySkill(i));
                    overlayEyes[i] = eye;
                    card.Margin = new Padding(0);
                    tile.Controls.Add(card);
                    tile.Controls.Add(eye);
                    tile.Resize += (sender, args) => eye.Location = new Point(
                        tile.ClientSize.Width - eye.Width - LogicalToDeviceUnits(9), LogicalToDeviceUnits(7));
                    eye.BringToFront();
                    return (Control)tile;
                }).ToArray();
            }
        }

        private MainWindow Controller => main ?? (MainWindow)this;

        protected void DragWindow(object sender, MouseEventArgs args)
        {
            if (args.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
        }

        protected Control TitleBar(string title, bool canMinimize)
        {
            var bar = new Panel { Height = 42, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 4, 3), BackColor = Theme.Panel };
            bar.Resize += (sender, args) => Theme.ClipCorners(bar, 10);
            bar.MouseDown += DragWindow;
            var brand = Theme.Label(title, Theme.Text);
            brand.Location = new Point(44, 10);
            brand.MouseDown += DragWindow;
            var icon = new PictureBox { Location = new Point(9, 7), Size = new Size(26, 26), SizeMode = PictureBoxSizeMode.Zoom };
            var image = windowIcon.ToBitmap();
            icon.Image = image;
            icon.Disposed += (sender, args) => image.Dispose();
            icon.MouseDown += DragWindow;
            bar.Controls.Add(brand);
            bar.Controls.Add(icon);

            var controls = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, Width = canMinimize ? 86 : 46, FlowDirection = FlowDirection.RightToLeft,
                BackColor = Theme.Panel, WrapContents = false, Padding = new Padding(0, 4, 3, 0)
            };
            controls.Controls.Add(new CaptionButton(true, Close));
            if (canMinimize)
                controls.Controls.Add(new CaptionButton(false, () => WindowState = FormWindowState.Minimized));
            bar.Controls.Add(controls);
            return bar;
        }

        protected void AddResizeGrip()
        {
            int size = LogicalToDeviceUnits(18);
            var grip = new Panel
            {
                Bounds = new Rectangle(ClientSize.Width - size - 3, ClientSize.Height - size - 3, size, size),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Cursor = Cursors.SizeNWSE,
                BackColor = Theme.Background,
                AccessibleName = "拖曳調整視窗大小"
            };
            grip.Paint += (sender, args) =>
            {
                var g = args.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(147, 109, 132)))
                {
                    for (int step = 5; step <= 11; step += 3)
                    {
                        int offset = LogicalToDeviceUnits(step);
                        int edge = grip.ClientSize.Width - LogicalToDeviceUnits(3);
                        g.DrawLine(pen, edge - offset, edge, edge, edge - offset);
                    }
                }
            };
            grip.MouseDown += (sender, args) =>
            {
                if (args.Button != MouseButtons.Left) return;
                ReleaseCapture();
                Point point = grip.PointToScreen(args.Location);
                IntPtr coordinates = new IntPtr((point.Y << 16) | (point.X & 0xffff));
                SendMessage(Handle, 0x00A1, (IntPtr)17, coordinates);
            };
            Controls.Add(grip);
            grip.BringToFront();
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

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            const int nonClientRenderingPolicy = 2;
            const int borderColor = 34;
            int disabled = 1;
            int noBorder = unchecked((int)0xFFFFFFFE);
            DwmSetWindowAttribute(Handle, nonClientRenderingPolicy, ref disabled, sizeof(int));
            DwmSetWindowAttribute(Handle, borderColor, ref noBorder, sizeof(int));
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
            const int calculateClientArea = 0x0083;
            const int paintNonClientArea = 0x0085;
            const int redrawClientOnResize = 0x0300;
            if (message.Msg == calculateClientArea)
            {
                // The custom frame changes shape with the window; redraw instead of copying old edge pixels.
                message.Result = message.WParam != IntPtr.Zero ? (IntPtr)redrawClientOnResize : IntPtr.Zero;
                return;
            }
            if (message.Msg == paintNonClientArea)
            {
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
            if (message.Msg != 0x0084 || WindowState != FormWindowState.Normal) return;
            int originalHit = (int)message.Result;
            if (originalHit != 1 && (originalHit < 10 || originalHit > 17)) return;
            long packed = message.LParam.ToInt64();
            Point point = PointToClient(new Point((short)(packed & 0xffff), (short)((packed >> 16) & 0xffff)));
            int hit = ResizeEdges.HitTest(point, ClientSize, Padding.Left, LogicalToDeviceUnits(29));
            if (hit != 1) message.Result = (IntPtr)hit;
        }

        protected TableLayoutPanel CardGrid(int columns)
        {
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
            ArrangeCards(grid, columns, cardTiles);
            return grid;
        }

        protected void ArrangeCards(TableLayoutPanel grid, int columns, Control[] tiles)
        {
            int rows = OverlayLayout.Rows(columns, tiles.Length);
            grid.SuspendLayout();
            try
            {
                grid.Controls.Clear();
                grid.ColumnStyles.Clear();
                grid.RowStyles.Clear();
                grid.ColumnCount = columns;
                grid.RowCount = rows;
                for (int i = 0; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
                for (int i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
                for (int i = 0; i < tiles.Length; i++)
                {
                    int column = i == TimerState.PoisonMistIndex ? 1 : i == TimerState.FlameInfernoIndex ? 0 : i % columns;
                    grid.Controls.Add(tiles[i], column, i / columns);
                    if (i == TimerState.PoisonMistIndex) grid.SetColumnSpan(tiles[i], columns - 1);
                }
            }
            finally { grid.ResumeLayout(true); }
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            key = Hotkeys.NormalizeMessageKey(key, message.LParam);
            int index = Controller.SkillForShortcut(key);
            if (index >= 0)
            {
                if (!Controller.GlobalShortcutsEnabled && (message.LParam.ToInt64() & (1L << 30)) == 0)
                    Controller.StartSkill(index);
                return true;
            }
            switch (key)
            {
                case Keys.F12:
                    if (!Controller.GlobalShortcutsEnabled && (message.LParam.ToInt64() & (1L << 30)) == 0)
                        Controller.Reset();
                    return true;
                case Keys.Pause: Controller.Stop(); return true;
                default: return base.ProcessCmdKey(ref message, key);
            }
        }

        public void RefreshTimers(long now = 0)
        {
            string summary = $"{State.RunningCount}/{Cards.Length} 倒數中";
            if (RunningSummary.Text != summary) RunningSummary.Text = summary;
            for (int i = 0; i < Cards.Length; i++)
            {
                Cards[i].RefreshState(Controller.ShortcutLabel(i), now);
                overlayEyes?[i].SetShown(Controller.IsSkillShownInOverlay(i));
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) windowIcon.Dispose();
        }
    }

    internal sealed class OverlayWindow : TimerWindow
    {
        private readonly MainWindow main;
        private readonly Panel layout;
        private readonly Panel grid;
        private readonly Panel toolbar = new Panel();
        private readonly OverlayForecastSwitch forecastSwitch = new OverlayForecastSwitch();
        private readonly OverlayForecast forecast = new OverlayForecast { Visible = false };
        private readonly OverlayReadoutWindow readoutWindow;
        private readonly Button layoutButton;
        private readonly Button editButton;
        private readonly Label editStatus = new Label
        {
            Text = "編輯中 · 按「完成」結束",
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.Background,
            BackColor = Theme.Accent,
            Visible = false
        };
        private readonly Label dragHandle;
        private readonly CaptionButton closeButton;
        private readonly Label empty = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted,
            Text = "請在主視窗用眼睛按鈕選擇浮窗招式。"
        };
        private static readonly string[] ArrangementNames = { "雙欄", "橫排", "豎排" };
        private readonly OverlayOpacitySlider transparency = new OverlayOpacitySlider();
        private OverlayArrangement arrangement;
        private Font toolbarFont;
        private float toolbarScale;
        private Size toolbarReference;
        private readonly Timer liftDelay = new Timer { Interval = 250 };
        private readonly Timer slideTimer = new Timer { Interval = 15 };
        private readonly Timer editMotion = new Timer { Interval = 16 };
        private readonly Stopwatch editMotionClock = new Stopwatch();
        private (Control Card, Point From, Point To)[] slidingCards;
        private int slideStartedAt;
        private bool editingLayout;
        private SkillCard pressedCard;
        private Point liftOffset;
        private int sourceSlot;
        private int previewSlot = -1;
        private OverlayLiftWindow liftWindow;

        public OverlayWindow(TimerState state, MainWindow main) : base(state, main, true)
        {
            this.main = main;
            Text = "阿卡伊農 · 浮動計時器";
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;

            arrangement = (OverlayArrangement)MainWindow.ReadIntSetting("OverlayArrangement", 0, 0, 2);
            transparency.Value = MainWindow.ReadIntSetting("OverlayOpacity", 100, OverlayOpacitySlider.Minimum, OverlayOpacitySlider.Maximum);

            layout = new Panel { Dock = DockStyle.Fill };
            grid = new Panel();
            readoutWindow = new OverlayReadoutWindow(grid);
            layout.Controls.Add(grid);
            layout.Controls.Add(forecast);
            forecastSwitch.ChangeRequested += ToggleForecast;
            liftDelay.Tick += (sender, args) => LiftPressedCard();
            slideTimer.Tick += (sender, args) => AnimateCardPositions();
            editMotion.Tick += (sender, args) => AnimateEditingCards();
            foreach (var card in Cards)
            {
                card.MouseDown += BeginCardPress;
                card.MouseMove += TrackCardPress;
                card.MouseUp += ReleaseCardPress;
                card.MouseCaptureChanged += (sender, args) =>
                {
                    if (pressedCard == sender && !pressedCard.Capture) EndCardPress(commit: false);
                };
                card.ReadoutChanged += (sender, args) =>
                {
                    if (readoutWindow.Visible && card.Parent == grid) readoutWindow.Invalidate(card.Bounds);
                };
            }

            var layoutMenu = Theme.CreateMenu();
            layoutButton = Theme.Button(ArrangementNames[(int)arrangement] + " ▾", () =>
            {
                layoutMenu.Show(layoutButton, new Point(0, layoutButton.Height));
            });
            layoutButton.AccessibleName = "浮窗排版";
            layoutButton.AccessibleDescription = ArrangementNames[(int)arrangement];
            for (int i = 0; i < ArrangementNames.Length; i++)
            {
                var mode = (OverlayArrangement)i;
                var option = new ToolStripMenuItem(ArrangementNames[i]) { Checked = mode == arrangement, ForeColor = Theme.Text };
                option.Click += (sender, args) =>
                {
                    if (mode == arrangement) return;
                    arrangement = mode;
                    foreach (var item in layoutMenu.Items.OfType<ToolStripMenuItem>()) item.Checked = item == option;
                    layoutButton.Text = ArrangementNames[(int)mode] + " ▾";
                    layoutButton.AccessibleDescription = ArrangementNames[(int)mode];
                    ApplyArrangement(initial: false);
                };
                layoutMenu.Items.Add(option);
            }
            toolbar.FontChanged += (sender, args) => layoutMenu.Font = toolbar.Font;
            var hint = new ToolTip();
            hint.SetToolTip(transparency, "浮窗不透明度（30%–100%）");
            hint.SetToolTip(layoutButton, "切換浮窗版型");
            hint.SetToolTip(forecastSwitch, "出招順序參考 · 向右滑開啟，向左滑關閉");
            hint.SetToolTip(forecast, "預計出招順序 · 以實際出招為準");
            toolbar.Disposed += (sender, args) => { hint.Dispose(); layoutMenu.Dispose(); };
            editButton = Theme.Button("編輯", () => SetLayoutEditing(!editingLayout));
            editButton.AccessibleName = "編輯卡片順序";
            hint.SetToolTip(editButton, "編輯卡片順序，長按卡片可拖曳");
            dragHandle = Theme.Label("⋮⋮", Theme.Muted);
            dragHandle.AutoSize = false;
            dragHandle.TextAlign = ContentAlignment.MiddleCenter;
            dragHandle.Cursor = Cursors.SizeAll;
            dragHandle.AccessibleName = "拖曳移動浮窗";
            dragHandle.MouseDown += DragWindow;
            hint.SetToolTip(dragHandle, "拖曳移動浮窗");
            toolbar.MouseDown += DragWindow;
            closeButton = new CaptionButton(true, Close);
            foreach (var button in new[] { layoutButton, editButton })
            {
                button.AutoSize = false;
                button.Padding = new Padding(3, 1, 3, 1);
            }
            editStatus.Resize += (sender, args) => Theme.ClipCorners(editStatus, LogicalToDeviceUnits(6));
            toolbar.Controls.AddRange(new Control[] { layoutButton, transparency, editButton, forecastSwitch, dragHandle, closeButton, editStatus });
            layout.Controls.Add(toolbar);
            Controls.Add(layout);
            layout.ClientSizeChanged += (sender, args) => LayoutOverlay();
            ApplyArrangement(initial: true);
            Shown += (sender, args) =>
            {
                // Reapply pixel bounds after the first per-display DPI layout pass.
                ApplyArrangement(initial: true);
                AddResizeGrip();
                ApplyOpacity();
            };
            transparency.ValueChanged += (sender, args) => ApplyOpacity();
            RefreshTimers(main.ElapsedMilliseconds);
        }

        public void RefreshVisibleSkills() => ApplyArrangement(initial: false);

        private Size ForecastExtra => !forecastSwitch.Checked ? Size.Empty :
            LogicalToDeviceUnits(arrangement == OverlayArrangement.Vertical ? new Size(42, 0) : new Size(0, 40));

        private void ToggleForecast(bool show)
        {
            if (show && !BossOrderWindow.ConfirmOpen(this)) return;
            EndCardPress(commit: false);
            Size timerSize = Size - ForecastExtra;
            forecastSwitch.SetChecked(show);
            forecast.Visible = show;
            Size desired = timerSize + ForecastExtra;
            SetWindowSize(Screen.FromControl(this).WorkingArea, main.VisibleOverlaySkills(arrangement).Length, desired, initial: false);
            if (show) RefreshForecast(main.ElapsedMilliseconds);
            else forecast.SetOrder(Array.Empty<int>());
            LayoutOverlay();
        }

        public void RefreshForecast(long now)
        {
            if (!forecastSwitch.Checked) return;
            forecast.SetOrder(BossCastOrder.Forecast(State.Skills, now).Select(entry => entry.SkillIndex).ToArray());
        }

        private void SetLayoutEditing(bool enabled)
        {
            if (!enabled) EndCardPress(commit: false);
            editingLayout = enabled;
            editButton.Text = enabled ? "完成" : "編輯";
            editButton.AccessibleName = enabled ? "完成編輯" : "編輯卡片順序";
            editButton.ForeColor = enabled ? Theme.Accent : Theme.Text;
            editButton.FlatAppearance.BorderColor = enabled ? Theme.Accent : Color.FromArgb(98, 68, 87);
            editStatus.Visible = enabled;
            foreach (var card in Cards) card.SetReorderMode(enabled);
            editMotion.Enabled = enabled && SystemInformation.IsMenuAnimationEnabled;
            if (editMotion.Enabled) editMotionClock.Restart();
            else editMotionClock.Reset();
            LayoutOverlay();
        }

        private void AnimateEditingCards()
        {
            if (liftWindow != null) return;
            const double cycleMilliseconds = 250;
            const double maximumTilt = 2.5;
            double phase = (editMotionClock.Elapsed.TotalMilliseconds % cycleMilliseconds) / cycleMilliseconds * 2 * Math.PI;
            foreach (Control control in grid.Controls)
            {
                if (!(control is SkillCard card) || card == pressedCard) continue;
                card.SetIconTilt((float)(maximumTilt * Math.Sin(phase + card.SkillIndex * 1.35)));
            }
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            if (!editingLayout || key != Keys.Escape) return base.ProcessCmdKey(ref message, key);
            SetLayoutEditing(false);
            return true;
        }

        private void BeginCardPress(object sender, MouseEventArgs args)
        {
            if (!editingLayout || args.Button != MouseButtons.Left || pressedCard != null || grid.Controls.Count < 2) return;
            pressedCard = (SkillCard)sender;
            pressedCard.SetIconTilt(0);
            sourceSlot = grid.Controls.GetChildIndex(pressedCard);
            liftOffset = args.Location;
            pressedCard.Capture = true;
            liftDelay.Start();
        }

        private void LiftPressedCard()
        {
            liftDelay.Stop();
            if (pressedCard == null || !pressedCard.Capture || (Control.MouseButtons & MouseButtons.Left) == 0)
            {
                EndCardPress(commit: false);
                return;
            }

            foreach (var card in Cards) card.SetIconTilt(0);
            liftWindow = new OverlayLiftWindow(pressedCard.CaptureLiftedCard());
            UpdateCardPreview();
            liftWindow.Show(this);
        }

        private void TrackCardPress(object sender, MouseEventArgs args)
        {
            if (sender == pressedCard && liftWindow != null) UpdateCardPreview();
        }

        private void ReleaseCardPress(object sender, MouseEventArgs args)
        {
            if (sender == pressedCard && args.Button == MouseButtons.Left) EndCardPress(commit: true);
        }

        private int SlotUnderCursor(Point pointer) =>
            OverlayLayout.HitCardSlot(grid.ClientSize, arrangement, grid.Controls.Count, grid.PointToClient(pointer));

        private void UpdateCardPreview()
        {
            Point pointer = Cursor.Position;
            liftWindow.Location = new Point(pointer.X - liftOffset.X, pointer.Y - liftOffset.Y - LogicalToDeviceUnits(6));
            int slot = SlotUnderCursor(pointer);
            pressedCard.ShowDropSlot(true, slot >= 0);
            if (slot == previewSlot) return;
            previewSlot = slot;
            LayoutCards(animate: true);
        }

        private void EndCardPress(bool commit)
        {
            if (pressedCard == null) return;
            liftDelay.Stop();
            SkillCard source = pressedCard;
            bool lifted = liftWindow != null;
            int destination = commit && lifted ? SlotUnderCursor(Cursor.Position) : -1;
            pressedCard = null;
            previewSlot = -1;
            liftWindow?.Dispose();
            liftWindow = null;
            source.ShowDropSlot(false, false);
            source.Capture = false;
            if (!lifted) return;

            if (destination >= 0 && destination != sourceSlot)
            {
                var target = (SkillCard)grid.Controls[destination];
                main.MoveOverlaySkill(arrangement, source.SkillIndex, target.SkillIndex);
                int[] order = main.VisibleOverlaySkills(arrangement);
                for (int i = 0; i < order.Length; i++) grid.Controls.SetChildIndex(Cards[order[i]], i);
            }
            LayoutCards();
        }

        private void LayoutOverlay()
        {
            int inset = LogicalToDeviceUnits(5);
            int gap = LogicalToDeviceUnits(3);
            int width = layout.ClientSize.Width - 2 * inset;
            int height = layout.ClientSize.Height - 2 * inset;
            if (width <= 0 || height <= 0 || toolbarReference.Width <= 0) return;

            UpdateToolbarFont();
            int ScaleToolbar(int value) => LogicalToDeviceUnits((int)Math.Round(value * toolbarScale));
            var tools = OverlayLayout.ToolbarBounds(width, layoutButton.GetPreferredSize(Size.Empty),
                new Size(Math.Max(ScaleToolbar(110), transparency.MinimumUsableWidth), ScaleToolbar(26)),
                editButton.GetPreferredSize(Size.Empty), LogicalToDeviceUnits(new Size(14, 23)),
                LogicalToDeviceUnits(new Size(23, 23)), gap, transparency.MinimumUsableWidth,
                LogicalToDeviceUnits(new Size(39, 23)));
            int statusHeight = editingLayout ? Math.Max(editStatus.PreferredHeight, LogicalToDeviceUnits(17)) + LogicalToDeviceUnits(3) : 0;
            int statusOffset = statusHeight == 0 ? 0 : statusHeight + gap;
            var content = OverlayLayout.ContentBounds(new Rectangle(inset, inset, width, height), arrangement,
                tools.Height + statusOffset, gap);
            toolbar.Bounds = content.Toolbar;

            bool statusAboveTools = editingLayout && arrangement == OverlayArrangement.Vertical;
            int toolsTop = statusAboveTools ? statusOffset : 0;
            Rectangle ToolBounds(Rectangle bounds)
            {
                bounds.Offset(0, toolsTop);
                return bounds;
            }

            layoutButton.Bounds = ToolBounds(tools.Mode);
            transparency.Bounds = ToolBounds(tools.Opacity);
            editButton.Bounds = ToolBounds(tools.Edit);
            forecastSwitch.Bounds = ToolBounds(tools.Forecast);
            dragHandle.Bounds = ToolBounds(tools.Drag);
            closeButton.Bounds = ToolBounds(tools.Close);
            if (editingLayout)
                editStatus.SetBounds(0, statusAboveTools ? 0 : tools.Height + gap, width, statusHeight);
            var body = OverlayLayout.ForecastBounds(content.Cards, ForecastExtra, gap);
            grid.Bounds = body.Cards;
            forecast.Bounds = body.Forecast;
            LayoutCards();
        }

        private void ApplyArrangement(bool initial)
        {
            EndCardPress(commit: false);
            var mode = arrangement;
            Rectangle workArea = (initial ? Screen.FromControl(main) : Screen.FromControl(this)).WorkingArea;
            int[] visible = main.VisibleOverlaySkills(mode);
            Size preferred = LogicalToDeviceUnits(OverlayLayout.PreferredSize(mode, visible.Length));
            toolbarReference = preferred;
            forecast.SetVertical(mode == OverlayArrangement.Vertical);
            SetWindowSize(workArea, visible.Length, preferred + ForecastExtra, initial);

            foreach (var card in Cards)
            {
                card.Arrangement = mode;
                card.Invalidate();
            }
            Control[] tiles = visible.Length > 0
                ? visible.Select(index => (Control)Cards[index]).ToArray()
                : new Control[] { empty };
            grid.Controls.Clear();
            foreach (var tile in tiles) tile.Dock = DockStyle.None;
            grid.Controls.AddRange(tiles);
            LayoutOverlay();
        }

        private void SetWindowSize(Rectangle workArea, int skillCount, Size desired, bool initial)
        {
            Size minimum = LogicalToDeviceUnits(OverlayLayout.MinimumSize(arrangement, skillCount)) + ForecastExtra;
            MinimumSize = new Size(Math.Min(workArea.Width, minimum.Width), Math.Min(workArea.Height, minimum.Height));
            Size = new Size(Math.Min(workArea.Width, Math.Max(MinimumSize.Width, desired.Width)),
                Math.Min(workArea.Height, Math.Max(MinimumSize.Height, desired.Height)));
            int left = initial ? workArea.Right - Width - 20 : Left;
            int top = initial ? workArea.Top + 35 : Top;
            Location = new Point(Math.Max(workArea.Left, Math.Min(left, workArea.Right - Width)),
                Math.Max(workArea.Top, Math.Min(top, workArea.Bottom - Height)));
        }

        private void UpdateToolbarFont()
        {
            if (toolbarReference.Width <= 0 || toolbarReference.Height <= 0) return;
            float scale = OverlayLayout.ToolbarTextScale(ClientSize - ForecastExtra, toolbarReference);
            if (toolbarScale == scale) return;
            toolbarScale = scale;
            var previous = toolbarFont;
            toolbarFont = new Font(Font.FontFamily, Font.SizeInPoints * scale, Font.Style);
            toolbar.Font = toolbarFont;
            empty.Font = toolbarFont;
            previous?.Dispose();
        }

        private void LayoutCards(bool animate = false)
        {
            slideTimer.Stop();
            slidingCards = null;
            int count = grid.Controls.Count;
            int columns = OverlayLayout.Columns(arrangement, count);
            int insetX = LogicalToDeviceUnits(4);
            int insetY = LogicalToDeviceUnits(arrangement == OverlayArrangement.Vertical ? 2 : 4);
            var moves = animate ? new System.Collections.Generic.List<(Control Card, Point From, Point To)>() : null;
            for (int i = 0; i < count; i++)
            {
                var cell = OverlayLayout.CardBounds(grid.ClientSize, count, columns, i);
                int index = previewSlot >= 0 ? OverlayLayout.CardIndexAtSlot(i, sourceSlot, previewSlot) : i;
                Control card = grid.Controls[index];
                var bounds = new Rectangle(cell.X + insetX, cell.Y + insetY,
                    Math.Max(0, cell.Width - 2 * insetX), Math.Max(0, cell.Height - 2 * insetY));
                if (animate && card != pressedCard && card.Location != bounds.Location && card.Size == bounds.Size)
                    moves.Add((card, card.Location, bounds.Location));
                else
                    card.Bounds = bounds;
            }

            if (moves?.Count > 0)
            {
                slidingCards = moves.ToArray();
                slideStartedAt = Environment.TickCount;
                slideTimer.Start();
            }
            PositionReadoutWindow();
        }

        private void AnimateCardPositions()
        {
            double progress = Math.Min(1, unchecked(Environment.TickCount - slideStartedAt) / 110.0);
            double eased = 1 - (1 - progress) * (1 - progress);
            foreach (var move in slidingCards)
            {
                var location = new Point(
                    move.From.X + (int)Math.Round((move.To.X - move.From.X) * eased),
                    move.From.Y + (int)Math.Round((move.To.Y - move.From.Y) * eased));
                move.Card.Location = location;
            }
            PositionReadoutWindow();
            if (progress < 1) return;
            slideTimer.Stop();
            slidingCards = null;
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            PositionReadoutWindow();
        }

        private void PositionReadoutWindow()
        {
            if (readoutWindow?.Visible != true) return;
            readoutWindow.Bounds = grid.RectangleToScreen(grid.ClientRectangle);
            readoutWindow.Invalidate();
        }

        private void ApplyOpacity()
        {
            bool separate = transparency.Value < OverlayOpacitySlider.Maximum;
            Opacity = transparency.Value / 100.0;
            if (separate && !readoutWindow.Visible)
            {
                readoutWindow.Bounds = grid.RectangleToScreen(grid.ClientRectangle);
                readoutWindow.Show(this);
            }
            else if (!separate && readoutWindow.Visible)
            {
                readoutWindow.Hide();
            }

            foreach (var card in Cards)
            {
                if (card.UseSeparateReadout == separate) continue;
                card.UseSeparateReadout = separate;
                card.Invalidate();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            EndCardPress(commit: false);
            main.SaveSetting("OverlayArrangement", (int)arrangement);
            main.SaveSetting("OverlayOpacity", transparency.Value);
            base.OnFormClosed(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                liftDelay.Dispose();
                slideTimer.Dispose();
                editMotion.Dispose();
                liftWindow?.Dispose();
                readoutWindow.Dispose();
                // Filtering detaches hidden cards. The form only disposes controls still in its tree.
                foreach (var card in Cards)
                    if (card.Parent == null) card.Dispose();
                if (empty.Parent == null) empty.Dispose();
            }
            base.Dispose(disposing);
            if (disposing) toolbarFont?.Dispose();
        }

    }

    internal sealed class MainWindow : TimerWindow
    {
#if ARTALE_PREVIEW
        private const string SettingsPath = @"Software\Artale\ArkariumDesktopPreview";
#else
        private const string SettingsPath = @"Software\Artale\ArkariumDesktop";
#endif

        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer ticker = new Timer { Interval = 100 };
        private readonly Label notice = Theme.Label("", Theme.Muted);
        private readonly Label hotkeyStatus = Theme.Label("", Theme.Muted);
        private readonly CheckBox voice = new CheckBox { Text = "語音提醒", Checked = true, AutoSize = true, Margin = new Padding(0, 6, 14, 4) };
        private const string OverlayMaskKey = "OverlaySkillMaskV5";
        private const string SkillKeysKey = "SkillKeysV2";
        private const string PoisonMistCapacityKey = "PoisonMistCapacity";
        private readonly RawKeyboard keyboard = new RawKeyboard();
        private bool editingHotkeys;
        private Keys[] bindings = ReadBindings();
        public int OverlaySkillMask { get; private set; } = ReadOverlaySkillMask();
        private readonly int[][] overlaySkillOrders = Enum.GetValues(typeof(OverlayArrangement)).Cast<OverlayArrangement>()
            .Select(mode => OverlayLayout.RestoreOrder(ReadStringArraySetting(OverlaySkillOrderKey(mode)))).ToArray();
        private string[] shortcutLabels;
        private OverlayWindow overlay;
        private BossOrderWindow bossOrder;
        private readonly Button bossOrderButton;
        private SpeechSynthesizer synthesizer;
        private readonly Image portrait = Theme.LoadPortrait();
        private Bitmap wallpaper;
        private PoisonMist PoisonMistTimer => (PoisonMist)State.Skills[TimerState.PoisonMistIndex];
        private int wallpaperDpi;

        public MainWindow() : base(new TimerState(), null, false)
        {
            PoisonMistTimer.SetCapacity(ReadIntSetting(PoisonMistCapacityKey, PoisonMist.MaximumCapacity,
                PoisonMist.MinimumCapacity, PoisonMist.MaximumCapacity));
            Text = "Artale · 阿卡伊農突襲計時器";
            ClientSize = new Size(940, 690);
            MinimumSize = new Size(690, 600);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 1, RowCount = 8, BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(TitleBar("Artale  ·  突襲計時器", true), 0, 0);
            layout.Controls.Add(CreateIntro(), 0, 1);

            var controls = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 10, 0, 4), BackColor = Color.Transparent
            };
            controls.Controls.Add(Theme.Button("浮動視窗", ShowOverlay));
            controls.Controls.Add(Theme.Button("全部重置", Reset));
            bossOrderButton = Theme.Button("出招順序", ToggleBossOrder);
            controls.Controls.Add(bossOrderButton);
            layout.Controls.Add(controls, 0, 2);
            var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(7, 0, 7, 0), BackColor = Color.Transparent };
            var skillHeading = Theme.Label("招式倒數", Theme.Text);
            heading.Controls.Add(skillHeading);
            heading.Controls.Add(RunningSummary);
            layout.Controls.Add(heading, 0, 3);
            layout.Controls.Add(CardGrid(4), 0, 4);

            var options = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(4, 7, 4, 0), BackColor = Color.Transparent
            };
            UpdateShortcutLabels();
            options.Controls.Add(Theme.Button("按鍵設定", EditHotkeys));
            options.Controls.Add(voice);
            options.Controls.Add(Theme.Button("試聽", () => Speak(State.Skills[0].WarningSpeech)));
            layout.Controls.Add(options, 0, 5);
            layout.Controls.Add(hotkeyStatus, 0, 6);
            layout.Controls.Add(notice, 0, 7);
            layout.SizeChanged += (sender, args) =>
            {
                var textSize = new Size(Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal - 20), 0);
                hotkeyStatus.MaximumSize = textSize;
                notice.MaximumSize = textSize;
            };
            Controls.Add(layout);
            AddResizeGrip();

            voice.CheckedChanged += (sender, args) => { if (!voice.Checked) synthesizer?.SpeakAsyncCancelAll(); };
            Shown += (sender, args) =>
            {
                HandleCreated += (owner, eventArgs) => ListenForShortcuts();
                HandleDestroyed += (owner, eventArgs) => keyboard.Dispose();
                ListenForShortcuts();
                ticker.Start();
            };
            ticker.Tick += (sender, args) => Tick();
            RefreshTimers();
            notice.Text = "每輪剩 10 秒提醒一次 · F12 全部重置 · Pause 停止";
        }

        private static Control CreateIntro()
        {
            var intro = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                Margin = new Padding(7, 12, 7, 4), BackColor = Color.Transparent
            };
            var title = Theme.Label("阿卡伊農", Theme.Text);
            var titleFont = new Font("Microsoft JhengHei UI", 25, FontStyle.Bold);
            title.Font = titleFont;
            title.Disposed += (sender, args) => titleFont.Dispose();
            var help = Theme.Label("看見出招按一次，下次再按立即重啟。", Theme.Muted);
            intro.Controls.AddRange(new Control[] { title, help });
            return intro;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Rectangle bounds = ClientRectangle;
            if (portrait == null || Disposing || bounds.Width <= 0 || bounds.Height <= 0)
            {
                base.OnPaintBackground(e);
                return;
            }

            // Transparent cards and labels can reuse the same render for every repaint at this size.
            if (wallpaper == null || wallpaper.Size != bounds.Size || wallpaperDpi != DeviceDpi)
            {
                var previous = wallpaper;
                wallpaper = RenderWallpaper(bounds);
                wallpaperDpi = DeviceDpi;
                previous?.Dispose();
            }
            e.Graphics.DrawImageUnscaled(wallpaper, Point.Empty);
        }

        private Bitmap RenderWallpaper(Rectangle bounds)
        {
            var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            using (var gradient = new LinearGradientBrush(bounds, Theme.Background, Color.FromArgb(68, 30, 30), 25f))
            using (var ring = new Pen(Color.FromArgb(33, Theme.Accent)))
            using (var tint = new ImageAttributes())
            {
                graphics.FillRectangle(gradient, bounds);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int centerX = bounds.Width * 77 / 100;
                int centerY = bounds.Height * 56 / 100;
                for (int step = 0; step < 7; step++)
                {
                    int radius = LogicalToDeviceUnits(95 + step * 34);
                    graphics.DrawEllipse(ring, centerX - radius, centerY - radius, 2 * radius, 2 * radius);
                }

                double scale = Math.Min(bounds.Height * .90 / portrait.Height, bounds.Width * .53 / portrait.Width);
                int width = Math.Max(1, (int)Math.Round(portrait.Width * scale));
                int height = Math.Max(1, (int)Math.Round(portrait.Height * scale));
                var destination = new Rectangle(bounds.Right - LogicalToDeviceUnits(27) - width,
                    bounds.Bottom - LogicalToDeviceUnits(7) - height, width, height);
                tint.SetColorMatrix(new ColorMatrix { Matrix33 = .72f });
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(portrait, destination, 0, 0, portrait.Width, portrait.Height, GraphicsUnit.Pixel, tint);
            }
            return bitmap;
        }

        public void StartSkill(int index)
        {
            var skill = State.Skills[index];
            long now = clock.ElapsedMilliseconds;
            // An input at the deadline can start the next round after the completion alert is queued.
            if (skill.Running && !skill.AllowsEarlyRestart) AdvanceAndSpeak(now);
            bool started = skill.Start(now);
            if (index == TimerState.PoisonMistIndex)
                notice.Text = started ? "已記錄一個毒霧。" : "毒霧庫存為 0，請等待回充。";
            RefreshBoth();
        }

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
            AdvanceAndSpeak(clock.ElapsedMilliseconds);
            RefreshBoth();
        }

        private void AdvanceAndSpeak(long now)
        {
            var alerts = State.Advance(now);
            if (voice.Checked && alerts.Length > 0)
                Speak(string.Join("。", alerts.Select(alert =>
                {
                    switch (alert.Kind)
                    {
                        case SkillAlert.Completed: return alert.Skill.CompletionSpeech;
                        case SkillAlert.Appearance: return alert.Skill.AppearanceSpeech;
                        default: return alert.Skill.WarningSpeech;
                    }
                })));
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
                notice.Text = "系統中文語音不可用，已改用提示音。";
            }
        }

        internal long ElapsedMilliseconds => clock.ElapsedMilliseconds;

        private void RefreshBoth()
        {
            long now = ElapsedMilliseconds;
            RefreshTimers(now);
            overlay?.RefreshTimers(now);
            overlay?.RefreshForecast(now);
            bossOrder?.RefreshOrder(State.Skills, now);
        }

        public bool IsSkillShownInOverlay(int index) => OverlayLayout.IsVisible(OverlaySkillMask, index);

        internal int[] VisibleOverlaySkills(OverlayArrangement mode) =>
            OverlayLayout.VisibleIndices(OverlaySkillMask, overlaySkillOrders[(int)mode]);

        internal void MoveOverlaySkill(OverlayArrangement mode, int source, int target)
        {
            int[] order = overlaySkillOrders[(int)mode];
            int[] updated = OverlayLayout.MoveVisibleSkill(order, OverlaySkillMask, source, target);
            if (updated == order) return;
            overlaySkillOrders[(int)mode] = updated;
            SaveSetting(OverlaySkillOrderKey(mode), updated.Select(index => index.ToString()).ToArray());
        }

        private static string OverlaySkillOrderKey(OverlayArrangement mode) => "OverlaySkillOrder" + mode;

        public void ToggleOverlaySkill(int index)
        {
            OverlaySkillMask ^= 1 << index;
            SaveSetting(OverlayMaskKey, OverlaySkillMask);
            overlay?.RefreshVisibleSkills();
            RefreshBoth();
        }

        private void ShowOverlay()
        {
            if (overlay != null) { overlay.Activate(); return; }
            overlay = new OverlayWindow(State, this);
            overlay.FormClosed += (sender, args) => overlay = null;
            overlay.Show();
        }

        private void ToggleBossOrder()
        {
            if (bossOrder != null)
            {
                bossOrder.Close();
                return;
            }

            if (!BossOrderWindow.ConfirmOpen(this)) return;

            bossOrder = new BossOrderWindow();
            bossOrder.FormClosed += (sender, args) =>
            {
                bossOrder = null;
                bossOrderButton.Text = "出招順序";
            };
            bossOrderButton.Text = "關閉出招順序";
            bossOrder.RefreshOrder(State.Skills, ElapsedMilliseconds);
            bossOrder.Show();
        }

        internal static int ReadIntSetting(string name, int fallback, int minimum, int maximum)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(SettingsPath))
                {
                    if (key?.GetValue(name) is int value && value >= minimum && value <= maximum) return value;
                }
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            return fallback;
        }

        private static int ReadOverlaySkillMask()
        {
            int bossMask = ReadIntSetting("OverlaySkillMask", OverlayLayout.LegacySkillsMask, 0, OverlayLayout.LegacySkillsMask);
            int previousMask = ReadIntSetting("OverlaySkillMaskV2", bossMask | (1 << TimerState.BossSkillCount),
                0, OverlayLayout.PotLidSkillsMask);
            int smokeMask = ReadIntSetting("OverlaySkillMaskV3",
                OverlayLayout.IncludeNewSkills(previousMask, OverlayLayout.PotLidSkillsMask) & OverlayLayout.SmokeBombSkillsMask,
                0, OverlayLayout.SmokeBombSkillsMask);
            int poisonMistMask = ReadIntSetting("OverlaySkillMaskV4",
                OverlayLayout.IncludeNewSkills(smokeMask, OverlayLayout.SmokeBombSkillsMask) & OverlayLayout.PoisonMistSkillsMask,
                0, OverlayLayout.PoisonMistSkillsMask);
            return ReadIntSetting(OverlayMaskKey, OverlayLayout.IncludeNewSkills(poisonMistMask, OverlayLayout.PoisonMistSkillsMask),
                0, OverlayLayout.AllSkillsMask);
        }

        private static Keys[] ReadBindings() =>
            Hotkeys.RestoreBindings(ReadStringArraySetting(SkillKeysKey) ?? ReadStringArraySetting("SkillKeys"));

        private static string[] ReadStringArraySetting(string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(SettingsPath))
                {
                    return key?.GetValue(name) as string[];
                }
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            return null;
        }

        internal bool SaveSetting(string name, object value)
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

        private void UpdateShortcutLabels() => shortcutLabels = bindings.Select(Hotkeys.Name).ToArray();

        public string ShortcutLabel(int index) => shortcutLabels[index];

        public int SkillForShortcut(Keys key) => Array.IndexOf(bindings, key);

        public bool GlobalShortcutsEnabled => keyboard.Enabled;

        private void EditHotkeys()
        {
            editingHotkeys = true;
            try
            {
                using (var dialog = new HotkeyDialog(State.Skills, bindings, PoisonMistTimer.Capacity))
                {
                    dialog.TopMost = overlay != null;
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    bindings = dialog.Bindings;
                    PoisonMistTimer.SetCapacity(dialog.PoisonMistCapacity);
                    bool keysSaved = SaveSetting(SkillKeysKey, bindings.Select(key => ((int)key).ToString()).ToArray());
                    bool capacitySaved = SaveSetting(PoisonMistCapacityKey, dialog.PoisonMistCapacity);
                    if (keysSaved && capacitySaved) notice.Text = "已儲存快捷鍵與毒霧庫存上限。";
                }
            }
            finally
            {
                editingHotkeys = false;
                UpdateShortcutLabels();
                RefreshBoth();
            }
        }

        private void ListenForShortcuts()
        {
            keyboard.Listen(Handle);
            hotkeyStatus.Text = keyboard.Enabled
                ? "全域快捷鍵已啟用，可與遊戲共用按鍵。"
                : "全域快捷鍵無法啟用。請在計時器視窗使用快捷鍵，或點擊招式卡片。";
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == RawKeyboard.InputMessage && keyboard.Enabled)
            {
                Keys key = keyboard.ReadPress(message.LParam);
                if (!editingHotkeys)
                {
                    if (key == Keys.F12) Reset();
                    else
                    {
                        int index = SkillForShortcut(key);
                        if (index >= 0) StartSkill(index);
                    }
                }
            }
            else if (message.Msg == RawKeyboard.DeviceChangeMessage && keyboard.Enabled)
                keyboard.DeviceChanged(message.WParam, message.LParam);
            base.WndProc(ref message);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            keyboard.Dispose();
            overlay?.Close();
            bossOrder?.Close();
            ticker.Stop();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                keyboard.Dispose();
                ticker.Dispose();
                synthesizer?.Dispose();
                wallpaper?.Dispose();
                portrait.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
