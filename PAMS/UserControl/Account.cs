using PAMS.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PAMS
{
    public partial class Account : UserControl
    {
        private string currentUser = string.Empty;
        private UserRole role = UserRole.Observer;
        public Account()
        {
            InitializeComponent();

        }
        public void LoadData()
        {
            grid.DataSource = UserModel.GetAllUsers(currentUser,"[ID]\r\n      ,[Name]\r\n      ,[Username]\r\n          ,[UserType]\r\n      ,[Created_at]\r\n      ,[who_added]\r\n      ,[WhoAddedType],Type");
            grid.Columns["ID"].Visible = false;
            grid.Columns["Type"].Visible = false;
            grid.Columns["Name"].HeaderText="الاسم";
            grid.Columns["Username"].HeaderText = "اسم المستخدم";
            grid.Columns["UserType"].HeaderText = "نوع المستخدم";
            grid.Columns["Created_at"].HeaderText = "تاريخ الانشاء";
            grid.Columns["who_added"].HeaderText = "من قام بالاضافة";
            grid.Columns["WhoAddedType"].HeaderText = "نوع من قام بالاضافة";
            buttonAdd.Visible = buttonEdit.Visible = buttonDelete.Visible = role.CanEdit();
        }
        public void GetCurrentUser(UserModel user)
        {
            currentUser = user.Id;
            role = user.Role;
        }
        private void buttonAdd_Click(object sender, EventArgs e)
        {
            Add_Edit add = new("users", ["الاسم", "اسم المستخدم", "كلمة المرور", "نوع المستخدم"], [],string.Empty,currentUser);

            add.ShowDialog();
            LoadData();
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد صف واحد على الأقل للتعديل.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string name= grid.SelectedValue("Name").ToString();
            string username = grid.SelectedValue("Username").ToString();
            string type = grid.SelectedValue("Type").ToString();
            string id = grid.SelectedValue("ID").ToString();
            Add_Edit edit = new("users", ["الاسم", "اسم المستخدم", "كلمة المرور", "نوع المستخدم"], [name,username,type],id, currentUser);
            edit.ShowDialog();
            LoadData();
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            if (!grid.HasSelection)
            {
                MessageBox.Show("الرجاء تحديد صف واحد على الأقل للحذف.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string id = grid.SelectedValue("ID").ToString();

            string name = grid.SelectedValue("Name").ToString();

            DialogResult result = MessageBox.Show($":هل أنت متأكد أنك تريد حذف هذا المستخدم{name}؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                UserModel.DeleteUser(id);
                LoadData();
            }
            
        }
    }
}
