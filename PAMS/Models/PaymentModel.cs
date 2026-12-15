using PAMS.environment;
using System.Data;

namespace PAMS.Models
{
    public class PaymentModel
    {
        public string Id { get; set; }
        public string Date { get; set; }
        public string Amount { get; set; }
        public string note { get; set; } // Notes
        public string ProjectId { get; set; }
        public string ExecutorId { get; set; }
        public PaymentModel(string id, string date, string amount, string note, string projectId, string executorId)
        {
            Id = id;
            Date = date;
            Amount = amount;
            this.note = note;
            ProjectId = projectId;
            ExecutorId = executorId;
        }
        public static DataTable GetAllPayments()
        {
            return DB.LoadData("SELECT * FROM [PaymentVouchers]");
        }
        public static bool AddPayment(PaymentModel data)
        {
            return DB.Execute("EXEC AddPayment @date, @amount, @note, @projectId, @executorId",
                ("@date", SqlValues.Date(data.Date)), ("@amount", SqlValues.Money(data.Amount)), ("@note", data.note),
                ("@projectId", SqlValues.Id(data.ProjectId)), ("@executorId", SqlValues.Id(data.ExecutorId)));
        }
        public static bool UpdatePayment(PaymentModel data)
        {
            return DB.Execute("EXEC UpdatePayment @date, @amount, @note, @projectId, @executorId, @id",
                ("@date", SqlValues.Date(data.Date)), ("@amount", SqlValues.Money(data.Amount)), ("@note", data.note),
                ("@projectId", SqlValues.Id(data.ProjectId)), ("@executorId", SqlValues.Id(data.ExecutorId)), ("@id", SqlValues.Id(data.Id)));
        }
        /// <summary>
        /// A project's allocated amount and what has been paid against it so far,
        /// not counting the voucher being edited (excludeVoucherId).
        /// </summary>
        public static (decimal Allocated, decimal Paid)? GetProjectSpending(string projectId, string? excludeVoucherId = null)
        {
            DataTable? dt = DB.LoadData(@"
                SELECT p.AllocatedAmount,
                       (SELECT ISNULL(SUM(v.Amount), 0) FROM PaymentVoucher v
                        WHERE v.ProjectID = p.ID AND (@excludeId IS NULL OR v.id <> @excludeId)) AS Paid
                FROM Project p WHERE p.ID = @projectId",
                ("@projectId", SqlValues.Id(projectId)), ("@excludeId", SqlValues.OptionalId(excludeVoucherId)));
            if (dt == null || dt.Rows.Count == 0)
                return null;
            return ((decimal)dt.Rows[0]["AllocatedAmount"], (decimal)dt.Rows[0]["Paid"]);
        }

        public static bool ExceedsAllocation(decimal allocated, decimal paidSoFar, decimal amount) =>
            paidSoFar + amount > allocated;

        public static bool DeletePayment(string id)
        {
            return DB.Execute("EXEC DeletePayment @id", ("@id", SqlValues.Id(id)));
        }
    }
}
