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

        private static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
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
                using SqlConnection conn = GetConnection();
                conn.Open();
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Cannot connect to the database.\nError: {ex.Message}",
                    "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        public static DataTable? LoadData(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = GetConnection();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                using SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                return dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Data Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        public static bool Execute(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = GetConnection();
                conn.Open();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547) // Foreign key violation
                {
                    MessageBox.Show("لا يمكن حذف هذا البيانات لأنه مرتبط ببيانات أخرى.", "خطأ في الحذف", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else if (ex.Number == 2627) // Unique constraint violation
                {
                    MessageBox.Show("هذا السجل موجود بالفعل.", "خطأ في الإدخال", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show(ex.Message, "Execution Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return false;
            }
            return true;
        }

        public static bool Exists(string query, params (string Name, object? Value)[] parameters)
        {
            try
            {
                using SqlConnection conn = GetConnection();
                conn.Open();
                using SqlCommand cmd = BuildCommand(query, conn, parameters);
                using SqlDataReader reader = cmd.ExecuteReader();
                return reader.Read();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Check Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
