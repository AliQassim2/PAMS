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
            ApplyDesign();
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

        /// <summary>The look from the design canvas: a centred white card with the brand mark, Arabic labels and one wide button.</summary>
        private void ApplyDesign()
        {
            Theme.Apply(this);
            Text = "PAMS";
            RightToLeft = RightToLeft.Yes;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 520);
            panel1.Visible = false;
            AcceptButton = button1;

            const int left = 40, width = 340;
            var brand = new Panel { Bounds = new Rectangle((420 - 56) / 2, 36, 56, 56) };
            Controls.Add(brand);
            Theme.MakeCard(brand, 14, Theme.Accent, Theme.Accent);
            brand.Controls.Add(new Label { Text = "P", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = Theme.Bold(20f), ForeColor = Color.White, BackColor = Color.Transparent });

            var heading = new Label { Text = "تسجيل الدخول", Font = Theme.Bold(16f), ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(left, 104, width, 34) };
            var sub = new Label { Text = "نظام ادارة المشاريع والمدفوعات", Font = Theme.Body, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(left, 138, width, 24) };
            Controls.AddRange([heading, sub]);

            label2.Text = "اسم المستخدم";
            label3.Text = "كلمة المرور";
            foreach (var l in new[] { label2, label3 })
            {
                l.AutoSize = false;
                l.Font = Theme.Semibold(10f);
                l.TextAlign = ContentAlignment.MiddleRight;
            }
            label2.SetBounds(left, 186, width, 22);
            textBox1.Font = textBox2.Font = new Font(Theme.FontName, 12f);
            textBox1.SetBounds(left, 212, width, 32);
            label3.SetBounds(left, 262, width, 22);
            textBox2.SetBounds(left, 288, width, 32);

            button1.Text = "دخول";
            button1.Font = Theme.Semibold(12f);
            button1.SetBounds(left, 350, width, 48);

            var hint = new Label { Text = "بعد 5 محاولات خاطئة يُقفل الحساب لمدة دقيقة", Font = new Font(Theme.FontName, 9f), ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(left, 470, width, 22) };
            Controls.Add(hint);
        }
    }
}
