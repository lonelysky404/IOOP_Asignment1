using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace assignment
{
    public class ViewFeedbackForm : Form
    {
        private Label lblHeader;
        private DataGridView dgvFeedbacks;
        private Panel pnlTop;

        public ViewFeedbackForm()
        {
            InitializeComponent();
            LoadFeedbacks();
        }

        private void InitializeComponent()
        {
            this.lblHeader = new Label();
            this.dgvFeedbacks = new DataGridView();
            this.pnlTop = new Panel();
            this.SuspendLayout();
            // 
            // pnlTop
            // 
            this.pnlTop.Dock = DockStyle.Top;
            this.pnlTop.Height = 48;
            this.pnlTop.Padding = new Padding(8);
            // 
            // lblHeader
            // 
            this.lblHeader.AutoSize = true;
            this.lblHeader.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblHeader.Location = new Point(12, 12);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new Size(140, 21);
            this.lblHeader.Text = "Trainer Feedbacks";
            // 
            // dgvFeedbacks
            // 
            this.dgvFeedbacks.Dock = DockStyle.Fill;
            this.dgvFeedbacks.Name = "dgvFeedbacks";
            this.dgvFeedbacks.ReadOnly = true;
            this.dgvFeedbacks.AllowUserToAddRows = false;
            this.dgvFeedbacks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.dgvFeedbacks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            // 
            // compose form
            // 
            this.pnlTop.Controls.Add(this.lblHeader);
            this.ClientSize = new Size(700, 460);
            this.Controls.Add(this.pnlTop);
            this.Controls.Add(this.dgvFeedbacks);
            this.Name = "ViewFeedbackForm";
            this.Text = "View Feedback";
            this.ResumeLayout(false);
        }

        private void LoadFeedbacks()
        {
            // Try to load feedbacks from the database (Feedback joined with Student for Name and TPNumber)
            var dt = new DataTable();
            dt.Columns.Add("FeedbackID", typeof(string));
            dt.Columns.Add("TrainerID", typeof(string));
            dt.Columns.Add("StudentID", typeof(string));
            dt.Columns.Add("StudentName", typeof(string));
            dt.Columns.Add("TPNumber", typeof(string));
            dt.Columns.Add("Message", typeof(string));

            try
            {
                using (var conn = new SqlConnection(AuthManager.ConnectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT f.FeedbackID, f.TrainerID, f.StudentID, f.Message,
                                               s.Name AS StudentName, s.TPNumber
                                        FROM Feedback f
                                        LEFT JOIN Student s ON f.StudentID = s.StudentID";
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var fid = Convert.ToString(rdr["FeedbackID"]);
                            var tid = Convert.ToString(rdr["TrainerID"]);
                            var sid = Convert.ToString(rdr["StudentID"]);
                            var msg = Convert.ToString(rdr["Message"]);
                            var sname = rdr["StudentName"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["StudentName"]);
                            var tp = rdr["TPNumber"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["TPNumber"]);
                            dt.Rows.Add(fid, tid, sid, sname, tp, msg);
                        }
                    }
                }
            }
            catch
            {
                // fallback to in-memory store if DB access fails
                var all = FeedbackStore.GetAll();
                for (int i = 0; i < all.Count; i++)
                {
                    var f = all[i];
                    dt.Rows.Add(f.Id.ToString(), string.Empty, string.Empty, string.Empty, string.Empty, f.Text);
                }
            }

            this.dgvFeedbacks.DataSource = dt;
            if (this.dgvFeedbacks.Columns.Contains("FeedbackID"))
                this.dgvFeedbacks.Columns["FeedbackID"].Visible = false;
        }
    }
}
