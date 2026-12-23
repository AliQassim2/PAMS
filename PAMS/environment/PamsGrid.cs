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

        private string filterText = string.Empty;
        private bool applyingFilter;

        /// <summary>True when a row is selected.</summary>
        public bool HasSelection => SelectedRows.Count > 0;

        /// <summary>The value of a column in the selected row, or null when nothing is selected.</summary>
        public object? SelectedValue(string column) =>
            HasSelection && Columns.Contains(column) ? SelectedRows[0].Cells[column].Value : null;

        /// <summary>
        /// Shows only rows where a visible column contains the text, compared with what is on screen
        /// ("2026/10", "4,000,000") so hidden ids never match. Empty shows all.
        /// </summary>
        public void Filter(string text)
        {
            filterText = text.Trim();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (applyingFilter || DataSource == null || BindingContext == null)
                return;
            applyingFilter = true;
            var binding = (CurrencyManager)BindingContext[DataSource];
            try
            {
                ClearCurrent(); // the current row cannot be hidden
                binding.SuspendBinding();
                foreach (DataGridViewRow row in Rows)
                    row.Visible = filterText.Length == 0 || row.Cells.Cast<DataGridViewCell>()
                        .Any(c => c.OwningColumn!.Visible && Matches(c.FormattedValue?.ToString(), c.Value is decimal, filterText));
            }
            finally
            {
                binding.ResumeBinding();
                ClearCurrent();
                applyingFilter = false;
            }
        }

        /// <summary>Case-insensitive "contains"; amounts also match without their thousands separators.</summary>
        internal static bool Matches(string? shown, bool isMoney, string text) =>
            shown != null && (shown.Contains(text, StringComparison.OrdinalIgnoreCase)
                || isMoney && shown.Replace(",", "").Contains(text));

        private void ClearCurrent()
        {
            CurrentCell = null;
            ClearSelection();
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
            if (applyingFilter)
                return;
            ClearCurrent(); // nothing selected until the user picks a row
            foreach (DataGridViewColumn c in Columns)
                if (c.ValueType == typeof(decimal))
                    c.DefaultCellStyle.Font = Theme.Semibold(10f);
            if (filterText.Length > 0)
                ApplyFilter(); // reloading or sorting shows every row again
        }
    }
}
