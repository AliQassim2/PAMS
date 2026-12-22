using System.Data;
using PAMS.environment;
using PAMS.Models;

namespace PAMS
{
    /// <summary>Read-only view of the audit log with date and table filters. Built in code (no designer file).</summary>
    public class AuditLogForm : Form
    {
        private readonly DateTimePicker from = new() { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DateTimePicker to = new() { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly ComboBox table = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        private readonly DataGridView grid = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
        };

        public AuditLogForm()
        {
            Text = "سجل التدقيق";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1100, 650);
            Font = new Font("Segoe UI", 10);

            from.Value = DateTime.Today.AddDays(-30);
            to.Value = DateTime.Today;
            table.Items.Add("كل الجداول");
            table.Items.AddRange(AuditLogModel.Tables);
            table.SelectedIndex = 0;

            var refresh = new Button { Text = "عرض", AutoSize = true };
            refresh.Click += (_, _) => LoadData();

            var filters = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6), FlowDirection = FlowDirection.LeftToRight };
            filters.Controls.AddRange([
                new Label { Text = "من", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, from,
                new Label { Text = "الى", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, to,
                new Label { Text = "الجدول", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, table,
                refresh
            ]);

            Controls.Add(grid);
            Controls.Add(filters);
            Load += (_, _) => LoadData();
            Theme.Apply(this);
            filters.BackColor = Theme.Background;
            filters.Height = 56;
            filters.Padding = new Padding(14, 9, 14, 6);
        }

        private void LoadData()
        {
            string? selectedTable = table.SelectedIndex > 0 ? table.SelectedItem!.ToString() : null;
            DataTable? entries = AuditLogModel.GetEntries(from.Value, to.Value, selectedTable);
            if (entries == null)
                return;
            grid.DataSource = entries;
            grid.Columns["id"]!.Visible = false;
            grid.Columns["At"]!.HeaderText = "الوقت";
            grid.Columns["At"]!.DefaultCellStyle.Format = "yyyy/MM/dd HH:mm";
            grid.Columns["Username"]!.HeaderText = "المستخدم";
            grid.Columns["ActionName"]!.HeaderText = "العملية";
            grid.Columns["TableName"]!.HeaderText = "الجدول";
            grid.Columns["RecordID"]!.HeaderText = "رقم السجل";
            grid.Columns["OldValues"]!.HeaderText = "القيم السابقة";
            grid.Columns["NewValues"]!.HeaderText = "القيم الجديدة";
            grid.ClearSelection();
        }
    }
}
