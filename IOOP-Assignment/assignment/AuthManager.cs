using System;
using System.Data;
using System.IO;
using System.Data.SqlClient;

namespace assignment
{
    public static class AuthManager
    {
        // default passwords
        public static string AdminPassword { get; set; } = "123";
        public static string StudentPassword { get; set; } = "123";

        public static bool ValidateAdmin(string username, string password)
        {
            return username == "admin" && password == AdminPassword;
        }

        public static bool ValidateStudent(string username, string password)
        {
            return username == "student" && password == StudentPassword;
        }

        public static bool ValidateTrainer(string username, string password)
        {
            var t = TrainerStore.GetAll();
            foreach (var tr in t)
            {
                if (tr.Username == username && tr.Password == password)
                    return true;
            }
            return false;
        }

        // Connection string for the SQL Server that contains the Users table.
        // Change this value to match your environment if needed.
        public static string ConnectionString { get; set; } =
            "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=APU_CodeCamp_DB;Integrated Security=True;";

        // Authenticate against the Users table. If successful returns true and sets the out role.
        public static bool TryAuthenticate(string username, string password, out string role)
        {
            role = null;
            if (string.IsNullOrWhiteSpace(username) || password == null) return false;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT UserID, Role FROM Users WHERE Username = @u AND Password = @p";
                    cmd.Parameters.AddWithValue("@u", username);
                    cmd.Parameters.AddWithValue("@p", password);
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            role = Convert.ToString(rdr["Role"]);
                            // store UserID in session if available
                            try { Session.CurrentUserId = Convert.ToString(rdr["UserID"]); } catch { }
                            return true;
                        }
                    }
                }
            }
            catch
            {
                // ignore DB errors and fall back to other validation
            }

            return false;
        }

        public static bool UpdatePasswordForCurrent(string role, string username, string currentPassword, string newPassword)
        {
            if (role == "admin")
            {
                if (currentPassword != AdminPassword) return false;
                AdminPassword = newPassword;
                return true;
            }

            if (role == "student")
            {
                if (currentPassword != StudentPassword) return false;
                StudentPassword = newPassword;
                return true;
            }

            if (role == "trainer")
            {
                var trainers = TrainerStore.GetAll();
                var tr = default(Trainer);
                foreach (var x in trainers)
                {
                    if (x.Username == username) { tr = x; break; }
                }
                if (tr == null) return false;
                if (tr.Password != currentPassword) return false;
                tr.Password = newPassword;
                return true;
            }

            return false;
        }
    }
}
