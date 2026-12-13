using System;
using System.Security.Cryptography;
using System.Text;

namespace POMODORO.PPMS.Security
{
    public class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public string Hash(string password, int iterationCount)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password cannot be empty.", "password");

            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] salt = new byte[SaltSize];
                rng.GetBytes(salt);

                byte[] hash = Pbkdf2(password, salt, iterationCount, HashSize);

                return string.Format("{0}:{1}:{2}",
                    Convert.ToBase64String(salt),
                    iterationCount,
                    Convert.ToBase64String(hash));
            }
        }

        public bool Verify(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
                return false;

            string[] parts = storedHash.Split(':');
            if (parts.Length != 3)
                return false;

            byte[] salt = Convert.FromBase64String(parts[0]);
            int iterationCount;
            if (!int.TryParse(parts[1], out iterationCount))
                return false;

            byte[] expectedHash = Convert.FromBase64String(parts[2]);
            byte[] actualHash = Pbkdf2(password, salt, iterationCount, expectedHash.Length);

            return ConstantTimeEquals(actualHash, expectedHash);
        }

        private static byte[] Pbkdf2(string password, byte[] salt, int iterations, int outputBytes)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(outputBytes);
            }
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];

            return diff == 0;
        }
    }
}
