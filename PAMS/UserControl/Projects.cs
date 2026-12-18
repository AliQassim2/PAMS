
using PAMS.Models;
using System.Data;

namespace PAMS
{
    public partial class Projects : UserControl
    {
        private static string ProjectID = string.Empty;
        private static readonly string BeneficiarieID = string.Empty;
        private string currentUser = string.Empty;
        private UserRole role = UserRole.Observer;
        public Projects()
        {
            InitializeComponent();       
        }
        public void LoadData()
        {
            grid.DataSource = ProjectModel.GetAllProjects();

            // Hide unnecessary columns
            grid.Columns["BeneficiaryID"].Visible = false;
            grid.Columns["add_by"].Visible = false;
            grid.Columns["ID"].Visible = false;
            grid.Columns["Type"].Visible = false;

            // Set headers (captions)
            grid.Columns["Name"].HeaderText = "اسم المشروع";
            grid.Columns["TypeName"].HeaderText = "نوع المشروع";
            grid.Columns["StartDate"].HeaderText = "تاريخ البدء";
            grid.Columns["AllocatedAmount"].HeaderText = "المبلغ المخصص";
            grid.Columns["BeneficiarieName"].HeaderText = "اسم الجهة المستفيدة";
            grid.Columns["UsernameAdded"].HeaderText = "اسم المستخدم الذي قام بالاضافة";
            grid.Columns["CreatedAt"].HeaderText = "تاريخ الاضافة";

            // Set column widths
            buttonAdd.Visible = buttonEdit.Visible = buttonDelete.Visible = role.CanEdit();
        }
        public void GetCurrentUser(UserModel user)
        {
            currentUser = user.Id;
            role = user.Role;
        }
       

        private void button3_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("لم يتم اختيار العنصر المراد حذفه", "لم يتم اختيار العنصر", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? projectName = grid.SelectedValue("Name")?.ToString();
            string? projectId = grid.SelectedValue("ID")?.ToString();


            DialogResult result = MessageBox.Show($"هل انت متاكد من حذف المشروع {projectName}؟", "تاكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                if (ProjectModel.DeleteProject(projectId))
                    MessageBox.Show("تم الحذف بنجاح", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            LoadData();

        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            if (currentUser == string.Empty)
            {
                MessageBox.Show("يرجى تسجيل الدخول اولا", "خطا في تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (BeneficiaryModel.GetAllBeneficiaries().Rows.Count == 0)
            {
                MessageBox.Show("لا يوجد جهات مستفيدة مسجلة في النظام", "خطا في البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<string> labels = new List<string>() { "اسم المشروع", "نوع المشروع", "تاريخ البداء", "المبلغ المخصص له", "الجهة المستفيدة" };
            Add_Edit Add = new Add_Edit("Project", labels, [],string.Empty,currentUser);
            Add.ShowDialog();
            LoadData();

        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {

            if (!grid.HasSelection) { 
                MessageBox.Show("يرجى اختيار مشروع المراد تعديله","خطا في اختيار",MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (currentUser == string.Empty)
            {
                MessageBox.Show("يرجى تسجيل الدخول اولا", "خطا في تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (BeneficiaryModel.GetAllBeneficiaries().Rows.Count == 0)
            {
                MessageBox.Show("لا يوجد جهات مستفيدة مسجلة في النظام", "خطا في البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string ID = grid.SelectedValue("ID")?.ToString(),
                ProjectName = grid.SelectedValue("Name").ToString(),
                ProjectType = grid.SelectedValue("Type") ?.ToString(),
                StartDate = grid.SelectedValue("StartDate")?.ToString(),
                Amount= grid.SelectedValue("AllocatedAmount") ? .ToString(),
                BN = grid.SelectedValue("BeneficiaryID")?.ToString();

            List<string> labels = new List<string>() { "اسم المشروع","نوع المشروع","تاريخ البداء","المبلغ المخصص له","الجهة المستفيدة"};
            List<string> values = new List<string>() { ProjectName, ProjectType, StartDate, Amount, BN };
            Add_Edit Edit = new Add_Edit("Project",labels,values,ID ,currentUser);    
            Edit.ShowDialog();
            LoadData();
        }
    }
}
