using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace SkillDevelo.Common.Helpers
{
    /// <summary>
    /// creates pwd hash containing all info for compating with another pwd
    /// and provides some random functions
    /// </summary>
    public static class HashHelper
    {
        private static readonly string PBKDF2_ALGO = "PBKDF2";

        private static readonly char SEPARATOR = '$';

        private const int SaltByteSize = 24;
        private const int HashByteSize = 20; // to match the size of the PBKDF2-HMAC-SHA-1 hash 
        private const int Pbkdf2Iterations = 1000;

        public static string GetPasswordHash(string password)
        {
            var salt = GetRandomData(SaltByteSize);
            var hash = GetPbkdf2Bytes(password, salt, Pbkdf2Iterations, HashByteSize);
            return PBKDF2_ALGO + SEPARATOR +
                    Pbkdf2Iterations + SEPARATOR +
                    Convert.ToBase64String(salt) + SEPARATOR +
                    Convert.ToBase64String(hash);
        }

        public static string GetRandomString(int size)
        {
            return BytesToString(GetRandomData(size / 2));
        }

        public static byte[] GetRandomData(int size)
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var buff = new byte[size];
                rng.GetBytes(buff);
                return buff;
            }
        }
        private static string BytesToString(byte[] data)
        {
            return BitConverter.ToString(data).Replace("-", "");
        }

        private static bool ParseStoredHash(string s, out string algo, out int iterations, out byte[] salt, out byte[] hash)
        {
            //algo$iterations$base64salt$base64hash
            algo = "unknown";
            iterations = 0;
            salt = null;
            hash = null;
            if (String.IsNullOrEmpty(s))
                return false;
            var parts = s.Split(SEPARATOR);
            algo = parts[0];
            if (parts.Length != 4)
                return false;
            int.TryParse(parts[1], out iterations);
            salt = Convert.FromBase64String(parts[2]);
            hash = Convert.FromBase64String(parts[3]);
            return true;
        }

        public static bool ValidatePassword(string password, string storedHash)
        {
            if (!ParseStoredHash(storedHash, out var algo, out var iterations, out var salt, out var hash))
                throw new ArgumentException("Invalid stored password");
            if (algo != PBKDF2_ALGO)
                throw new InvalidOperationException("Unknown password algorithm");
            var testHash = GetPbkdf2Bytes(password, salt, iterations, hash.Length);
            return SlowEquals(hash, testHash);
        }

        public static bool SlowEquals(byte[] a, byte[] b)
        {
            var diff = (uint)a.Length ^ (uint)b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }
            return diff == 0;
        }

        public static byte[] GetPbkdf2Bytes(string password, byte[] salt, int iterations, int outputLength)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, outputLength);
        }
    }
}
