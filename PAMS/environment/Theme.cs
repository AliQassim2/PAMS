using System.Drawing.Drawing2D;

namespace PAMS.environment
{
    /// <summary>
    /// One place for the app's look: colours, fonts, and helpers that restyle the
    /// designer-built screens at runtime (flat rounded buttons, clean grids, Segoe UI).
    /// Design reference: the "PAMS — new UI design" canvas (teal accent on a light grey ground).
    /// </summary>
    public static class Theme
    {
        public static readonly Color Accent = Hex("#0F766E");
        public static readonly Color AccentHover = Hex("#115E59");
        public static readonly Color AccentSoft = Hex("#E6F4F2");
        public static readonly Color Background = Hex("#F4F6F8");
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceAlt = Hex("#F8FAFC");
        public static readonly Color Border = Hex("#E2E8F0");
        public static readonly Color BorderStrong = Hex("#CBD5E1");
        public static readonly Color Text = Hex("#1E293B");
        public static readonly Color TextSoft = Hex("#475569");
        public static readonly Color Muted = Hex("#64748B");
        public static readonly Color Danger = Hex("#B91C1C");
        public static readonly Color DangerSoft = Hex("#FEE2E2");
        public static readonly Color Success = Hex("#166534");
        public static readonly Color Warning = Hex("#B45309");
        public static readonly Color Info = Hex("#1D4ED8");

        public const string FontName = "Segoe UI";
        public static Font Body => new(FontName, 10f);
        public static Font Semibold(float size = 10f) => new("Segoe UI Semibold", size);
        public static Font Bold(float size) => new(FontName, size, FontStyle.Bold);

        /// <summary>Windows 10/11 icon font; glyph codes are the same in both.</summary>
        public static readonly string IconFont =
            FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        private static readonly string[] PrimaryWords = ["اضافة", "حفظ", "دخول", "عرض", "Login"];
        private static readonly string[] DangerWords = ["حذف"];

        public enum ButtonKind { Primary, Secondary, Danger }

        public static Color Hex(string hex) => ColorTranslator.FromHtml(hex);

        /// <summary>
        /// Restyles a form or user control and everything inside it. Containers only get colours
        /// (changing a container's Font would auto-scale the designer layout); leaf controls get fonts.
        /// </summary>
        public static void Apply(Control root)
        {
            if (root is Form or UserControl)
            {
                root.BackColor = root is Form ? Surface : Background;
                root.ForeColor = Text;
            }
            foreach (Control c in Descendants(root))
                Style(c);
        }

        private static IEnumerable<Control> Descendants(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                if (c is not DataGridView)
                    foreach (Control d in Descendants(c))
                        yield return d;
            }
        }

        private static void Style(Control c)
        {
            switch (c)
            {
                case Button b:
                    StyleButton(b, KindFor(b));
                    break;
                case TextBox t:
                    t.BorderStyle = BorderStyle.FixedSingle;
                    t.Font = Body;
                    t.ForeColor = Text;
                    break;
                case ComboBox cb:
                    cb.FlatStyle = FlatStyle.Flat;
                    cb.Font = Body;
                    break;
                case NumericUpDown n:
                    n.BorderStyle = BorderStyle.FixedSingle;
                    n.Font = Body;
                    break;
                case DateTimePicker d:
                    d.Font = Body;
                    d.Format = DateTimePickerFormat.Custom;
                    d.CustomFormat = "yyyy/MM/dd"; // same as the tables, whatever the Windows region is
                    break;
                case CheckBox ch:
                    ch.Font = Body;
                    ch.ForeColor = TextSoft;
                    ch.AutoSize = true;
                    break;
                case DataGridView g:
                    StyleGrid(g);
                    break;
                case Label l:
                    // Swap the old Times New Roman for Segoe UI, keeping size and weight.
                    if (l.Font.Name != FontName && l.Font.Name != IconFont && !l.Font.Name.StartsWith("Segoe UI"))
                        l.Font = new Font(FontName, l.Font.Size, l.Font.Style & ~FontStyle.Italic);
                    if (l.ForeColor == SystemColors.ControlText)
                        l.ForeColor = Text;
                    break;
            }
        }

        private static ButtonKind KindFor(Button b)
        {
            string text = b.Text.Trim();
            if (DangerWords.Contains(text)) return ButtonKind.Danger;
            if (PrimaryWords.Contains(text) || b.FindForm()?.AcceptButton == b) return ButtonKind.Primary;
            return ButtonKind.Secondary;
        }

        // ---------- Buttons ----------

        /// <summary>Flat, rounded, with hover and pressed states. Drawn by hand so the corners are smooth.</summary>
        public static void StyleButton(Button b, ButtonKind kind)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.Font = Semibold(10f);
            b.Height = Math.Max(b.Height, 38);
            b.Width = Math.Max(b.Width, TextRenderer.MeasureText(b.Text, b.Font).Width + 36);
            b.Tag = kind;

            b.MouseEnter += (_, _) => b.Invalidate();
            b.MouseLeave += (_, _) => b.Invalidate();
            b.MouseDown += (_, _) => b.Invalidate();
            b.MouseUp += (_, _) => b.Invalidate();
            b.EnabledChanged += (_, _) => b.Invalidate();
            b.Paint += PaintButton;
        }

        private static void PaintButton(object? sender, PaintEventArgs e)
        {
            var b = (Button)sender!;
            var kind = b.Tag is ButtonKind k ? k : ButtonKind.Secondary;
            bool hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            bool pressed = hover && Control.MouseButtons == MouseButtons.Left;

            (Color back, Color fore, Color border) = kind switch
            {
                ButtonKind.Primary => (hover ? AccentHover : Accent, Color.White, Color.Empty),
                ButtonKind.Danger => (hover ? DangerSoft : Surface, Danger, hover ? Danger : Hex("#FCA5A5")),
                _ => (hover ? SurfaceAlt : Surface, Text, BorderStrong),
            };
            if (pressed) back = ControlPaint.Dark(back, 0.05f);
            if (!b.Enabled) (back, fore, border) = (SurfaceAlt, Hex("#94A3B8"), Border);

            var g = e.Graphics;
            g.Clear(b.Parent?.BackColor ?? Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            using (var path = RoundedRect(rect, 8))
            {
                using var brush = new SolidBrush(back);
                g.FillPath(brush, path);
                if (border != Color.Empty)
                {
                    using var pen = new Pen(border);
                    g.DrawPath(pen, path);
                }
            }
            TextRenderer.DrawText(g, b.Text, b.Font, b.ClientRectangle, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
        }

        // ---------- Grids ----------

        public static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Surface;
            g.RightToLeft = RightToLeft.Yes;
            g.EnableHeadersVisualStyles = false;
            g.RowHeadersVisible = false;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.GridColor = Hex("#EEF2F6");
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 42;
            g.RowTemplate.Height = 38;

            var header = g.ColumnHeadersDefaultCellStyle;
            header.BackColor = header.SelectionBackColor = SurfaceAlt;
            header.ForeColor = header.SelectionForeColor = TextSoft;
            header.Font = Semibold(9.5f);
            header.Padding = new Padding(10, 0, 10, 0);
            header.WrapMode = DataGridViewTriState.False; // one line, ellipsis if too long

            var cell = g.DefaultCellStyle;
            cell.BackColor = Surface;
            cell.ForeColor = Text;
            cell.SelectionBackColor = AccentSoft;
            cell.SelectionForeColor = Text;
            cell.Font = Body;
            cell.Padding = new Padding(10, 0, 10, 0);
        }


        // ---------- Page layout ----------

        /// <summary>
        /// Tidies a designer-built page: buttons become one toolbar at the top right, a second row
        /// (filters, check boxes) sits under it, and the grid fills the rest and resizes with the window.
        /// </summary>
        public static void ArrangePage(UserControl page)
        {
            Apply(page);
            const int toolbarTop = 8, toolbarHeight = 38, gap = 8;

            var buttons = page.Controls.OfType<Button>().OrderByDescending(b => b.Left).ToList();
            int right = page.Width - 4;
            foreach (var b in buttons)
            {
                b.Top = toolbarTop;
                b.Left = right - b.Width;
                right = b.Left - gap;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            }

            bool secondRow = false;
            foreach (Control c in page.Controls)
            {
                if (c is Button or DataGridView)
                    continue;
                if (c.Top < 60)
                    c.Top = toolbarTop + (toolbarHeight - c.Height) / 2;
                else
                {
                    c.Top = toolbarTop + toolbarHeight + 14;
                    secondRow = true;
                }
                c.Anchor = c.Left > page.Width / 2 ? AnchorStyles.Top | AnchorStyles.Right : AnchorStyles.Top | AnchorStyles.Left;
            }

            int gridTop = toolbarTop + toolbarHeight + (secondRow ? 48 : 16);
            foreach (Control grid in page.Controls)
            {
                if (grid is not DataGridView)
                    continue;
                grid.SetBounds(0, gridTop, page.Width, page.Height - gridTop);
                grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            }

            // Pages with a PamsGrid get a search box at the top left of the toolbar.
            if (page.Controls.OfType<PamsGrid>().FirstOrDefault() is PamsGrid table)
            {
                // A borderless text box inside a rounded frame, with a magnifier glyph on the left.
                var frame = new Panel { Bounds = new Rectangle(0, toolbarTop, 300, toolbarHeight), Anchor = AnchorStyles.Top | AnchorStyles.Left };
                page.Controls.Add(frame);
                MakeCard(frame, 8, Surface, BorderStrong);
                var search = new TextBox
                {
                    PlaceholderText = "بحث في الجدول…",
                    Font = new Font(FontName, 10.5f),
                    BorderStyle = BorderStyle.None,
                    BackColor = Surface,
                    RightToLeft = RightToLeft.Yes,
                    AccessibleName = "بحث",
                };
                search.SetBounds(36, (toolbarHeight - search.PreferredHeight) / 2 + 1, frame.Width - 48, search.PreferredHeight);
                var glyph = new Label { Text = "\uE721", Font = new Font(IconFont, 10f), ForeColor = Muted, BackColor = Color.Transparent, Bounds = new Rectangle(8, 0, 24, toolbarHeight), TextAlign = ContentAlignment.MiddleCenter };
                frame.Controls.AddRange([search, glyph]);
                search.TextChanged += (_, _) => table.Filter(search.Text);
            }
        }

        // ---------- Drawing helpers ----------

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>A white rounded card with a thin border, painted behind a panel's children.</summary>
        public static void MakeCard(Panel panel, int radius = 12, Color? fill = null, Color? border = null)
        {
            panel.BackColor = panel.Parent?.BackColor ?? Background;
            panel.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = RoundedRect(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), radius);
                using var brush = new SolidBrush(fill ?? Surface);
                using var pen = new Pen(border ?? Border);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            };
        }
    }
}
