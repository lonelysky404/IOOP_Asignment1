using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace assignment
{
    public class ManageTrainerForm : Form
    {
        private Label lblHeader;
        private DataGridView dgvTrainers;
        private Button btnAdd;
        private Button btnDelete;
        private Panel pnlTop;

        public ManageTrainerForm()
        {
            InitializeComponent();
            LoadTrainers();
        }

        private void InitializeComponent()
        {
            this.lblHeader = new Label();
            this.dgvTrainers = new DataGridView();
            this.btnAdd = new Button();
            this.btnDelete = new Button();
            this.pnlTop = new Panel();
            this.SuspendLayout();

            // pnlTop
            this.pnlTop.Dock = DockStyle.Top;
            this.pnlTop.Height = 48;
            this.pnlTop.Padding = new Padding(8);

            // lblHeader
            this.lblHeader.AutoSize = true;
            this.lblHeader.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblHeader.Location = new Point(12, 12);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new Size(140, 21);
            this.lblHeader.Text = "Manage Trainers";

            // buttons
            this.btnAdd.Location = new Point(12, 60);
            this.btnAdd.Size = new Size(120, 28);
            this.btnAdd.Text = "Add Trainer...";
            this.btnAdd.Click += new EventHandler(this.BtnAdd_Click);

            this.btnDelete.Location = new Point(140, 60);
            this.btnDelete.Size = new Size(120, 28);
            this.btnDelete.Text = "Delete Selected";
            this.btnDelete.Click += new EventHandler(this.BtnDelete_Click);

            // dgvTrainers
            this.dgvTrainers.Dock = DockStyle.Bottom;
            this.dgvTrainers.Height = 300;
            this.dgvTrainers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvTrainers.ReadOnly = true;
            this.dgvTrainers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.dgvTrainers.AllowUserToAddRows = false;

            // compose
            this.pnlTop.Controls.Add(this.lblHeader);
            this.ClientSize = new Size(700, 400);
            this.Controls.Add(this.pnlTop);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.btnDelete);
            this.Controls.Add(this.dgvTrainers);
            this.Name = "ManageTrainerForm";
            this.Text = "Manage Trainers";
            this.ResumeLayout(false);
        }

        private void LoadTrainers()
        {
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(string));
            dt.Columns.Add("Name", typeof(string));
            dt.Columns.Add("Gender", typeof(string));
            dt.Columns.Add("Email", typeof(string));
            dt.Columns.Add("Phone", typeof(string));
            dt.Columns.Add("Username", typeof(string));

            try
            {
                using (var conn = new SqlConnection(AuthManager.ConnectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT t.TrainerID AS Id, t.Name, t.Gender, t.Email, t.Phone, u.Username
                                         FROM Trainer t
                                         LEFT JOIN Users u ON t.UserID = u.UserID";
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var id = rdr["Id"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Id"]);
                            var name = rdr["Name"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Name"]);
                            var gender = rdr["Gender"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Gender"]);
                            var email = rdr["Email"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Email"]);
                            var phone = rdr["Phone"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Phone"]);
                            var username = rdr["Username"] == DBNull.Value ? string.Empty : Convert.ToString(rdr["Username"]);
                            dt.Rows.Add(id, name, gender, email, phone, username);
                        }
                    }
                }
            }
            catch
            {
                // fallback to in-memory store
                foreach (var t in TrainerStore.GetAll())
                {
                    dt.Rows.Add(t.Id, t.Name, t.Gender, t.Email, t.Phone, t.Username);
                }
            }

            this.dgvTrainers.DataSource = dt;
            if (this.dgvTrainers.Columns.Contains("Id"))
                this.dgvTrainers.Columns["Id"].Visible = false;
        }

        private void OpenAddDialog()
        {
            var dlg = new AddTrainerForm();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                TrainerStore.Add(dlg.CreatedTrainer);
                LoadTrainers();
            }
        }

        private void DeleteSelected()
        {
            if (dgvTrainers.SelectedRows.Count == 0)
            {
                MessageBox.Show("Select a trainer to delete.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var id = dgvTrainers.SelectedRows[0].Cells["Id"].Value as string;
            if (string.IsNullOrEmpty(id)) return;

            var ok = MessageBox.Show("Delete selected trainer?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ok == DialogResult.Yes)
            {
                try
                {
                    using (var conn = new SqlConnection(AuthManager.ConnectionString))
                    {
                        conn.Open();
                        using (var tx = conn.BeginTransaction())
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Connection = conn;
                            cmd.Transaction = tx;

                            // find associated UserID for this trainer
                            cmd.CommandText = "SELECT UserID FROM Trainer WHERE TrainerID = @tid";
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@tid", id);
                            string userId = null;
                            using (var rdr = cmd.ExecuteReader())
                            {
                                if (rdr.Read())
                                    userId = rdr[0] == DBNull.Value ? null : Convert.ToString(rdr[0]);
                            }

                            // delete trainer first (FK from Trainer -> Users)
                            cmd.CommandText = "DELETE FROM Trainer WHERE TrainerID = @tid2";
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@tid2", id);
                            cmd.ExecuteNonQuery();

                            // then delete user if found
                            if (!string.IsNullOrEmpty(userId))
                            {
                                cmd.CommandText = "DELETE FROM Users WHERE UserID = @uid";
                                cmd.Parameters.Clear();
                                cmd.Parameters.AddWithValue("@uid", userId);
                                cmd.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                    }

                    // remove from in-memory store as well
                    TrainerStore.RemoveById(id);
                    LoadTrainers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unable to delete trainer: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            OpenAddDialog();
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            DeleteSelected();
        }
    }
}
