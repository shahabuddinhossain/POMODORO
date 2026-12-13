using System;
using NUnit.Framework;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Tests
{
    [TestFixture]
    public class EncryptionManagerTests
    {
        private EncryptionManager _enc;

        [SetUp]
        public void SetUp()
        {
            _enc = new EncryptionManager();
        }

        [Test]
        public void EncryptDecrypt_RoundTrip_ReturnsOriginal()
        {
            string plaintext = "Sensitive company data";
            byte[] encrypted = _enc.Encrypt(plaintext, "MasterPassword123", 100000);
            string decrypted = _enc.Decrypt(encrypted, "MasterPassword123", 100000);
            Assert.That(decrypted, Is.EqualTo(plaintext));
        }

        [Test]
        public void Encrypt_EmptyPlaintext_Throws()
        {
            Assert.Throws<ArgumentException>(() => _enc.Encrypt("", "password", 100000));
        }

        [Test]
        public void Encrypt_EmptyMasterPassword_Throws()
        {
            Assert.Throws<ArgumentException>(() => _enc.Encrypt("data", "", 100000));
        }

        [Test]
        public void Decrypt_TamperedData_Throws()
        {
            string plaintext = "Test data";
            byte[] encrypted = _enc.Encrypt(plaintext, "password", 100000);
            encrypted[encrypted.Length - 1] = (byte)(encrypted[encrypted.Length - 1] ^ 0xFF);

            Assert.Throws<System.Security.Cryptography.CryptographicException>(
                () => _enc.Decrypt(encrypted, "password", 100000));
        }

        [Test]
        public void Decrypt_WrongPassword_Throws()
        {
            string plaintext = "Test data";
            byte[] encrypted = _enc.Encrypt(plaintext, "correctPassword", 100000);

            Assert.Throws<System.Security.Cryptography.CryptographicException>(
                () => _enc.Decrypt(encrypted, "wrongPassword", 100000));
        }

        [Test]
        public void Decrypt_UnknownVersion_Throws()
        {
            byte[] encrypted = _enc.Encrypt("data", "password", 100000);
            encrypted[4] = 99;

            Assert.Throws<System.Security.Cryptography.CryptographicException>(
                () => _enc.Decrypt(encrypted, "password", 100000));
        }

        [Test]
        public void Decrypt_EmptyData_Throws()
        {
            Assert.Throws<System.Security.Cryptography.CryptographicException>(
                () => _enc.Decrypt(new byte[0], "password", 100000));
        }
    }
}
