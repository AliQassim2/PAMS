using System.Data;
using System.Globalization;
using PAMS.Models;
namespace PAMS
{
    public partial class Reports : UserControl
    {
        public Reports()
        {
            InitializeComponent();
            dateTimePicker1.MaxDate = DateTime.Now.AddDays(-1);
            dateTimePicker2.MaxDate = DateTime.Now;
            // The designer had fixed dates (2000 → 1 Jul 2025); default to this year up to today.
            dateTimePicker2.Value = DateTime.Today;
            dateTimePicker1.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.DataBindingComplete += (_, _) => SetArabicHeaders();
            dataGridView1.DataBindingComplete += (_, _) => dataGridView1.ClearSelection();
            textBox1.PlaceholderText = "بحث بالاسم";
            comboBox1.SelectedIndex = 0;
        }

        // Every report returns (name, total): give them Arabic headers and a thousands format.
        private void SetArabicHeaders()
        {
            if (dataGridView1.Columns.Count < 2)
                return;
            dataGridView1.Columns[0].HeaderText = "الاسم";
            dataGridView1.Columns[1].HeaderText = "المجموع";
            dataGridView1.Columns[1].DefaultCellStyle.Format = "N0";
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            dataGridView1.CurrentCell = null;
            if (dataGridView1.DataSource is not DataTable dt)
                return;
            dt.DefaultView.RowFilter = $"[Name] like '%{EscapeLikeValue(textBox1.Text)}%'";
        }

        // Escape text for a DataView LIKE filter so quotes or [ * % typed in the search box
        // don't break the filter expression (and throw).
        private static string EscapeLikeValue(string value)
        {
            var sb = new System.Text.StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (c == '\'') sb.Append("''");
                else if (c == '[' || c == ']' || c == '*' || c == '%') sb.Append('[').Append(c).Append(']');
                else sb.Append(c);
            }
            return sb.ToString();
        }


        private void comboBox1_SelectedIndexChanged(object? sender, EventArgs? e)
        {
            checkBox1.Checked = false;
            checkBox1.Visible = comboBox1.SelectedIndex == 1;
            dataGridView1.DataSource = Report.ReportData(dateTimePicker1.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dateTimePicker2.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), comboBox1.SelectedIndex);
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
                dataGridView1.DataSource = checkBox1.Checked? 
                Report.ReportData(dateTimePicker1.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dateTimePicker2.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), -1):
                Report.ReportData(dateTimePicker1.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dateTimePicker2.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), comboBox1.SelectedIndex);
        }

        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {
            comboBox1_SelectedIndexChanged(null, null);
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            comboBox1_SelectedIndexChanged(null, null);
        }
    }
}
