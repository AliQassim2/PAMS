using System.Security.Cryptography;
using System.Text;

namespace PAMS.environment
{
    /// <summary>
    /// PBKDF2-SHA256 password hashing with a random salt per password.
    /// Stored format: pbkdf2$&lt;iterations&gt;$&lt;base64 salt&gt;$&lt;base64 hash&gt;
    ///
    /// Older databases hold a bare base64 hash made with one fixed salt for everyone.
    /// Verify still accepts those and reports needsRehash, so the login can upgrade them.
    /// </summary>
    public static class PasswordHasher
    {
        private const string Prefix = "pbkdf2";
        private const int Iterations = 100_000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        private const int LegacyIterations = 10_000;
        private static readonly byte[] LegacySalt = Encoding.UTF8.GetBytes("say my name");

        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Derive(password, salt, Iterations);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Verify(string password, string stored, out bool needsRehash)
        {
            needsRehash = false;
            stored = stored.Trim();

            string[] parts = stored.Split('$');
            if (parts.Length == 4 && parts[0] == Prefix)
            {
                if (!int.TryParse(parts[1], out int iterations) || iterations <= 0)
                    return false;
                byte[] salt, expected;
                try
                {
                    salt = Convert.FromBase64String(parts[2]);
                    expected = Convert.FromBase64String(parts[3]);
                }
                catch (FormatException)
                {
                    return false;
                }
                byte[] actual = Derive(password, salt, iterations, expected.Length);
                bool ok = CryptographicOperations.FixedTimeEquals(actual, expected);
                needsRehash = ok && iterations < Iterations;
                return ok;
            }

            // Legacy format: base64(PBKDF2(password, fixed salt, 10k)).
            byte[] legacy = Derive(password, LegacySalt, LegacyIterations);
            bool legacyOk = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Convert.ToBase64String(legacy)),
                Encoding.ASCII.GetBytes(stored));
            needsRehash = legacyOk;
            return legacyOk;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations, int size = HashSize) =>
            Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, size);
    }
}
