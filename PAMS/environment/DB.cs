using System.Data;
using Microsoft.Data.SqlClient;

namespace PAMS.environment
{
    /// <summary>
    /// Thin ADO.NET helper. Every value that comes from the user MUST be passed as a parameter
    /// (e.g. DB.Execute("EXEC DeleteReceipt @id", ("@id", id))), never concatenated into the SQL text.
    /// </summary>
    static internal class DB
    {
        public static string ConnectionString => AppConfig.ConnectionString;

        /// <summary>How database errors reach the user (message, title, icon). Tests replace it to throw instead of showing a dialog.</summary>
        public static Action<string, string, MessageBoxIcon> Notify { get; set; } =
            (message, title, icon) => MessageBox.Show(message, title, MessageBoxButtons.OK, icon);

        /// <summary>Id of the logged-in user; written to SESSION_CONTEXT so the audit triggers can record who made a change.</summary>
        public static int? CurrentUserId { get; set; }

        private static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        private static SqlConnection OpenConnection()
        {
            var conn = GetConnection();
            conn.Open();
            SetSessionUser(conn, CurrentUserId);
            return conn;
        }

        internal static void SetSessionUser(System.Data.Common.DbConnection conn, int? userId)
        {
            if (userId is null)
                return;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "EXEC sp_set_session_context @key = N'user_id', @value = @uid";
            var p = cmd.CreateParameter();
            p.ParameterName = "@uid";
            p.Value = userId.Value;
            cmd.Parameters.Add(p);
            cmd.ExecuteNonQuery();
        }

        private static SqlCommand BuildCommand(string query, SqlConnection conn, (string Name, object? Value)[] parameters)
        {
            var cmd = new SqlCommand(query, conn);
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
            return cmd;
        }

        public static void TestConnection()
        {
            try
            {
                using SqlConnection conn = OpenConnection();
            }
            catch (SqlException ex)
            {
                Notify($"Cannot connect to the database.\nError: {ex.Message}",
                    "Connection Error", MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        /// <summary>The database stores times in UTC (the server may run in another time zone, e.g. Docker); show them in this PC's time.</summary>
        public static DataTable? ToLocalTime(DataTable? table, string column)
        {
            if (table?.Columns.Contains(column) == true)
                foreach (DataRow row in table.Rows)
                    if (row[column] is DateTime utc)
                        row[column] = DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
            return table;
        }

        public static DataTable? LoadData(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = OpenConnection();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                using SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                return dt;
            }
            catch (Exception ex)
            {
                Notify(ex.Message, "Data Load Error", MessageBoxIcon.Error);
                return null;
            }
        }

        public static bool Execute(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = OpenConnection();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547 && ex.Message.Contains("CHECK constraint")) // e.g. amount <= 0
                {
                    Notify("القيمة المدخلة غير مسموح بها.", "خطأ في الإدخال", MessageBoxIcon.Warning);
                }
                else if (ex.Number == 547) // Foreign key violation
                {
                    Notify("لا يمكن حذف هذا البيانات لأنه مرتبط ببيانات أخرى.", "خطأ في الحذف", MessageBoxIcon.Warning);
                }
                else if (ex.Number == 2627 || ex.Number == 2601) // Unique constraint / unique index violation
                {
                    Notify("هذا السجل موجود بالفعل.", "خطأ في الإدخال", MessageBoxIcon.Warning);
                }
                else
                {
                    Notify(ex.Message, "Execution Error", MessageBoxIcon.Error);
                }
                return false;
            }
            return true;
        }

        public static bool Exists(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = OpenConnection();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                using SqlDataReader reader = cmd.ExecuteReader();
                return reader.Read();
            }
            catch (Exception ex)
            {
                Notify(ex.Message, "Check Error", MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
