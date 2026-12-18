using System.Data;
using PAMS.environment;
using PAMS.Models;

namespace PAMS
{
    /// <summary>Totals across all projects plus a per-project balance grid. Built in code (no designer file).</summary>
    public class DashboardForm : Form
    {
        private readonly FlowLayoutPanel cards = new() { Dock = DockStyle.Top, Height = 128, Padding = new Padding(20, 16, 20, 8), WrapContents = false };
        private readonly Panel gridCard = new() { Dock = DockStyle.Fill, Padding = new Padding(1) };
        private readonly DataGridView grid = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        };

        public DashboardForm()
        {
            Text = "لوحة المعلومات";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1160, 660);
            Font = Theme.Body;
            BackColor = Theme.Background;
            cards.FlowDirection = FlowDirection.RightToLeft;
            cards.BackColor = Theme.Background;

            Theme.StyleGrid(grid);
            gridCard.Controls.Add(grid);
            var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 8, 26, 24), BackColor = Theme.Background };
            gridHost.Controls.Add(gridCard);
            Theme.MakeCard(gridCard);

            Controls.Add(gridHost);
            Controls.Add(cards);
            Load += (_, _) => LoadData();
            grid.DataBindingComplete += (_, _) => HighlightOverBudget();
            // The grid selects its first row when it is first shown; clear that so the red rows stay visible.
            Shown += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); };
        }

        private void LoadData()
        {
            DataTable? balances = DashboardModel.GetProjectBalances();
            if (balances == null)
                return;

            var t = DashboardModel.Summarise(balances);
            cards.Controls.Clear();
            AddCard("عدد المشاريع", t.Projects.ToString("N0"), Theme.Text);
            AddCard("المبالغ المخصصة", t.Allocated.ToString("N0"), Theme.Text);
            AddCard("المصروف", t.Paid.ToString("N0"), Theme.Warning);
            AddCard("المقبوض", t.Received.ToString("N0"), Theme.Info);
            AddCard("المتبقي", t.Remaining.ToString("N0"), t.Remaining < 0 ? Theme.Danger : Theme.Accent);
            AddCard("تجاوزت المخصص", t.OverBudget.ToString("N0"), t.OverBudget > 0 ? Theme.Danger : Theme.Text,
                t.OverBudget > 0 ? Theme.DangerSoft : null);

            grid.DataSource = balances;
            grid.Columns["ID"]!.Visible = false;
            grid.Columns["Name"]!.HeaderText = "المشروع";
            grid.Columns["BeneficiaryName"]!.HeaderText = "الجهة المستفيدة";
            grid.Columns["AllocatedAmount"]!.HeaderText = "المخصص";
            grid.Columns["Paid"]!.HeaderText = "المصروف";
            grid.Columns["Received"]!.HeaderText = "المقبوض";
            grid.Columns["Remaining"]!.HeaderText = "المتبقي";
            grid.Columns["Remaining"]!.DefaultCellStyle.Font = Theme.Semibold(10f);
            foreach (string c in new[] { "AllocatedAmount", "Paid", "Received", "Remaining" })
                grid.Columns[c]!.DefaultCellStyle.Format = "N0";
        }

        private void AddCard(string title, string value, Color valueColor, Color? fill = null)
        {
            var card = new Panel { Width = 170, Height = 96, Margin = new Padding(6, 0, 6, 0), Padding = new Padding(16, 12, 16, 12) };
            cards.Controls.Add(card);
            Theme.MakeCard(card, 12, fill);
            card.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = Theme.Bold(17f), ForeColor = valueColor, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleRight, ForeColor = Theme.Muted, BackColor = Color.Transparent });
        }

        private void HighlightOverBudget()
        {
            grid.ClearSelection(); // a selected row would hide the highlight
            foreach (DataGridViewRow row in grid.Rows)
                if (row.Cells["Remaining"].Value is decimal remaining && remaining < 0)
                {
                    row.DefaultCellStyle.BackColor = Theme.DangerSoft;
                    row.Cells["Remaining"].Style.ForeColor = Theme.Danger;
                }
        }
    }
}
