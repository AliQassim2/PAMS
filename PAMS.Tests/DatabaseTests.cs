using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using PAMS.environment;
using PAMS.Models;

namespace PAMS.Tests
{
    /// <summary>
    /// Runs only when PAMS_TEST_CONNECTION points at a SQL Server (e.g. the docker-compose one):
    ///   $env:PAMS_TEST_CONNECTION = "Server=localhost,14333;User ID=sa;Password=...;TrustServerCertificate=True"
    /// Creates a throwaway database with the real first-run code (schemaDB), then drops it.
    /// </summary>
    public sealed class DbFactAttribute : FactAttribute
    {
        public DbFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DatabaseFixture.EnvVar)))
                Skip = $"Set {DatabaseFixture.EnvVar} to run database tests.";
        }
    }

    public sealed class DatabaseFixture : IDisposable
    {
        public const string EnvVar = "PAMS_TEST_CONNECTION";
        public string DatabaseName { get; } = "PAMS_Test_" + Guid.NewGuid().ToString("N")[..8];
        private readonly string? serverConnection;

        public DatabaseFixture()
        {
            serverConnection = Environment.GetEnvironmentVariable(EnvVar);
            if (string.IsNullOrWhiteSpace(serverConnection))
                return;

            // The app reads PAMS_CONNECTION_STRING once; point it at a fresh database before anything touches AppConfig.
            var builder = new SqlConnectionStringBuilder(serverConnection) { InitialCatalog = DatabaseName };
            Environment.SetEnvironmentVariable("PAMS_CONNECTION_STRING", builder.ConnectionString);

            // No dialogs in tests: surface database errors as exceptions.
            DB.Notify = (message, title, _) => throw new InvalidOperationException($"{title}: {message}");

            schemaDB.InitializeDatabase();
        }

        public void Dispose()
        {
            if (string.IsNullOrWhiteSpace(serverConnection))
                return;
            SqlConnection.ClearAllPools();
            var builder = new SqlConnectionStringBuilder(serverConnection) { InitialCatalog = "master" };
            using var conn = new SqlConnection(builder.ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                $"ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}];", conn);
            cmd.ExecuteNonQuery();
        }
    }

    [CollectionDefinition("database", DisableParallelization = true)]
    public class DatabaseCollection : ICollectionFixture<DatabaseFixture>;

    [Collection("database")]
    public class DatabaseTests(DatabaseFixture fixture)
    {
        private static object? Scalar(string sql, params (string, object?)[] args) =>
            DB.LoadData(sql, args)!.Rows[0][0];

        private static string AdminId() => Scalar("SELECT ID FROM Users WHERE Username = 'admin'")!.ToString()!;

        [DbFact]
        public void Schema_is_created_with_a_salted_admin_who_can_log_in()
        {
            Assert.Equal(fixture.DatabaseName, AppConfig.DatabaseName);
            string stored = Scalar("SELECT [Password] FROM Users WHERE Username = 'admin'")!.ToString()!;
            Assert.StartsWith("pbkdf2$", stored);

            var user = new UserModel();
            Assert.True(user.Authenticate("admin", schemaDB.DefaultAdminPassword));
            Assert.Equal(UserRole.Admin, user.Role);
            Assert.Equal(string.Empty, user.Password); // hash not kept in memory
            Assert.False(new UserModel().Authenticate("admin", "wrong"));
        }

        [DbFact]
        public void Sql_injection_in_login_does_not_bypass_the_password()
        {
            Assert.False(new UserModel().Authenticate("admin' --", "x"));
            Assert.False(new UserModel().Authenticate("' OR 1=1 --", "x"));
        }

        [DbFact]
        public void Legacy_fixed_salt_password_is_upgraded_at_login()
        {
            Assert.True(UserModel.AddUser("Legacy", "legacy", "pw-123456", "3", AdminId()));
            string legacy = Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes("pw-123456"), Encoding.UTF8.GetBytes("say my name"), 10000, HashAlgorithmName.SHA256, 32));
            DB.Execute("UPDATE Users SET [Password] = @p WHERE Username = 'legacy'", ("@p", legacy));

            Assert.True(new UserModel().Authenticate("legacy", "pw-123456"));
            Assert.StartsWith("pbkdf2$", Scalar("SELECT [Password] FROM Users WHERE Username = 'legacy'")!.ToString());
        }

        [DbFact]
        public void Projects_vouchers_reports_dashboard_and_audit_work_end_to_end()
        {
            DB.CurrentUserId = int.Parse(AdminId());

            // Beneficiary through EF Core (with a quote in the name), executor through ADO.NET.
            Assert.True(BeneficiaryModel.AddBeneficiary("جهة O'Brien"));
            Assert.True(ExecutorModel.AddExecutor("شركة المنفذ"));
            string benId = Scalar("SELECT id FROM Beneficiaries WHERE Name = @n", ("@n", "جهة O'Brien"))!.ToString()!;
            string exId = Scalar("SELECT id FROM Executors WHERE Name = @n", ("@n", "شركة المنفذ"))!.ToString()!;

            Assert.True(ProjectModel.AddProject(new ProjectModel("", "مشروع تجريبي", "0", "2026-01-15", "1000", benId, AdminId())));
            string projectId = Scalar("SELECT ID FROM Project WHERE Name = N'مشروع تجريبي'")!.ToString()!;
            Assert.Equal("جهة O'Brien", new ProjectModel(projectId).BeneficiaryName);

            Assert.True(PaymentModel.AddPayment(new PaymentModel("", "2026-02-01", "400", "دفعة اولى", projectId, exId)));
            Assert.True(ReceiptModel.AddReceipt(new ReceiptModel("", "2026-02-02", "100", "", projectId)));

            // Overspend check reads what is already paid.
            Assert.Equal((1000m, 400m), PaymentModel.GetProjectSpending(projectId));
            string paymentId = PaymentModel.GetAllPayments()!.Rows[0]["id"].ToString()!;
            Assert.Equal((1000m, 0m), PaymentModel.GetProjectSpending(projectId, paymentId));

            // Reports (all four kinds) for the date range.
            static decimal Total(DataTable t) => (decimal)t.Rows[0]["Totle amount"];
            Assert.Equal(100m, Total(Report.ReportData("2026-01-01", "2026-12-31", 0)));
            Assert.Equal(400m, Total(Report.ReportData("2026-01-01", "2026-12-31", 1)));
            Assert.Equal(400m, Total(Report.ReportData("2026-01-01", "2026-12-31", -1)));
            Assert.Equal(1000m, Total(Report.ReportData("2026-01-01", "2026-12-31", 2)));
            Assert.Empty(Report.ReportData("2025-01-01", "2025-12-31", 0).Rows);

            // Dashboard view.
            var totals = DashboardModel.Summarise(DashboardModel.GetProjectBalances()!);
            Assert.Equal(1000m, totals.Allocated);
            Assert.Equal(400m, totals.Paid);
            Assert.Equal(100m, totals.Received);
            Assert.Equal(600m, totals.Remaining);

            // Edit and delete go through the procedures too.
            Assert.True(PaymentModel.UpdatePayment(new PaymentModel(paymentId, "2026-02-01", "450", "معدل", projectId, exId)));
            Assert.Equal(450m, (decimal)Scalar("SELECT Amount FROM PaymentVoucher WHERE id = @id", ("@id", int.Parse(paymentId)))!);

            // Audit log recorded who did it, and from EF Core as well.
            DataTable log = AuditLogModel.GetEntries(DateTime.Today.AddDays(-1), DateTime.Today, null)!;
            Assert.Contains(log.AsEnumerable(), r => (string)r["TableName"] == "Project" && (string)r["Username"] == "admin");
            Assert.Contains(log.AsEnumerable(), r => (string)r["TableName"] == "Beneficiaries" && (string)r["Username"] == "admin");
            Assert.Contains(log.AsEnumerable(), r => (string)r["TableName"] == "PaymentVoucher" && (string)r["ActionName"] == "تعديل");
            Assert.DoesNotContain(log.AsEnumerable(), r => r["NewValues"] is string s && s.Contains("pbkdf2"));

            // Stored in UTC, shown in local time: the newest entry is from just now.
            var newest = (DateTime)log.Rows[0]["At"];
            Assert.True(Math.Abs((DateTime.Now - newest).TotalMinutes) < 5, $"audit time {newest} is not local now {DateTime.Now}");
        }

        [DbFact]
        public void Zero_amount_is_rejected_by_the_database()
        {
            // The form blocks it first; the CHECK constraint is the safety net.
            DB.Execute("INSERT INTO Beneficiaries (Name) VALUES (N'جهة الاختبار')");
            DB.Execute(@"INSERT INTO Project (Name, [Type], StartDate, AllocatedAmount, BeneficiaryID, add_by)
                         SELECT N'مشروع الصفر', 0, '2026-01-01', 10, b.id, u.ID
                         FROM Beneficiaries b, Users u WHERE b.Name = N'جهة الاختبار' AND u.Username = 'admin'");
            string projectId = Scalar("SELECT ID FROM Project WHERE Name = N'مشروع الصفر'")!.ToString()!;

            var ex = Assert.Throws<InvalidOperationException>(() =>
                ReceiptModel.AddReceipt(new ReceiptModel("", "2026-01-01", "0", "", projectId)));
            Assert.Contains("غير مسموح", ex.Message);
        }

        [DbFact]
        public void Audit_log_cannot_be_edited_or_deleted()
        {
            Assert.Throws<InvalidOperationException>(() => DB.Execute("DELETE FROM AuditLog"));
            Assert.Throws<InvalidOperationException>(() => DB.Execute("UPDATE AuditLog SET TableName = 'x'"));
        }

        [DbFact]
        public void Backup_writes_a_full_backup()
        {
            string path = BackupService.BackupNow();
            Assert.EndsWith(".bak", path);
            int count = Convert.ToInt32(Scalar(
                "SELECT COUNT(*) FROM msdb.dbo.backupset WHERE database_name = @db AND type = 'D'", ("@db", fixture.DatabaseName)));
            Assert.True(count >= 1);
        }
    }
}
