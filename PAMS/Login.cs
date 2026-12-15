using PAMS.environment;
using PAMS.Models;
using System.Data;

namespace PAMS
{
    public partial class Login : Form
    {
        private readonly LoginThrottle throttle = new();

        public Login()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string username = textBox1.Text.Trim();
            string password = textBox2.Text.Trim();
            string validationMessage = Validation.ValidateMultiple([username,password], ["اسم المستخدم", "كلمة المرور"]);
            UserModel user = new();
            if (validationMessage != string.Empty)
            {
                MessageBox.Show(validationMessage, "خطأ ادخال البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (throttle.LockedFor(username) is TimeSpan wait)
            {
                MessageBox.Show($"تم ايقاف تسجيل الدخول لهذا المستخدم مؤقتاً بسبب كثرة المحاولات الخاطئة. حاول بعد {Math.Ceiling(wait.TotalSeconds)} ثانية.",
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (user.Authenticate(username,password))
            {
                throttle.RecordSuccess(username);
                DB.CurrentUserId = int.Parse(user.Id);

                // The seeded account still has its default password: make the user choose a new one first.
                if (password == schemaDB.DefaultAdminPassword)
                {
                    using var change = new ChangePasswordForm(user.Id,
                        "انت تستخدم كلمة المرور الافتراضية. يجب تغييرها قبل المتابعة.");
                    if (change.ShowDialog(this) != DialogResult.OK)
                        return;
                }

                this.Hide();
                Main mainForm = new(user);
                mainForm.ShowDialog();
                this.Close();
            }
            else
            {
                throttle.RecordFailure(username);
                MessageBox.Show("اسم المستخدم او كلمة المرور غير صحيحة", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
