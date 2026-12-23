using Microsoft.Data.SqlClient;

namespace PAMS.environment
{
    /// <summary>
    /// Full database backup with BACKUP DATABASE. The .bak file is written by SQL Server itself,
    /// so the folder is on the database server (for Docker: inside the container's volume).
    /// </summary>
    public static class BackupService
    {
        public static string BackupFileName(string databaseName, DateTime at) =>
            $"{databaseName}_{at:yyyyMMdd_HHmmss}.bak";

        /// <summary>Backs up the database to the server's default backup folder and returns the full path.</summary>
        public static string BackupNow()
        {
            using var conn = new SqlConnection(AppConfig.ConnectionString);
            conn.Open();

            string folder;
            using (var cmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(4000))", conn))
                folder = cmd.ExecuteScalar() as string ?? throw new InvalidOperationException("SQL Server did not report a backup folder.");

            // The server may run on another OS (Docker = Linux): join with its own separator.
            char separator = folder.Contains('/') ? '/' : '\\';
            string path = folder.TrimEnd('/', '\\') + separator + BackupFileName(AppConfig.DatabaseName, DateTime.Now);

            string quotedDb = "[" + AppConfig.DatabaseName.Replace("]", "]]") + "]";
            using (var cmd = new SqlCommand($"BACKUP DATABASE {quotedDb} TO DISK = @path WITH INIT, CHECKSUM", conn))
            {
                cmd.Parameters.AddWithValue("@path", path);
                cmd.CommandTimeout = 600;
                cmd.ExecuteNonQuery();
            }
            return path;
        }
    }
}
