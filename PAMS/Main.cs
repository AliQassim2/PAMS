using System.Drawing.Drawing2D;
using PAMS.environment;
using PAMS.Models;

namespace PAMS
{
    public partial class Main : Form
    {
        private readonly UserModel currentUser;

        // Shell built in code on top of the designer controls (see BuildShell).
        private readonly Panel header = new() { Dock = DockStyle.Top, Height = 84 };
        private readonly Label pageTitle = new() { AutoSize = true, RightToLeft = RightToLeft.Yes };
        private readonly Label pageSubtitle = new() { AutoSize = true, RightToLeft = RightToLeft.Yes };
        private readonly Panel content = new() { Dock = DockStyle.Fill };
        private readonly Dictionary<Label, (string Text, string Icon, string Subtitle)> nav = new();
        private Label? activeNav;

        public Main(UserModel User)
        {
            InitializeComponent();
            currentUser = User;
            Title.Text = currentUser.Name;
            BuildShell();

            switch (currentUser.Role)
            {
                case UserRole.Admin:
                case UserRole.Observer:
                    label_pro_Click(null, null);
                    break;
                case UserRole.ProjectsOfficer:
                    label_ben_ex.Visible = label_RV.Visible = labelacc.Visible = label_report.Visible = label_PV.Visible = false;
                    label_pro_Click(null, null);
                    break;
                case UserRole.FinanceOfficer:
                    label_ben_ex.Visible = label_pro.Visible = labelacc.Visible = label_report.Visible = false;
                    label_RV_Click(null, null);
                    break;
                default:
                    MessageBox.Show("نوع المستخدم غير معروف.");
                    return;
            }
            // Audit log and backups are admin-only.
            label_audit.Visible = label_backup.Visible = currentUser.Role.CanManageUsers();
            LayoutNav();
        }

        // ---------- Shell ----------

        private void BuildShell()
        {
            Theme.Apply(this);
            BackColor = Theme.Background;
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1100, 700);
            Text = "PAMS — نظام ادارة المشاريع والمدفوعات";

            // Pages: tidy each at its designer size, then let it fill the content area.
            Control[] pages = [projects1, beneficiaries1, Payment, receiptVouchers1, Report, account1];
            foreach (UserControl page in pages.Cast<UserControl>())
            {
                Theme.ArrangePage(page);
                Controls.Remove(page);
                page.Dock = DockStyle.Fill;
                content.Controls.Add(page);
            }
            content.Padding = new Padding(28, 0, 28, 24);
            content.BackColor = Theme.Background;

            // Page header.
            header.BackColor = Theme.Background;
            header.Padding = new Padding(28, 0, 28, 0);
            pageTitle.Font = Theme.Bold(18f);
            pageTitle.ForeColor = Theme.Text;
            pageSubtitle.Font = Theme.Body;
            pageSubtitle.ForeColor = Theme.Muted;
            header.Controls.AddRange([pageTitle, pageSubtitle]);
            header.Resize += (_, _) => PlaceHeader();

            // Side menu.
            Controls.Remove(panel1);
            panel1.Dock = DockStyle.Right;
            panel1.Width = 264;
            panel1.BackColor = Theme.Surface;
            panel1.Paint += (_, e) => e.Graphics.DrawLine(new Pen(Theme.Border), 0, 0, 0, panel1.Height);
            panel1.Resize += (_, _) => LayoutNav();

            AddNav(label_dashboard, "\uE80F", "ملخص المشاريع والمبالغ");
            AddNav(label_pro, "\uE8B7", "ادارة المشاريع ومخصصاتها");
            AddNav(label_ben_ex, "\uE716", "الجهات المستفيدة والجهات المنفذة");
            AddNav(label_PV, "\uE898", "المبالغ المصروفة على المشاريع");
            AddNav(label_RV, "\uE896", "المبالغ المقبوضة للمشاريع");
            AddNav(label_report, "\uE9D2", "مجاميع حسب الجهة والفترة");
            AddNav(labelacc, "\uE77B", "المستخدمون وصلاحياتهم");
            AddNav(label_audit, "\uE81C", "كل تعديل على البيانات");
            AddNav(label_backup, "\uE74E", "نسخة كاملة من قاعدة البيانات");

            // Docking runs from the last-added control, so add in this order: fill, top, right.
            Controls.Add(content);
            Controls.Add(header);
            Controls.Add(panel1);
        }

        private void AddNav(Label item, string icon, string subtitle)
        {
            nav[item] = (item.Text, icon, subtitle);
            item.AccessibleName = item.Text;
            item.AccessibleRole = AccessibleRole.PushButton;
            item.Text = string.Empty;
            item.AutoSize = false;
            item.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            item.BackColor = Theme.Surface;
            item.Cursor = Cursors.Hand;
            item.MouseEnter += (_, _) => item.Invalidate();
            item.MouseLeave += (_, _) => item.Invalidate();
            item.Paint += PaintNav;
        }

        /// <summary>Brand at the top, the visible menu items stacked under it, the user at the bottom.</summary>
        private void LayoutNav()
        {
            int y = 92;
            foreach (var item in nav.Keys.Where(l => l.Visible))
            {
                item.SetBounds(14, y, panel1.Width - 28, 44);
                y += 48;
            }
            Title.SetBounds(14, panel1.Height - 64, panel1.Width - 28 - 50, 48);
            panel1.Invalidate();
        }

        private void PaintNav(object? sender, PaintEventArgs e)
        {
            var item = (Label)sender!;
            var (text, icon, _) = nav[item];
            bool active = item == activeNav;
            bool hover = item.ClientRectangle.Contains(item.PointToClient(Cursor.Position));

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (active || hover)
            {
                using var path = Theme.RoundedRect(new Rectangle(0, 0, item.Width - 1, item.Height - 1), 10);
                using var brush = new SolidBrush(active ? Theme.AccentSoft : Theme.SurfaceAlt);
                g.FillPath(brush, path);
            }
            if (item is NavItem { ShowFocusRing: true })
            {
                using var ring = Theme.RoundedRect(new Rectangle(1, 1, item.Width - 3, item.Height - 3), 10);
                using var pen = new Pen(Theme.Accent, 2);
                g.DrawPath(pen, ring);
            }
            Color fore = active ? Theme.Accent : Hex334155;
            using var iconFont = new Font(Theme.IconFont, 12f);
            var iconRect = new Rectangle(item.Width - 44, 0, 32, item.Height);
            TextRenderer.DrawText(g, icon, iconFont, iconRect, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using var font = active ? Theme.Semibold(10.5f) : new Font(Theme.FontName, 10.5f);
            var textRect = new Rectangle(8, 0, item.Width - 56, item.Height);
            TextRenderer.DrawText(g, text, font, textRect, fore,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.EndEllipsis);
        }

        private static readonly Color Hex334155 = Theme.Hex("#334155");

        private void PlaceHeader()
        {
            pageTitle.Location = new Point(header.Width - header.Padding.Right - pageTitle.Width, 20);
            pageSubtitle.Location = new Point(header.Width - header.Padding.Right - pageSubtitle.Width, 20 + pageTitle.Height);
        }

        private void PaintBrand(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int right = panel1.Width - 22;
            using (var path = Theme.RoundedRect(new Rectangle(right - 40, 26, 40, 40), 10))
            using (var brush = new SolidBrush(Theme.Accent))
                g.FillPath(brush, path);
            using (var f = Theme.Bold(14f))
                TextRenderer.DrawText(g, "P", f, new Rectangle(right - 40, 26, 40, 40), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var f = Theme.Bold(13f))
                TextRenderer.DrawText(g, "PAMS", f, new Rectangle(0, 24, right - 52, 24), Theme.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            using (var f = new Font(Theme.FontName, 9f))
                TextRenderer.DrawText(g, "ادارة المشاريع والمدفوعات", f, new Rectangle(0, 46, right - 52, 20), Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);

            using var pen = new Pen(Theme.Border);
            g.DrawLine(pen, 14, panel1.Height - 76, panel1.Width - 14, panel1.Height - 76);

            // Avatar: the first letter of the user's name in a soft circle.
            var avatar = new Rectangle(panel1.Width - 14 - 40, panel1.Height - 60, 40, 40);
            using (var soft = new SolidBrush(Theme.AccentSoft))
                g.FillEllipse(soft, avatar);
            using (var f = Theme.Bold(12f))
                TextRenderer.DrawText(g, currentUser.Name.Length > 0 ? currentUser.Name[..1].ToUpper() : "?", f, avatar, Theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            panel1.Paint += (_, pe) => PaintBrand(pe.Graphics);

            // The signed-in user, at the bottom of the menu.
            Title.Text = $"{currentUser.Name}\n{currentUser.Role.ArabicName()}";
            Title.Font = Theme.Semibold(10f);
            Title.ForeColor = Theme.Text;
            Title.TextAlign = ContentAlignment.MiddleRight;
            Title.RightToLeft = RightToLeft.No; // RTL would flip MiddleRight to the left edge
            Title.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            LayoutNav();
            PlaceHeader();
        }

        private void ShowPage(Label item)
        {
            activeNav = item;
            pageTitle.Text = nav[item].Text;
            pageSubtitle.Text = nav[item].Subtitle;
            PlaceHeader();
            foreach (var l in nav.Keys)
                l.Invalidate();
        }

        // ---------- Menu actions ----------

        private void label_pro_Click(object? sender, EventArgs? e)
        {
            projects1.GetCurrentUser(currentUser);
            projects1.LoadData();
            projects1.Visible = true;
            beneficiaries1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
            ShowPage(label_pro);
        }

        private void label_RV_Click(object? sender, EventArgs? e)
        {
            receiptVouchers1.GetCurrentUser(currentUser);
            receiptVouchers1.LoadData();
            receiptVouchers1.Visible = true;
            beneficiaries1.Visible = Payment.Visible = Report.Visible = projects1.Visible = account1.Visible = false;
            ShowPage(label_RV);
        }

        private void label_ben_Click_1(object sender, EventArgs e)
        {
            beneficiaries1.GetCurrentUser(currentUser);
            beneficiaries1.LoadDataBen();
            beneficiaries1.Visible = true;
            projects1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
            ShowPage(label_ben_ex);
        }

        private void labelacc_Click(object sender, EventArgs e)
        {
            account1.GetCurrentUser(currentUser);
            account1.LoadData();
            account1.Visible = true;
            projects1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = beneficiaries1.Visible = false;
            ShowPage(labelacc);
        }

        private void label_report_Click(object sender, EventArgs e)
        {
            Report.Visible = true;
            beneficiaries1.Visible = Payment.Visible = projects1.Visible = receiptVouchers1.Visible = account1.Visible = false;
            ShowPage(label_report);
        }

        private void label_PV_Click(object sender, EventArgs e)
        {
            Payment.GetCurrentUser(currentUser);
            Payment.LoadData();
            Payment.Visible = true;
            beneficiaries1.Visible = projects1.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
            ShowPage(label_PV);
        }

        private void label_dashboard_Click(object? sender, EventArgs e)
        {
            using var dashboard = new DashboardForm();
            dashboard.ShowDialog(this);
        }

        private void label_audit_Click(object? sender, EventArgs e)
        {
            using var audit = new AuditLogForm();
            audit.ShowDialog(this);
        }

        private void label_backup_Click(object? sender, EventArgs e)
        {
            if (MessageBox.Show("هل تريد اخذ نسخة احتياطية كاملة من قاعدة البيانات الان؟", "نسخة احتياطية",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                Cursor = Cursors.WaitCursor;
                string path = BackupService.BackupNow();
                MessageBox.Show($"تم حفظ النسخة الاحتياطية على خادم قاعدة البيانات:\n{path}", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "فشل النسخ الاحتياطي", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
