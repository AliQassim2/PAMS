using System.Text.Json;
using System.IO;
using Microsoft.Data.SqlClient;

namespace PAMS.environment
{
    /// <summary>
    /// Database connection settings.
    /// Resolution order (first one found wins):
    ///   1. Environment variable PAMS_CONNECTION_STRING
    ///   2. appsettings.Local.json next to the exe (git-ignored, per machine)
    ///   3. appsettings.json next to the exe
    ///   4. Built-in default: local SQL Server, Windows auth, database PAMS4
    /// </summary>
    public static class AppConfig
    {
        private const string DefaultConnectionString =
            "Data Source=.;Initial Catalog=PAMS4;Integrated Security=True;TrustServerCertificate=True";

        public static string ConnectionString { get; } = Load();

        public static string DatabaseName => new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;

        /// <summary>Same server and credentials, pointed at the master database (used to create the DB).</summary>
        public static string MasterConnectionString =>
            new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" }.ConnectionString;

        private static string Load()
        {
            string? fromEnv = Environment.GetEnvironmentVariable("PAMS_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(fromEnv))
                return fromEnv;

            foreach (string file in new[] { "appsettings.Local.json", "appsettings.json" })
            {
                string? fromFile = ReadFromFile(Path.Combine(AppContext.BaseDirectory, file));
                if (!string.IsNullOrWhiteSpace(fromFile))
                    return fromFile;
            }

            return DefaultConnectionString;
        }

        // Expects: { "ConnectionStrings": { "PAMS": "..." } }
        private static string? ReadFromFile(string path)
        {
            if (!File.Exists(path))
                return null;
            try
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out JsonElement cs) &&
                    cs.TryGetProperty("PAMS", out JsonElement value))
                    return value.GetString();
            }
            catch (JsonException ex)
            {
                MessageBox.Show($"Invalid settings file: {path}\n{ex.Message}", "Configuration Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return null;
        }
    }
}
