using System;
using NUnit.Framework;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Tests
{
    [TestFixture]
    public class PasswordHasherTests
    {
        private PasswordHasher _hasher;

        [SetUp]
        public void SetUp()
        {
            _hasher = new PasswordHasher();
        }

        [Test]
        public void HashAndVerify_ValidPassword_ReturnsTrue()
        {
            string hash = _hasher.Hash("SecurePassword123", 100000);
            Assert.That(_hasher.Verify("SecurePassword123", hash), Is.True);
        }

        [Test]
        public void Verify_WrongPassword_ReturnsFalse()
        {
            string hash = _hasher.Hash("SecurePassword123", 100000);
            Assert.That(_hasher.Verify("WrongPassword", hash), Is.False);
        }

        [Test]
        public void Hash_EmptyPassword_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _hasher.Hash("", 100000));
        }

        [Test]
        public void Verify_TamperedHash_ReturnsFalse()
        {
            string hash = _hasher.Hash("Password123", 100000);
            string tampered = hash.Substring(0, hash.Length - 5) + "XXXXX";
            Assert.That(_hasher.Verify("Password123", tampered), Is.False);
        }

        [Test]
        public void Hash_DifferentIterations_VerifyWorks()
        {
            string hash1000 = _hasher.Hash("Pass123", 1000);
            string hash100000 = _hasher.Hash("Pass123", 100000);
            Assert.That(_hasher.Verify("Pass123", hash1000), Is.True);
            Assert.That(_hasher.Verify("Pass123", hash100000), Is.True);
        }
    }
}
