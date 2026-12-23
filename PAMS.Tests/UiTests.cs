using System.Drawing.Imaging;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using PAMS.environment;
using PAMS.Models;

namespace PAMS.Tests
{
    /// <summary>
    /// Opens the real windows (off-screen) against the throwaway database and uses them like a person:
    /// pick a row, press a button, save. Set PAMS_UI_SHOTS to a folder to also save a picture of each screen.
    /// </summary>
    [Collection("database")]
    public class UiTests
    {
        private const string Ben = "مؤسسة الواجهة", Exec = "شركة الواجهة", School = "ترميم مدرسة", Well = "حفر بئر";

        [DbFact]
        public void Pages_select_edit_print_and_search() => OnUiThread(() =>
        {
            Seed();
            try
            {
                var admin = new UserModel();
                Assert.True(admin.Authenticate("admin", schemaDB.DefaultAdminPassword));
                using var main = new Main(admin) { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0), ShowInTaskbar = false };
                main.Show();
                Shot(main, "projects");

                // Projects: the edit window opens on the row that was picked, and saving changes only that row.
                PamsGrid projects = VisibleGrid(main);
                Assert.False(projects.HasSelection);
                Pick(projects, "Name", Well);
                var seen = Drive(() => Click(main, "تعديل"), dialog =>
                {
                    Shot(dialog, "edit-project");
                    Assert.Equal(Well, Find<TextBox>(dialog).Single(t => t.Visible && t.Name == "textBox1").Text);
                    Assert.Equal(4000m, Find<NumericUpDown>(dialog).First(n => n.Visible).Value);
                    Assert.Equal(Ben, Find<ComboBox>(dialog).Single(c => c.Name == "comboBox2").Text);
                    Find<NumericUpDown>(dialog).First(n => n.Visible).Value = 5000m;
                    Click(dialog, "تعديل");
                });
                Assert.Contains(seen, m => m.Contains("تم تعديل المشروع"));
                Assert.Equal(5000m, Amount(Well));
                Assert.Equal(10000m, Amount(School));
                var added = (DateTime)projects.Rows[0].Cells["CreatedAt"].Value!;
                Assert.True(Math.Abs((DateTime.Now - added).TotalMinutes) < 5, $"added time {added} is not local now");

                // Search matches what is on screen; changing the text brings hidden rows back.
                TextBox search = Find<TextBox>(main).Single(t => t.Visible && t.AccessibleName == "بحث");
                search.Text = "بئر";
                Assert.Equal([Well], Shown(projects, "Name"));
                search.Text = "مدرسة";
                Assert.Equal([School], Shown(projects, "Name"));
                search.Text = "2026/10";
                Assert.Equal([Well], Shown(projects, "Name"));
                projects.Sort(projects.Columns["StartDate"]!, System.ComponentModel.ListSortDirection.Descending);
                Assert.Equal([Well], Shown(projects, "Name"));
                search.Text = "";
                Assert.True(Shown(projects, "Name").Count >= 2);

                // Payment vouchers: edit loads the right project and executor, print opens the preview.
                Menu(main, "سندات الصرف");
                PamsGrid payments = VisibleGrid(main);
                Shot(main, "payments");
                Pick(payments, "Notes", "سند البئر");
                Drive(() => Click(main, "تعديل"), dialog =>
                {
                    Shot(dialog, "edit-payment");
                    Assert.Equal(700m, Find<NumericUpDown>(dialog).First(n => n.Visible).Value);
                    Assert.Equal(Well, Find<ComboBox>(dialog).Single(c => c.Name == "comboBox1").Text);
                    Assert.Equal(Exec, Find<ComboBox>(dialog).Single(c => c.Name == "comboBox2").Text);
                    dialog.Close();
                });
                Pick(payments, "Notes", "سند البئر");
                bool previewed = false;
                Drive(() => Click(main, "طباعة"), dialog =>
                {
                    previewed = dialog is PrintPreviewDialog;
                    dialog.Close();
                });
                Assert.True(previewed);

                // Receipt vouchers.
                Menu(main, "سندات القبض");
                Pick(VisibleGrid(main), "Notes", "قبض الواجهة");
                Drive(() => Click(main, "تعديل"), dialog =>
                {
                    Assert.Equal(School, Find<ComboBox>(dialog).Single(c => c.Name == "comboBox1").Text);
                    dialog.Close();
                });

                // Beneficiaries (EF list): edit with nothing picked must warn, not open an "add" window.
                Menu(main, "الجهات المستفيدة و منفذة");
                Shot(main, "beneficiaries");
                seen = Drive(() => Click(main, "تعديل"), dialog => { dialog.Close(); Assert.Fail("a window opened with no row picked"); });
                Assert.Contains(seen, m => m.Contains("الرجاء تحديد الجهة"));
                TextBox benSearch = Find<TextBox>(main).Single(t => t.Visible && t.AccessibleName == "بحث");
                benSearch.Text = "لا يوجد";
                Assert.Empty(Shown(VisibleGrid(main), "Name"));
                benSearch.Text = "الواجهة";
                Assert.Equal([Ben], Shown(VisibleGrid(main), "Name"));
                benSearch.Text = "";

                // Add windows and the remaining screens open and draw.
                Drive(() => Click(main, "اضافة"), d => { Shot(d, "add-beneficiary"); d.Close(); });
                Menu(main, "التقرير");
                Shot(main, "reports");
                Menu(main, "الحسابات");
                Drive(() => Click(main, "اضافة"), d =>
                {
                    Shot(d, "add-user");
                    Assert.True(Find<TextBox>(d).Single(t => t.Name == "textBox3").UseSystemPasswordChar);
                    d.Close();
                });
                Drive(() => Menu(main, "لوحة المعلومات"), d => { Shot(d, "dashboard"); AssertRightToLeft(d); d.Close(); });
                Drive(() => Menu(main, "سجل التدقيق"), d => { Shot(d, "audit"); AssertRightToLeft(d); d.Close(); });
                using (var change = new ChangePasswordForm(admin.Id, "انت تستخدم كلمة المرور الافتراضية. يجب تغييرها قبل المتابعة.")
                { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 0) })
                {
                    change.Show();
                    Shot(change, "change-password");
                }
            }
            finally
            {
                Cleanup();
            }
        });

        // ---------- Data ----------

        private static string Id(string sql, string name) => DB.LoadData(sql, ("@n", name))!.Rows[0][0].ToString()!;
        private static decimal Amount(string project) =>
            (decimal)DB.LoadData("SELECT AllocatedAmount FROM Project WHERE Name = @n", ("@n", project))!.Rows[0][0];

        private static void Seed()
        {
            string admin = Id("SELECT ID FROM Users WHERE Username = @n", "admin");
            BeneficiaryModel.AddBeneficiary(Ben);
            ExecutorModel.AddExecutor(Exec);
            string ben = Id("SELECT id FROM Beneficiaries WHERE Name = @n", Ben), exec = Id("SELECT id FROM Executors WHERE Name = @n", Exec);
            ProjectModel.AddProject(new ProjectModel("", School, "1", "2026-09-01", "10000", ben, admin));
            ProjectModel.AddProject(new ProjectModel("", Well, "0", "2026-10-15", "4000", ben, admin));
            string school = Id("SELECT ID FROM Project WHERE Name = @n", School), well = Id("SELECT ID FROM Project WHERE Name = @n", Well);
            PaymentModel.AddPayment(new PaymentModel("", "2026-11-01", "500", "سند المدرسة", school, exec));
            PaymentModel.AddPayment(new PaymentModel("", "2026-11-20", "700", "سند البئر", well, exec));
            ReceiptModel.AddReceipt(new ReceiptModel("", "2026-10-01", "900", "قبض الواجهة", school));
        }

        // The other database tests check exact totals, so leave nothing behind.
        private static void Cleanup()
        {
            foreach (string table in new[] { "PaymentVoucher", "ReceiptVoucher" })
                DB.Execute($"DELETE v FROM {table} v JOIN Project p ON p.ID = v.ProjectID WHERE p.Name IN (@a, @b)", ("@a", School), ("@b", Well));
            DB.Execute("DELETE FROM Project WHERE Name IN (@a, @b)", ("@a", School), ("@b", Well));
            DB.Execute("DELETE FROM Beneficiaries WHERE Name = @n", ("@n", Ben));
            DB.Execute("DELETE FROM Executors WHERE Name = @n", ("@n", Exec));
        }

        // ---------- Driving the windows ----------

        private static void OnUiThread(Action action)
        {
            ExceptionDispatchInfo? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, threadScope: true);
                    action();
                }
                catch (Exception ex) { failure = ExceptionDispatchInfo.Capture(ex); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "the UI test hung (a dialog is probably still open)");
            failure?.Throw();
        }

        private static IEnumerable<T> Find<T>(Control root) where T : Control =>
            root.Controls.Cast<Control>().SelectMany(c => Find<T>(c).Concat(c is T t ? [t] : []));

        private static PamsGrid VisibleGrid(Form form) => Find<PamsGrid>(form).Single(g => g.Visible);

        private static void Click(Form form, string text)
        {
            Button button = Find<Button>(form).Single(b => b.Visible && b.Text == text);
            button.PerformClick();
        }

        private static void Menu(Form main, string name)
        {
            Find<NavItem>(main).Single(n => n.AccessibleName == name).AccessibilityObject.DoDefaultAction();
            Application.DoEvents();
        }

        private static void Pick(PamsGrid grid, string column, string value)
        {
            DataGridViewRow row = grid.Rows.Cast<DataGridViewRow>().Single(r => r.Cells[column].Value?.ToString() == value);
            grid.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
            Assert.True(grid.HasSelection);
        }

        private static List<string> Shown(PamsGrid grid, string column) =>
            grid.Rows.Cast<DataGridViewRow>().Where(r => r.Visible).Select(r => r.Cells[column].Value!.ToString()!).ToList();

        /// <summary>
        /// Runs an action that opens modal windows. Each new form is passed to onForm once;
        /// message boxes are closed. Returns the message texts.
        /// </summary>
        private static List<string> Drive(Action action, Action<Form> onForm)
        {
            var messages = new List<string>();
            var handled = new HashSet<Form>(Application.OpenForms.Cast<Form>());
            Exception? failure = null;
            using var timer = new System.Windows.Forms.Timer { Interval = 50 };
            timer.Tick += (_, _) =>
            {
                EnumThreadWindows(GetCurrentThreadId(), (h, _) =>
                {
                    var cls = new StringBuilder(64);
                    GetClassName(h, cls, cls.Capacity);
                    if (cls.ToString() == "#32770" && IsWindowVisible(h))
                    {
                        var text = new StringBuilder(1024);
                        GetDlgItemText(h, 0xFFFF, text, text.Capacity);
                        messages.Add(text.ToString());
                        PostMessage(h, 0x0010, 0, 0); // WM_CLOSE
                    }
                    return true;
                }, 0);
                if (Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Visible && !handled.Contains(f)) is Form form)
                {
                    handled.Add(form);
                    try { onForm(form); }
                    catch (Exception ex) { failure ??= ex; form.Close(); }
                }
            };
            timer.Start();
            action();
            timer.Stop();
            if (failure != null)
                ExceptionDispatchInfo.Throw(failure);
            return messages;
        }

        // The first item of a flow row must be the right-most one on screen.
        private static void AssertRightToLeft(Form form)
        {
            FlowLayoutPanel row = Find<FlowLayoutPanel>(form).First();
            GetWindowRect(row.Controls[0].Handle, out Rect first);
            GetWindowRect(row.Controls[^1].Handle, out Rect last);
            Assert.True(first.Left > last.Left, $"{form.Text}: first item at {first.Left}, last at {last.Left}");
        }

        private static void Shot(Form form, string name)
        {
            Application.DoEvents();
            using var image = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
            if (Environment.GetEnvironmentVariable("PAMS_UI_SHOTS") is { Length: > 0 } folder)
                image.Save(Path.Combine(Directory.CreateDirectory(folder).FullName, name + ".png"), ImageFormat.Png);
        }

        private struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out Rect rect);
        private delegate bool EnumProc(nint hwnd, nint param);
        [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumProc callback, nint param);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, StringBuilder text, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint GetDlgItemText(nint hwnd, int id, StringBuilder text, int max);
        [DllImport("user32.dll")] private static extern bool PostMessage(nint hwnd, uint message, nint wparam, nint lparam);
    }
}
