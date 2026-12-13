using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace POMODORO.PPMS.Security
{
    public class EncryptionManager
    {
        private const int KeySize = 32;
        private const int IvSize = 16;
        private const int MacSize = 32;
        private const int SaltSize = 16;
        private const int DefaultIterations = 100000;
        private const byte FormatVersion = 1;

        private static readonly byte[] MagicBytes = Encoding.ASCII.GetBytes("PPME");

        public byte[] Encrypt(string plaintext, string masterPassword, int iterationCount)
        {
            if (string.IsNullOrEmpty(plaintext))
                throw new ArgumentException("Plaintext cannot be empty.", "plaintext");
            if (string.IsNullOrEmpty(masterPassword))
                throw new ArgumentException("Master password cannot be empty.", "masterPassword");

            byte[] plaintextBytes = Encoding.UTF8.GetBytes(plaintext);

            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] salt = new byte[SaltSize];
                rng.GetBytes(salt);
                byte[] iv = new byte[IvSize];
                rng.GetBytes(iv);

                byte[] derived = Pbkdf2(masterPassword, salt, iterationCount, KeySize * 2);
                byte[] encryptionKey = new byte[KeySize];
                byte[] authKey = new byte[KeySize];
                Buffer.BlockCopy(derived, 0, encryptionKey, 0, KeySize);
                Buffer.BlockCopy(derived, KeySize, authKey, 0, KeySize);

                byte[] ciphertext;
                using (var aes = Aes.Create())
                {
                    aes.Key = encryptionKey;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    using (var encryptor = aes.CreateEncryptor())
                    {
                        using (var ms = new MemoryStream())
                        {
                            using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                            {
                                cs.Write(plaintextBytes, 0, plaintextBytes.Length);
                                cs.FlushFinalBlock();
                            }
                            ciphertext = ms.ToArray();
                        }
                    }
                }

                byte[] hmacData = new byte[1 + SaltSize + IvSize + ciphertext.Length];
                hmacData[0] = FormatVersion;
                Buffer.BlockCopy(salt, 0, hmacData, 1, SaltSize);
                Buffer.BlockCopy(iv, 0, hmacData, 1 + SaltSize, IvSize);
                Buffer.BlockCopy(ciphertext, 0, hmacData, 1 + SaltSize + IvSize, ciphertext.Length);

                byte[] mac;
                using (var hmac = new HMACSHA256(authKey))
                {
                    mac = hmac.ComputeHash(hmacData);
                }

                var output = new byte[MagicBytes.Length + 1 + SaltSize + IvSize + MacSize + ciphertext.Length];
                int offset = 0;
                Buffer.BlockCopy(MagicBytes, 0, output, offset, MagicBytes.Length);
                offset += MagicBytes.Length;
                output[offset++] = FormatVersion;
                Buffer.BlockCopy(salt, 0, output, offset, SaltSize);
                offset += SaltSize;
                Buffer.BlockCopy(iv, 0, output, offset, IvSize);
                offset += IvSize;
                Buffer.BlockCopy(mac, 0, output, offset, MacSize);
                offset += MacSize;
                Buffer.BlockCopy(ciphertext, 0, output, offset, ciphertext.Length);

                return output;
            }
        }

        public string Decrypt(byte[] encryptedData, string masterPassword, int iterationCount)
        {
            if (encryptedData == null || encryptedData.Length < MagicBytes.Length + 1 + SaltSize + IvSize + MacSize)
                throw new CryptographicException("Invalid encrypted data format.");

            for (int i = 0; i < MagicBytes.Length; i++)
            {
                if (encryptedData[i] != MagicBytes[i])
                    throw new CryptographicException("Invalid encryption format magic bytes.");
            }

            int offset = MagicBytes.Length;
            byte version = encryptedData[offset++];
            if (version != FormatVersion)
                throw new CryptographicException(string.Format("Unsupported encryption format version: {0}", version));

            byte[] salt = new byte[SaltSize];
            Buffer.BlockCopy(encryptedData, offset, salt, 0, SaltSize);
            offset += SaltSize;

            byte[] iv = new byte[IvSize];
            Buffer.BlockCopy(encryptedData, offset, iv, 0, IvSize);
            offset += IvSize;

            byte[] mac = new byte[MacSize];
            Buffer.BlockCopy(encryptedData, offset, mac, 0, MacSize);
            offset += MacSize;

            byte[] ciphertext = new byte[encryptedData.Length - offset];
            Buffer.BlockCopy(encryptedData, offset, ciphertext, 0, ciphertext.Length);

            byte[] derived = Pbkdf2(masterPassword, salt, iterationCount, KeySize * 2);
            byte[] encryptionKey = new byte[KeySize];
            byte[] authKey = new byte[KeySize];
            Buffer.BlockCopy(derived, 0, encryptionKey, 0, KeySize);
            Buffer.BlockCopy(derived, KeySize, authKey, 0, KeySize);

            byte[] hmacData = new byte[1 + SaltSize + IvSize + ciphertext.Length];
            hmacData[0] = version;
            Buffer.BlockCopy(salt, 0, hmacData, 1, SaltSize);
            Buffer.BlockCopy(iv, 0, hmacData, 1 + SaltSize, IvSize);
            Buffer.BlockCopy(ciphertext, 0, hmacData, 1 + SaltSize + IvSize, ciphertext.Length);

            byte[] expectedMac;
            using (var hmac = new HMACSHA256(authKey))
            {
                expectedMac = hmac.ComputeHash(hmacData);
            }

            if (!ConstantTimeEquals(mac, expectedMac))
                throw new CryptographicException("HMAC verification failed. Data may be tampered or corrupted.");

            using (var aes = Aes.Create())
            {
                aes.Key = encryptionKey;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using (var decryptor = aes.CreateDecryptor())
                {
                    using (var ms = new MemoryStream(ciphertext))
                    {
                        using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                        {
                            using (var reader = new StreamReader(cs, Encoding.UTF8))
                            {
                                return reader.ReadToEnd();
                            }
                        }
                    }
                }
            }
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
