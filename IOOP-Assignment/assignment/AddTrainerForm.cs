using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace assignment
{
    public class AddTrainerForm : Form
    {
        private Label lblId, lblName, lblGender, lblEmail, lblPhone, lblUsername, lblPassword;
        private TextBox txtId, txtName, txtEmail, txtPhone, txtUsername, txtPassword;
        private ComboBox comboGender;
        private Button btnOk;

        public Trainer CreatedTrainer { get; private set; }

        public AddTrainerForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.lblId = new Label();
            this.lblName = new Label();
            this.lblGender = new Label();
            this.lblEmail = new Label();
            this.lblPhone = new Label();
            this.lblUsername = new Label();
            this.lblPassword = new Label();

            this.txtId = new TextBox();
            this.txtName = new TextBox();
            this.txtEmail = new TextBox();
            this.txtPhone = new TextBox();
            this.txtUsername = new TextBox();
            this.txtPassword = new TextBox();

            this.comboGender = new ComboBox();

            this.btnOk = new Button();

            this.SuspendLayout();

            // Row 1 - Id
            this.lblId.AutoSize = true;
            this.lblId.Location = new Point(12, 12);
            this.lblId.Text = "Id:";
            this.txtId.Location = new Point(120, 9);
            this.txtId.Size = new Size(200, 23);

            // Row 2 - Name
            this.lblName.AutoSize = true;
            this.lblName.Location = new Point(12, 42);
            this.lblName.Text = "Name:";
            this.txtName.Location = new Point(120, 39);
            this.txtName.Size = new Size(200, 23);

            // Row 3 - Gender
            this.lblGender.AutoSize = true;
            this.lblGender.Location = new Point(12, 72);
            this.lblGender.Text = "Gender:";
            this.comboGender.Location = new Point(120, 69);
            this.comboGender.Size = new Size(200, 23);
            this.comboGender.DropDownStyle = ComboBoxStyle.DropDownList;
            this.comboGender.Items.AddRange(new object[] { "Male", "Female", "Other" });

            // Row 4 - Email
            this.lblEmail.AutoSize = true;
            this.lblEmail.Location = new Point(12, 102);
            this.lblEmail.Text = "Email:";
            this.txtEmail.Location = new Point(120, 99);
            this.txtEmail.Size = new Size(200, 23);

            // Row 5 - Phone
            this.lblPhone.AutoSize = true;
            this.lblPhone.Location = new Point(12, 132);
            this.lblPhone.Text = "Phone:";
            this.txtPhone.Location = new Point(120, 129);
            this.txtPhone.Size = new Size(200, 23);

            // Row 6 - Username
            this.lblUsername.AutoSize = true;
            this.lblUsername.Location = new Point(12, 162);
            this.lblUsername.Text = "Username:";
            this.txtUsername.Location = new Point(120, 159);
            this.txtUsername.Size = new Size(200, 23);

            // Row 7 - Password
            this.lblPassword.AutoSize = true;
            this.lblPassword.Location = new Point(12, 192);
            this.lblPassword.Text = "Password:";
            this.txtPassword.PasswordChar = '*';
            this.txtPassword.Location = new Point(120, 189);
            this.txtPassword.Size = new Size(200, 23);

            // OK button
            this.btnOk.Location = new Point(120, 228);
            this.btnOk.Size = new Size(90, 30);
            this.btnOk.Text = "OK";
            this.btnOk.UseVisualStyleBackColor = true;
            this.btnOk.Click += new EventHandler(this.BtnOk_Click);

            this.ClientSize = new Size(360, 280);
            this.Controls.AddRange(new Control[] {
                lblId, txtId,
                lblName, txtName,
                lblGender, comboGender,
                lblEmail, txtEmail,
                lblPhone, txtPhone,
                lblUsername, txtUsername,
                lblPassword, txtPassword,
                btnOk
            });
            this.Name = "AddTrainerForm";
            this.Text = "Add Trainer";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void OnOk()
        {
            // simple validation
            if (string.IsNullOrWhiteSpace(txtId.Text) || string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Please fill required fields: Id, Name, Username, Password", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var uid = txtId.Text.Trim();
            var uname = txtUsername.Text.Trim();
            var pwd = txtPassword.Text;
            var name = txtName.Text.Trim();
            var gender = comboGender.SelectedItem as string ?? string.Empty;
            var email = txtEmail.Text.Trim();
            var phone = txtPhone.Text.Trim();

            // attempt to save into database (Users + Trainer)
            try
            {
                using (var conn = new SqlConnection(AuthManager.ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    using (var cmd = conn.CreateCommand())
                    {
                        // ensure command uses the open connection and transaction
                        cmd.Connection = conn;
                        cmd.Transaction = tx;

                        // insert into Users
                        cmd.CommandText = "INSERT INTO Users (UserID, Username, Password, Role) VALUES (@uid, @uname, @pwd, @role)";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@uid", uid);
                        cmd.Parameters.AddWithValue("@uname", uname);
                        cmd.Parameters.AddWithValue("@pwd", pwd);
                        cmd.Parameters.AddWithValue("@role", "Trainer");
                        cmd.ExecuteNonQuery();

                        // derive a TrainerID. If the supplied uid starts with 'U' produce 'T' + rest, otherwise prefix with 'T'
                        string trainerId;
                        if (uid.StartsWith("U", StringComparison.OrdinalIgnoreCase) && uid.Length > 1)
                            trainerId = "T" + uid.Substring(1);
                        else if (uid.StartsWith("T", StringComparison.OrdinalIgnoreCase))
                            trainerId = uid;
                        else
                            trainerId = "T" + uid;

                        // insert into Trainer
                        cmd.CommandText = "INSERT INTO Trainer (TrainerID, UserID, Name, Gender, Email, Phone) VALUES (@tid, @uid2, @name, @gender, @email, @phone)";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@tid", trainerId);
                        cmd.Parameters.AddWithValue("@uid2", uid);
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@gender", gender);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@phone", phone);
                        cmd.ExecuteNonQuery();

                        tx.Commit();
                    }
                }

                // also add to in-memory store
                string createdTrainerId;
                if (uid.StartsWith("U", StringComparison.OrdinalIgnoreCase) && uid.Length > 1)
                    createdTrainerId = "T" + uid.Substring(1);
                else if (uid.StartsWith("T", StringComparison.OrdinalIgnoreCase))
                    createdTrainerId = uid;
                else
                    createdTrainerId = "T" + uid;

                CreatedTrainer = new Trainer
                {
                    Id = createdTrainerId,
                    Name = name,
                    Gender = gender,
                    Email = email,
                    Phone = phone,
                    Username = uname,
                    Password = pwd
                };

                TrainerStore.Add(CreatedTrainer);

                this.DialogResult = DialogResult.OK;
            }
            catch (SqlException ex)
            {
                // handle common duplicate key situation
                MessageBox.Show("Unable to save trainer to database: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            OnOk();
        }
    }
}
