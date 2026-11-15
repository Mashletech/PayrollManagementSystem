using MySqlConnector;
using PayrollManagementSystemMVC.Models;
using PayrollManagementSystemMVC.Models.Database;

namespace PayrollManagementSystemMVC.Services
{
    public class UserService
    {
        public static readonly string[] Roles = { "Admin", "Staff" };

        // Runs once at startup: creates the users table if it is missing and, when there are
        // no users yet, creates the first admin account.
        public static void Initialize()
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            using (var cmd = new MySqlCommand(
                @"CREATE TABLE IF NOT EXISTS users (
                    user_id INT AUTO_INCREMENT PRIMARY KEY,
                    username VARCHAR(50) NOT NULL UNIQUE,
                    full_name VARCHAR(100) NOT NULL,
                    password_hash VARCHAR(255) NOT NULL,
                    role VARCHAR(20) NOT NULL DEFAULT 'Staff',
                    is_active TINYINT(1) NOT NULL DEFAULT 1,
                    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                )", conn))
            {
                cmd.ExecuteNonQuery();
            }

            long count;
            using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM users", conn))
            {
                count = Convert.ToInt64(cmd.ExecuteScalar());
            }

            if (count == 0)
            {
                string password = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? "Admin@123";
                using var cmd = new MySqlCommand(
                    "INSERT INTO users (username, full_name, password_hash, role) VALUES ('admin', 'Administrator', @hash, 'Admin')", conn);
                cmd.Parameters.AddWithValue("@hash", PasswordHasher.Hash(password));
                cmd.ExecuteNonQuery();
            }
        }

        public User? GetByUsername(string username)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT * FROM users WHERE username = @u", conn);
            cmd.Parameters.AddWithValue("@u", username);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        public User? GetById(int id)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT * FROM users WHERE user_id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        public List<User> GetAll()
        {
            var list = new List<User>();
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT * FROM users ORDER BY username", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) list.Add(Map(reader));
            return list;
        }

        // Returns the user when the username/password are right and the account is active.
        public User? Authenticate(string username, string password)
        {
            var user = GetByUsername(username.Trim());
            if (user == null || !user.IsActive) return null;
            return PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
        }

        public string? ValidatePassword(string? password)
        {
            if (string.IsNullOrEmpty(password)) return "Password is required.";
            if (password.Length < 8) return "Password must be at least 8 characters.";
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                return "Password must contain at least one letter and one number.";
            return null;
        }

        public string? ValidateNewUser(string? username, string? fullName, string? role, string? password)
        {
            if (string.IsNullOrWhiteSpace(username)) return "Username is required.";
            username = username.Trim();
            if (username.Length < 3 || username.Length > 50) return "Username must be 3 to 50 characters.";
            if (!username.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '.'))
                return "Username may only contain letters, numbers, dots and underscores.";
            if (string.IsNullOrWhiteSpace(fullName)) return "Full name is required.";
            if (fullName.Trim().Length > 100) return "Full name must be 100 characters or less.";
            if (role == null || !Roles.Contains(role)) return "Please choose a valid role.";
            if (GetByUsername(username) != null) return "That username is already taken.";
            return ValidatePassword(password);
        }

        public void CreateUser(string username, string fullName, string role, string password)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(
                "INSERT INTO users (username, full_name, password_hash, role) VALUES (@u, @n, @h, @r)", conn);
            cmd.Parameters.AddWithValue("@u", username.Trim());
            cmd.Parameters.AddWithValue("@n", fullName.Trim());
            cmd.Parameters.AddWithValue("@h", PasswordHasher.Hash(password));
            cmd.Parameters.AddWithValue("@r", role);
            cmd.ExecuteNonQuery();
        }

        public void SetPassword(int userId, string newPassword)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("UPDATE users SET password_hash = @h WHERE user_id = @id", conn);
            cmd.Parameters.AddWithValue("@h", PasswordHasher.Hash(newPassword));
            cmd.Parameters.AddWithValue("@id", userId);
            cmd.ExecuteNonQuery();
        }

        public void SetActive(int userId, bool active)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("UPDATE users SET is_active = @a WHERE user_id = @id", conn);
            cmd.Parameters.AddWithValue("@a", active ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", userId);
            cmd.ExecuteNonQuery();
        }

        public int CountActiveAdmins()
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE role = 'Admin' AND is_active = 1", conn);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static User Map(MySqlDataReader r)
        {
            return new User
            {
                UserId = r.GetInt32(r.GetOrdinal("user_id")),
                Username = r.GetString(r.GetOrdinal("username")),
                FullName = r.GetString(r.GetOrdinal("full_name")),
                PasswordHash = r.GetString(r.GetOrdinal("password_hash")),
                Role = r.GetString(r.GetOrdinal("role")),
                IsActive = r.GetInt32(r.GetOrdinal("is_active")) == 1,
                CreatedAt = r.GetDateTime(r.GetOrdinal("created_at"))
            };
        }
    }
}
