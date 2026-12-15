using PAMS.environment;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace PAMS.Models
{
    public class UserModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Type { get; set; }
        public string UserType { get; set; }
        public string CreateAt { get; set; }
        public string WhoAdded { get; set; }

        // Unknown values fall back to the most restricted role.
        public UserRole Role => byte.TryParse(Type, out byte b) && Enum.IsDefined(typeof(UserRole), b) ? (UserRole)b : UserRole.Observer;

        public UserModel()
        {
            Id = string.Empty;
            Name = string.Empty;
            Username = string.Empty;
            Password = string.Empty;
            Type = string.Empty;
            CreateAt = string.Empty;
        }
        public UserModel(string id, string firstName, string username, string password, string type, string createAt)
        {
            Id = id;
            Name = firstName;
            Username = username;
            Password = password;
            Type = type;
            CreateAt = createAt;
        }
        // NOTE: one fixed salt for every user (kept so existing databases can still log in).
        // Moving to a random per-user salt needs a schema change; see ROADMAP.md.
        private static readonly byte[] LegacySalt = Encoding.UTF8.GetBytes("say my name");

        public static string HashPassword(string password, byte[] salt)
        {
            byte[] hashed = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 10000, HashAlgorithmName.SHA256, 32);

            return Convert.ToBase64String(hashed);
        }

        public bool Authenticate(string username, string password)
        {
            // Look the user up by username only (parameterised), then compare hashes in constant time.
            DataTable? dt = DB.LoadData("select * from infoUsers where Username = @username", ("@username", username));
            if (dt != null && dt.Rows.Count == 1)
            {
                string hashedPassword = HashPassword(password, LegacySalt);
                string storedHash = (dt.Rows[0]["Password"].ToString() ?? string.Empty).TrimEnd();
                if (!CryptographicOperations.FixedTimeEquals(
                        Encoding.UTF8.GetBytes(hashedPassword), Encoding.UTF8.GetBytes(storedHash)))
                    return false;

                Id = dt.Rows[0]["ID"].ToString();
                Name = dt.Rows[0]["Name"].ToString();
                Username = dt.Rows[0]["Username"].ToString();
                Password = dt.Rows[0]["Password"].ToString();
                Type = dt.Rows[0]["Type"].ToString();
                CreateAt = dt.Rows[0]["Created_at"].ToString();
                WhoAdded = dt.Rows[0]["Who_added"].ToString();
                return true;
            }
            return false;

        }


        public static DataTable GetAllUsers
            (
            string currentid,
            string columns = "[ID]\r\n      ,[Name]\r\n      ,[Username]\r\n      ,[Type]\r\n      ,[UserType]\r\n      ,[Password]\r\n      ,[Created_at]\r\n      ,[who_added]\r\n      ,[WhoAddedType]"
            )
        {
            // `columns` is a fixed list chosen in code (never user input); the id is a parameter.
            return DB.LoadData($"SELECT {columns} FROM infoUsers where ID <> @currentId AND [Username] <> 'admin'",
                ("@currentId", currentid));
        }
        public static bool AddUser(string name, string username, string password, string type, string? whoAdded)
        {
            string hashedPassword = HashPassword(password, LegacySalt);
            return DB.Execute("exec AddUser @name, @username, @type, @password, @whoAdded",
                ("@name", name), ("@username", username), ("@type", int.Parse(type)),
                ("@password", hashedPassword), ("@whoAdded", whoAdded));
        }
        public static bool UpdateUser(string id, string name, string username, string password, string type)
        {
            string hashedPassword = HashPassword(password, LegacySalt);
            return DB.Execute("exec UpdateUser @name, @username, @type, @password, @id",
                ("@name", name), ("@username", username), ("@type", int.Parse(type)),
                ("@password", hashedPassword), ("@id", id));
        }
        public static void DeleteUser(string id)
        {
            if (DB.Execute("exec DeleteUser @id", ("@id", id)))
                MessageBox.Show("تم حذف المستخدم بنجاح", "success", MessageBoxButtons.OK, MessageBoxIcon.None);


        }
    }
}

