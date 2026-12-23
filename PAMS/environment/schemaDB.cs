using Microsoft.Data.SqlClient;
using PAMS.Models;
using System.IO;
using System.Text.RegularExpressions;

namespace PAMS.environment
{
    internal static class schemaDB
    {
        public const string DefaultAdminPassword = "admin";

        private static readonly string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "schema.sql");
        private static readonly string dbName = AppConfig.DatabaseName;

        // The database name comes from config: escape ] so it is always one bracketed identifier.
        private static string QuotedDbName => "[" + dbName.Replace("]", "]]") + "]";

        public static void InitializeDatabase()
        {
            if (!DatabaseExists())
            {
                // Check before CREATE DATABASE: otherwise a missing script leaves an empty DB behind
                // and the next launch skips setup because the DB "exists".
                if (!File.Exists(scriptPath))
                {
                    MessageBox.Show($"Database '{dbName}' does not exist and the schema script was not found:\n{scriptPath}",
                        "Database Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Environment.Exit(1);
                }
                CreateDatabase();
                AlterCollation(); // before the script, so new text columns get the Arabic collation
                ExecuteSqlScript();
                AddAdmin();
            }
        }

        public static bool DatabaseExists()
        {
            using (SqlConnection conn = new SqlConnection(AppConfig.MasterConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @name", conn))
                {
                    cmd.Parameters.AddWithValue("@name", dbName);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public static void CreateDatabase()
        {
            using (SqlConnection conn = new SqlConnection(AppConfig.MasterConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand($"CREATE DATABASE {QuotedDbName}", conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void AlterCollation()
        {
            using (SqlConnection conn = new SqlConnection(AppConfig.MasterConnectionString))
            {
                conn.Open();

                string sql = $@"
ALTER DATABASE {QuotedDbName} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
ALTER DATABASE {QuotedDbName} COLLATE Arabic_100_CS_AI;
ALTER DATABASE {QuotedDbName} SET MULTI_USER;
";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void ExecuteSqlScript()
        {
            string script = File.ReadAllText(scriptPath);

            // Split by GO
            var commands = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                conn.Open();
                foreach (string command in commands)
                {
                    string trimmed = command.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        using (SqlCommand cmd = new SqlCommand(trimmed, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public static void AddAdmin()
        {
            // Default first-run account (admin / admin). Login forces a password change while it is still the default.
            UserModel.AddUser(
                name: "Admin",
                username: "admin",
                password: DefaultAdminPassword,
                type: "0",
                whoAdded: null
            );
        }
    }
}
