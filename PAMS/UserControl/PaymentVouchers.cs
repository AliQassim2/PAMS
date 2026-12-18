using PAMS.environment;
using PAMS.Models;
using System.Data;

namespace PAMS
{
    public partial class PaymentVouchers : UserControl
    {
        private string currentUser = string.Empty;
        private UserRole role = UserRole.Observer;
        public PaymentVouchers()
        {
            InitializeComponent();
        }
        public void LoadData()
        {
            grid.DataSource = PaymentModel.GetAllPayments();
            grid.Columns["id"].Visible = false;
            grid.Columns["ProjectID"].Visible = false;
            grid.Columns["ExecutorID"].Visible = false;
            grid.Columns["Project Name"].HeaderText = "اسم المشروع";
            grid.Columns["Executor Name"].HeaderText = "اسم الجهة المنفذة";
            grid.Columns["Date"].HeaderText = "تاريخ الدفع";
            grid.Columns["Amount"].HeaderText = "المبلغ المدفوع";
            grid.Columns["Notes"].HeaderText = "الملاحظات";
            button1.Visible = button2.Visible = button3.Visible = role.CanEdit();
        }
        public void GetCurrentUser(UserModel user)
        {
            currentUser = user.Id;
            role = user.Role;
        }
        

        private void button1_Click(object sender, EventArgs e)
        {
            if (ProjectModel.GetAllProjects().Rows.Count == 0)
            {
                MessageBox.Show("لا يوجد جهات مشاريع مسجلة في النظام", "خطا في البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<string> labels = new List<string>() { "تاريخ الموصل", "المبلغ", "الملاحضات", "المشروع", "الجهة المنفذة" };
            Add_Edit Add = new("PaymentVouchers", labels, [], string.Empty);
            Add.ShowDialog();
            LoadData(); // Reload data after adding or editing
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد صف واحد على الأقل للتعديل.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (ProjectModel.GetAllProjects().Rows.Count == 0)
            {
                MessageBox.Show("لا يوجد  مشاريع مسجلة في النظام", "خطا في البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<string> labels = new List<string>() { "تاريخ الموصل", "المبلغ", "الملاحضات", "المشروع", "الجهة المنفذة" };
            string id = grid.SelectedValue("id")?.ToString();
            string date = grid.SelectedValue("Date")?.ToString();
            string amount = grid.SelectedValue("Amount")?.ToString();
            string notes = grid.SelectedValue("Notes")?.ToString();
            string projectID = grid.SelectedValue("ProjectID")?.ToString();
            string executorID = grid.SelectedValue("ExecutorID")?.ToString();
            List<string> values = new List<string>() { date, amount, notes, projectID, executorID };
            Add_Edit edit = new("PaymentVouchers", labels, values, id);
            edit.ShowDialog();
            LoadData();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد صف واحد على الأقل للحذف.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string id = grid.SelectedValue("id")?.ToString();
            string projectName = grid.SelectedValue("Project Name")?.ToString();
            DialogResult result = MessageBox.Show($"هل أنت متأكد أنك تريد حذف السجل الخاص بالمشروع '{projectName}'؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                if (PaymentModel.DeletePayment(id))
                {
                    MessageBox.Show("تم حذف السجل بنجاح.", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData(); // Reload data after deletion
                }
                else
                {
                    MessageBox.Show("حدث خطأ أثناء حذف السجل.", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void buttonPrint_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد السند المراد طباعته.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            object Cell(string column) => grid.SelectedValue(column);
            var data = new VoucherPrintData(
                IsPayment: true,
                Number: Cell("id")?.ToString() ?? "",
                Date: Convert.ToDateTime(Cell("Date")),
                Amount: Convert.ToDecimal(Cell("Amount")),
                ProjectName: Cell("Project Name")?.ToString() ?? "",
                ExecutorName: Cell("Executor Name")?.ToString(),
                Notes: Cell("Notes")?.ToString());
            VoucherPrinter.ShowPreview(data, FindForm());
        }
    }
}
