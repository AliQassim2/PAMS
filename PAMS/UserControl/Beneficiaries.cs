using PAMS.environment;
using PAMS.Models;
using System.Data;
using System.Windows.Forms;
namespace PAMS
{
    public partial class Beneficiaries : UserControl
    {
        private string currentUser = string.Empty;
        private UserRole role = UserRole.Observer;
        public Beneficiaries()
        {
            InitializeComponent();
        }

        public void GetCurrentUser(UserModel user)
        {
            currentUser = user.Id;
            role = user.Role;
        }
        public void LoadDataBen()
        {
            using(AppDbContext context = new AppDbContext())
            {
                grid.DataSource = context.Beneficiaries.ToList();
            }
            grid.Columns["id"].Visible = false;
            grid.Columns["Name"].HeaderText = "اسم الجهة المستفيدة";
            button1.Visible = button2.Visible = button3.Visible = role.CanEdit();

        }

        public void LoadDataExec()
        {
            DataTable dt = ExecutorModel.GetAllExecutor();
            grid.DataSource = dt;
            grid.Columns["id"].Visible = false;
            grid.Columns["Name"].HeaderText = "اسم الجهة المنفذة";
            button1.Visible = button2.Visible = button3.Visible = role.CanEdit();
        }

      

        private void button3_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("لم يتم اختيار العنصر المراد حذفه", "لم يتم اختيار العنصر", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
           
            string Id = grid.SelectedValue("id")?.ToString(),
             Name = grid.SelectedValue("Name")?.ToString();
            DialogResult result = MessageBox.Show($"هل انت متاكد من حذف الجهة   {Name}؟", "تاكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            { 
                if(checkBox1.Checked)
                {
                    ExecutorModel.DeleteExecutor(Id); LoadDataExec();
                }
                else
                {
                    BeneficiaryModel.DeleteBeneficiary(Id);LoadDataBen();
                }               
                
            }

        }


        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox1.Checked)
            {
                LoadDataExec();
            }
            else
            {
                LoadDataBen();
            }
        }
        private void button1_Click(object sender, EventArgs e)
        {
            if (checkBox1.Checked)
            {
                List<string> labels = ["اسم الجهة المنفذة"];
                Add_Edit Add = new("Executors", labels, [], string.Empty, currentUser);
                Add.ShowDialog();
                LoadDataExec();
            }
            else
            {
                List<string> labels = ["اسم الجهة المستفيدة"];
                Add_Edit Add = new("Beneficiaries", labels, [], string.Empty, currentUser);
                Add.ShowDialog();
                LoadDataBen();
            }

        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد الجهة المراد تعديلها", "لم يتم اختيار العنصر", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string id = grid.SelectedValue("id")?.ToString(),
             name = grid.SelectedValue("Name")?.ToString();
            if (checkBox1.Checked)
            {
                List<string> labels = ["اسم الجهة المنفذة"];
                Add_Edit Edit = new("Executors", labels, [name], id, currentUser);
                Edit.ShowDialog();
                LoadDataExec();
            }
            else
            {
                List<string> labels = ["اسم الجهة المستفيدة"];
                Add_Edit Edit = new("Beneficiaries", labels, [name], id, currentUser);
                Edit.ShowDialog();
                LoadDataBen();
            }
        }
    }
}
