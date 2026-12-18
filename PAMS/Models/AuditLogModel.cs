using PAMS.environment;
using System.Data;

namespace PAMS.Models
{
    public static class AuditLogModel
    {
        public static readonly string[] Tables =
            ["Project", "PaymentVoucher", "ReceiptVoucher", "Beneficiaries", "Executors", "Users"];

        /// <summary>
        /// Log entries between two local dates (inclusive), newest first; table null = all tables.
        /// The log stores UTC; the returned At column is converted to this PC's local time.
        /// </summary>
        public static DataTable? GetEntries(DateTime from, DateTime to, string? table)
        {
            DataTable? entries = DB.LoadData(@"
                SELECT TOP (2000) id, At, Username, ActionName, TableName, RecordID, OldValues, NewValues
                FROM infoAuditLog
                WHERE At >= @from AND At < @to AND (@table IS NULL OR TableName = @table)
                ORDER BY id DESC",
                ("@from", DateTime.SpecifyKind(from.Date, DateTimeKind.Local).ToUniversalTime()),
                ("@to", DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime()),
                ("@table", table));

            if (entries != null)
                foreach (DataRow row in entries.Rows)
                    row["At"] = DateTime.SpecifyKind((DateTime)row["At"], DateTimeKind.Utc).ToLocalTime();
            return entries;
        }
    }
}
