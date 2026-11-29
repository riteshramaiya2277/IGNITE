using System;
using System.Security.Cryptography;

namespace IGNITE.Helpers
{
    /// <summary>
    /// PBKDF2 password hashing and constant-time verification stored as "{iterations}:{saltBase64}:{hashBase64}".
    /// </summary>
    public static class PasswordHelper
    {
        private const int DefaultIterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Password cannot be empty.", nameof(password));
            }

            byte[] salt = new byte[SaltSize];
            using (var generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(salt);
            }

            byte[] hash = DeriveKey(password, salt, DefaultIterations);
            return string.Format("{0}:{1}:{2}",
                DefaultIterations,
                Convert.ToBase64String(salt),
                Convert.ToBase64String(hash));
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            string[] parts = storedHash.Split(':');
            if (parts.Length != 3)
            {
                return false;
            }

            int iterations;
            if (!int.TryParse(parts[0], out iterations) || iterations <= 0)
            {
                return false;
            }

            byte[] salt;
            byte[] expectedHash;
            try
            {
                salt = Convert.FromBase64String(parts[1]);
                expectedHash = Convert.FromBase64String(parts[2]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] actualHash = DeriveKey(password, salt, iterations);
            if (actualHash.Length != expectedHash.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < actualHash.Length; i++)
            {
                diff |= actualHash[i] ^ expectedHash[i];
            }

            return diff == 0;
        }

        private static byte[] DeriveKey(string password, byte[] salt, int iterations)
        {
            using (var deriveBytes = new Rfc2898DeriveBytes(password, salt, iterations))
            {
                return deriveBytes.GetBytes(HashSize);
            }
        }
    }
}
