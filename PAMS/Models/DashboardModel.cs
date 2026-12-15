using PAMS.environment;
using System.Data;

namespace PAMS.Models
{
    public static class DashboardModel
    {
        /// <summary>Allocated, paid, received and remaining per project (view ProjectBalances).</summary>
        public static DataTable? GetProjectBalances() =>
            DB.LoadData("SELECT * FROM ProjectBalances ORDER BY Remaining");

        public record Totals(int Projects, decimal Allocated, decimal Paid, decimal Received, int OverBudget)
        {
            public decimal Remaining => Allocated - Paid;
        }

        public static Totals Summarise(DataTable balances)
        {
            decimal allocated = 0, paid = 0, received = 0;
            int over = 0;
            foreach (DataRow row in balances.Rows)
            {
                allocated += (decimal)row["AllocatedAmount"];
                paid += (decimal)row["Paid"];
                received += (decimal)row["Received"];
                if ((decimal)row["Remaining"] < 0) over++;
            }
            return new Totals(balances.Rows.Count, allocated, paid, received, over);
        }
    }
}
