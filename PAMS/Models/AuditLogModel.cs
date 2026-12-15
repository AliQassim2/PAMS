using PAMS.environment;
using System.Data;

namespace PAMS.Models
{
    public static class AuditLogModel
    {
        public static readonly string[] Tables =
            ["Project", "PaymentVoucher", "ReceiptVoucher", "Beneficiaries", "Executors", "Users"];

        /// <summary>Log entries between two dates (inclusive), newest first; table null = all tables.</summary>
        public static DataTable? GetEntries(DateTime from, DateTime to, string? table) =>
            DB.LoadData(@"
                SELECT TOP (2000) id, At, Username, ActionName, TableName, RecordID, OldValues, NewValues
                FROM infoAuditLog
                WHERE At >= @from AND At < @to AND (@table IS NULL OR TableName = @table)
                ORDER BY id DESC",
                ("@from", from.Date), ("@to", to.Date.AddDays(1)), ("@table", table));
    }
}
