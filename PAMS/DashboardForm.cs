using System.Data;
using PAMS.Models;

namespace PAMS
{
    /// <summary>Totals across all projects plus a per-project balance grid. Built in code (no designer file).</summary>
    public class DashboardForm : Form
    {
        private readonly FlowLayoutPanel cards = new() { Dock = DockStyle.Top, Height = 110, Padding = new Padding(8) };
        private readonly DataGridView grid = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false
        };

        public DashboardForm()
        {
            Text = "لوحة المعلومات";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1120, 640);
            Font = new Font("Segoe UI", 10);
            cards.FlowDirection = FlowDirection.RightToLeft;

            Controls.Add(grid);
            Controls.Add(cards);
            Load += (_, _) => LoadData();
            // Six cards must fit on one row.
            cards.WrapContents = false;
            grid.DataBindingComplete += (_, _) => HighlightOverBudget();
        }

        private void LoadData()
        {
            DataTable? balances = DashboardModel.GetProjectBalances();
            if (balances == null)
                return;

            var t = DashboardModel.Summarise(balances);
            cards.Controls.Clear();
            AddCard("عدد المشاريع", t.Projects.ToString("N0"));
            AddCard("المبالغ المخصصة", t.Allocated.ToString("N0"));
            AddCard("المصروف", t.Paid.ToString("N0"));
            AddCard("المقبوض", t.Received.ToString("N0"));
            AddCard("المتبقي", t.Remaining.ToString("N0"));
            AddCard("مشاريع تجاوزت المخصص", t.OverBudget.ToString("N0"), t.OverBudget > 0 ? Color.MistyRose : null);

            grid.DataSource = balances;
            grid.Columns["ID"]!.Visible = false;
            grid.Columns["Name"]!.HeaderText = "المشروع";
            grid.Columns["BeneficiaryName"]!.HeaderText = "الجهة المستفيدة";
            grid.Columns["AllocatedAmount"]!.HeaderText = "المخصص";
            grid.Columns["Paid"]!.HeaderText = "المصروف";
            grid.Columns["Received"]!.HeaderText = "المقبوض";
            grid.Columns["Remaining"]!.HeaderText = "المتبقي";
            foreach (string c in new[] { "AllocatedAmount", "Paid", "Received", "Remaining" })
                grid.Columns[c]!.DefaultCellStyle.Format = "N0";
        }

        private void AddCard(string title, string value, Color? back = null)
        {
            var card = new Panel { Width = 160, Height = 90, Margin = new Padding(6), BackColor = back ?? Color.AliceBlue, BorderStyle = BorderStyle.FixedSingle };
            card.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 16, FontStyle.Bold) });
            card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleCenter });
            cards.Controls.Add(card);
        }

        private void HighlightOverBudget()
        {
            grid.ClearSelection(); // a selected row would hide the highlight
            foreach (DataGridViewRow row in grid.Rows)
                if (row.Cells["Remaining"].Value is decimal remaining && remaining < 0)
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
        }
    }
}
