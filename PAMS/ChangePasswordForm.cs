using PAMS.environment;
using PAMS.Models;

namespace PAMS
{
    /// <summary>
    /// Asks the user for a new password (typed twice) and saves it.
    /// Shown automatically when someone logs in with the default admin password.
    /// Built in code, so it has no designer file.
    /// </summary>
    public class ChangePasswordForm : Form
    {
        public const int MinLength = 6;

        private readonly string userId;
        private readonly TextBox newPassword = new() { UseSystemPasswordChar = true, Width = 220 };
        private readonly TextBox confirmPassword = new() { UseSystemPasswordChar = true, Width = 220 };

        public ChangePasswordForm(string userId, string reason)
        {
            this.userId = userId;

            Text = "تغيير كلمة المرور";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Segoe UI", 10);

            var save = new Button { Text = "حفظ", AutoSize = true };
            var cancel = new Button { Text = "الغاء", AutoSize = true, DialogResult = DialogResult.Cancel };
            save.Click += Save_Click;
            AcceptButton = save;
            CancelButton = cancel;

            var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(12) };
            var info = new Label { Text = reason, AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(3, 3, 3, 12) };
            layout.Controls.Add(info, 0, 0);
            layout.SetColumnSpan(info, 2);
            layout.Controls.Add(new Label { Text = "كلمة المرور الجديدة", AutoSize = true, Anchor = AnchorStyles.Right }, 0, 1);
            layout.Controls.Add(newPassword, 1, 1);
            layout.Controls.Add(new Label { Text = "تأكيد كلمة المرور", AutoSize = true, Anchor = AnchorStyles.Right }, 0, 2);
            layout.Controls.Add(confirmPassword, 1, 2);
            var buttons = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
            buttons.Controls.AddRange([save, cancel]);
            layout.Controls.Add(buttons, 0, 3);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            Theme.Apply(this);
        }

        /// <summary>Returns an error message, or empty when the new password is acceptable.</summary>
        public static string ValidateNewPassword(string password, string confirmation)
        {
            if (password.Length < MinLength)
                return $"يجب أن تكون كلمة المرور {MinLength} أحرف على الأقل";
            if (password != confirmation)
                return "كلمتا المرور غير متطابقتين";
            if (password == schemaDB.DefaultAdminPassword)
                return "لا يمكن استخدام كلمة المرور الافتراضية";
            return string.Empty;
        }

        private void Save_Click(object? sender, EventArgs e)
        {
            string error = ValidateNewPassword(newPassword.Text, confirmPassword.Text);
            if (error != string.Empty)
            {
                MessageBox.Show(error, "خطأ ادخال البيانات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (UserModel.SetPassword(userId, newPassword.Text))
            {
                MessageBox.Show("تم تغيير كلمة المرور بنجاح", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
