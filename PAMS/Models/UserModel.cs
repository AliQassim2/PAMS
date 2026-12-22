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
        // Hashing lives in PasswordHasher (random salt per user; old fixed-salt hashes are upgraded at login).

        public bool Authenticate(string username, string password)
        {
            // Look the user up by username only (parameterised), then compare hashes in constant time.
            DataTable? dt = DB.LoadData("select * from infoUsers where Username = @username", ("@username", username));
            if (dt != null && dt.Rows.Count == 1)
            {
                string storedHash = dt.Rows[0]["Password"].ToString() ?? string.Empty;
                if (!PasswordHasher.Verify(password, storedHash, out bool needsRehash))
                    return false;
                if (needsRehash)
                    SetPassword(dt.Rows[0]["ID"].ToString()!, password);

                Id = dt.Rows[0]["ID"].ToString();
                Name = dt.Rows[0]["Name"].ToString();
                Username = dt.Rows[0]["Username"].ToString();
                Password = string.Empty; // the hash is not needed after login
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
            string columns = "[ID]\r\n      ,[Name]\r\n      ,[Username]\r\n      ,[Type]\r\n      ,[UserType]\r\n      ,[Created_at]\r\n      ,[who_added]\r\n      ,[WhoAddedType]"
            )
        {
            // `columns` is a fixed list chosen in code (never user input); the id is a parameter.
            return DB.ToLocalTime(DB.LoadData($"SELECT {columns} FROM infoUsers where ID <> @currentId AND [Username] <> 'admin'",
                ("@currentId", currentid)), "Created_at")!;
        }
        public static bool AddUser(string name, string username, string password, string type, string? whoAdded)
        {
            string hashedPassword = PasswordHasher.Hash(password);
            return DB.Execute("exec AddUser @name, @username, @type, @password, @whoAdded",
                ("@name", name), ("@username", username), ("@type", int.Parse(type)),
                ("@password", hashedPassword), ("@whoAdded", whoAdded));
        }
        public static bool UpdateUser(string id, string name, string username, string password, string type)
        {
            string hashedPassword = PasswordHasher.Hash(password);
            return DB.Execute("exec UpdateUser @name, @username, @type, @password, @id",
                ("@name", name), ("@username", username), ("@type", int.Parse(type)),
                ("@password", hashedPassword), ("@id", id));
        }
        public static bool SetPassword(string id, string newPassword)
        {
            return DB.Execute("exec SetUserPassword @id, @password",
                ("@id", id), ("@password", PasswordHasher.Hash(newPassword)));
        }
        public static void DeleteUser(string id)
        {
            if (DB.Execute("exec DeleteUser @id", ("@id", id)))
                MessageBox.Show("تم حذف المستخدم بنجاح", "success", MessageBoxButtons.OK, MessageBoxIcon.None);


        }
    }
}

