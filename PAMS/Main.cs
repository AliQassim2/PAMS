using PAMS.environment;
using PAMS.Models;

namespace PAMS
{
    public partial class Main : Form
    {
        private readonly UserModel currentUser;

        public Main(UserModel User)
        {
            InitializeComponent();
            currentUser = User;
            Title.Text = $"مرحبا {this.currentUser.Name}";
           switch (currentUser.Role)
            {
                case UserRole.Admin:
                    label_pro_Click(null, null);
                    break;
                case UserRole.ProjectsOfficer:
                    label_pro.Visible = true;
                    label_ben_ex.Visible = label_RV.Visible = labelacc.Visible = label_report.Visible=label_PV.Visible = false;
                    label_pro_Click(null, null);
                    break;
                case UserRole.FinanceOfficer:
                    label_RV.Visible = label_PV.Visible = true;
                    label_ben_ex.Visible = label_pro.Visible = labelacc.Visible = label_report.Visible =  false;
                    label_RV.Location=label_pro.Location;
                    label_PV.Location =label_ben_ex.Location;
                    label_RV_Click(null, null);
                    break;
                case UserRole.Observer:
                    label_pro_Click(null, null);
                    break;
                default:
                    MessageBox.Show("نوع المستخدم غير معروف.");
                    return;
            }
            // Audit log and backups are admin-only.
            label_audit.Visible = label_backup.Visible = currentUser.Role.CanManageUsers();
        }



        private void label_pro_Click(object? sender, EventArgs? e)
        {
            projects1.GetCurrentUser(currentUser);
            projects1.LoadData();
            projects1.Visible = true;
            beneficiaries1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
        }



        private void label_RV_Click(object sender, EventArgs e)
        {
            receiptVouchers1.GetCurrentUser(currentUser);
            receiptVouchers1.LoadData();
            receiptVouchers1.Visible = true;
            beneficiaries1.Visible = Payment.Visible = Report.Visible = projects1.Visible = account1.Visible = false;
        }



        private void label_ben_Click_1(object sender, EventArgs e)
        {
            beneficiaries1.GetCurrentUser(currentUser);
            beneficiaries1.LoadDataBen();
            beneficiaries1.Visible = true;
            projects1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
        }



        private void labelacc_Click(object sender, EventArgs e)
        {
            account1.GetCurrentUser(currentUser);
            account1.LoadData();
            account1.Visible = true;
            projects1.Visible = Payment.Visible = Report.Visible = receiptVouchers1.Visible = beneficiaries1.Visible = false;
        }

        private void label_report_Click(object sender, EventArgs e)
        {
           
            Report.Visible = true;
            beneficiaries1.Visible = Payment.Visible = projects1.Visible = receiptVouchers1.Visible = account1.Visible = false;
        }

        private void label_PV_Click(object sender, EventArgs e)
        {
            Payment.GetCurrentUser(currentUser);
            Payment.LoadData();
            Payment.Visible = true;
            beneficiaries1.Visible = projects1.Visible = Report.Visible = receiptVouchers1.Visible = account1.Visible = false;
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
