using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace assignment
{
    public partial class ViewIncomeReportForm : Form
    {
        public ViewIncomeReportForm()
        {
            InitializeComponent();
            // wire button events
            this.button1.Click += Button1_Click;
            this.button2.Click += Button2_Click;
        }

        private void Button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void Button1_Click(object sender, EventArgs e)
        {
            LoadReport();
        }

        private void LoadReport()
        {
            var dt = new DataTable();
            dt.Columns.Add("TrainerName", typeof(string));
            dt.Columns.Add("ModuleName", typeof(string));
            dt.Columns.Add("TotalStudents", typeof(int));
            dt.Columns.Add("TotalIncome", typeof(decimal));

            try
            {
                using (var conn = new SqlConnection(AuthManager.ConnectionString))
                using (var cmd = conn.CreateCommand())
                {
                    // For each trainer-module, count distinct students enrolled and sum paid payments
                    cmd.CommandText = @"
SELECT t.TrainerID, t.Name AS TrainerName, m.ModuleName,
       COUNT(DISTINCT e.StudentID) AS TotalStudents,
       ISNULL(SUM(CASE WHEN p.PaymentStatus = 'Paid' THEN p.Amount ELSE 0 END), 0) AS TotalIncome
FROM Trainer t
JOIN Class c ON c.TrainerID = t.TrainerID
JOIN Module m ON c.ModuleID = m.ModuleID
LEFT JOIN Enrollment e ON e.ClassID = c.ClassID
LEFT JOIN Payment p ON p.EnrollmentID = e.EnrollmentID
GROUP BY t.TrainerID, t.Name, m.ModuleName
ORDER BY t.Name, m.ModuleName";
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var trainer = rdr["TrainerName"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["TrainerName"]);
                            var module = rdr["ModuleName"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["ModuleName"]);
                            var students = rdr["TotalStudents"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["TotalStudents"]);
                            var income = rdr["TotalIncome"] == DBNull.Value ? 0m : Convert.ToDecimal(rdr["TotalIncome"]);
                            dt.Rows.Add(trainer, module, students, income);
                        }
                    }
                }
            }
            catch
            {
                // if DB fails, leave empty or could populate from in-memory stores
            }

            this.dataGridView1.DataSource = dt;
            // Optional formatting
            if (this.dataGridView1.Columns.Contains("TotalIncome"))
                this.dataGridView1.Columns["TotalIncome"].DefaultCellStyle.Format = "N2";
        }
    }
}
