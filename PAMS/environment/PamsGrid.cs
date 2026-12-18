using System.Data;

namespace PAMS.environment
{
    /// <summary>
    /// The app's read-only table: a plain WinForms DataGridView (free, no third-party licence)
    /// styled by <see cref="Theme"/>, with whole-row selection, Arabic right-to-left layout,
    /// money/date formatting and a text search.
    /// </summary>
    public class PamsGrid : DataGridView
    {
        public PamsGrid()
        {
            ReadOnly = true;
            AllowUserToAddRows = false;
            AllowUserToDeleteRows = false;
            AllowUserToResizeRows = false;
            MultiSelect = false;
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            DoubleBuffered = true;
            Theme.StyleGrid(this);
        }

        /// <summary>The page's search box, if any; its text is re-applied when the data is reloaded.</summary>
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public TextBox? SearchBox { get; set; }

        protected override void OnDataSourceChanged(EventArgs e)
        {
            base.OnDataSourceChanged(e);
            if (SearchBox is { Text.Length: > 0 } box && DataSource is DataTable)
                Filter(box.Text);
        }

        /// <summary>True when a row is selected.</summary>
        public bool HasSelection => SelectedRows.Count > 0;

        /// <summary>The value of a column in the selected row, or null when nothing is selected.</summary>
        public object? SelectedValue(string column) =>
            HasSelection && Columns.Contains(column) ? SelectedRows[0].Cells[column].Value : null;

        /// <summary>Shows only rows where some visible cell contains the text (case-insensitive). Empty shows all.</summary>
        public void Filter(string text)
        {
            text = text.Trim();
            if (DataSource is DataTable table)
            {
                table.DefaultView.RowFilter = text.Length == 0 ? string.Empty : BuildRowFilter(table, text);
                return;
            }

            // Lists (e.g. from EF Core) have no RowFilter: hide rows instead.
            if (DataSource == null)
                return;
            var binding = (CurrencyManager)BindingContext![DataSource];
            binding.SuspendBinding();
            foreach (DataGridViewRow row in Rows)
                row.Visible = text.Length == 0 || row.Cells.Cast<DataGridViewCell>()
                    .Any(c => c.Visible && c.FormattedValue?.ToString()?.Contains(text, StringComparison.OrdinalIgnoreCase) == true);
            binding.ResumeBinding();
        }

        /// <summary>A DataView filter: any visible column, converted to text, contains the search text.</summary>
        internal static string BuildRowFilter(DataTable table, string text)
        {
            string escaped = text.Replace("'", "''").Replace("[", "[[]").Replace("*", "[*]").Replace("%", "[%]");
            var parts = table.Columns.Cast<DataColumn>()
                .Select(c => $"CONVERT([{c.ColumnName.Replace("]", "\\]")}], 'System.String') LIKE '%{escaped}%'");
            return string.Join(" OR ", parts);
        }

        protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
        {
            base.OnCellFormatting(e);
            switch (e.Value)
            {
                case decimal money:
                    e.Value = money.ToString("N0");
                    e.FormattingApplied = true;
                    break;
                case DateTime date:
                    e.Value = date.TimeOfDay == TimeSpan.Zero ? date.ToString("yyyy/MM/dd") : date.ToString("yyyy/MM/dd HH:mm");
                    e.FormattingApplied = true;
                    break;
            }
        }

        protected override void OnDataBindingComplete(DataGridViewBindingCompleteEventArgs e)
        {
            base.OnDataBindingComplete(e);
            CurrentCell = null; // nothing selected until the user picks a row
            ClearSelection();
            foreach (DataGridViewColumn c in Columns)
                if (c.ValueType == typeof(decimal))
                    c.DefaultCellStyle.Font = Theme.Semibold(10f);
        }
    }
}
