using System;
using NUnit.Framework;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.Tests
{
    [TestFixture]
    public class PomodoroServiceTests
    {
        private PomodoroService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new PomodoroService("DataSource=:memory:");
        }

        [Test]
        public void IsValidCombination_50Plus10_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(50, 10), Is.True);
        }

        [Test]
        public void IsValidCombination_49Plus11_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(49, 11), Is.True);
        }

        [Test]
        public void IsValidCombination_48Plus12_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(48, 12), Is.True);
        }

        [Test]
        public void IsValidCombination_47Plus13_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(47, 13), Is.True);
        }

        [Test]
        public void IsValidCombination_46Plus14_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(46, 14), Is.True);
        }

        [Test]
        public void IsValidCombination_45Plus15_ReturnsTrue()
        {
            Assert.That(_service.IsValidCombination(45, 15), Is.True);
        }

        [Test]
        public void IsValidCombination_50Plus11_ReturnsFalse()
        {
            Assert.That(_service.IsValidCombination(50, 11), Is.False);
        }

        [Test]
        public void IsValidCombination_44Plus16_ReturnsFalse()
        {
            Assert.That(_service.IsValidCombination(44, 16), Is.False);
        }

        [Test]
        public void IsValidCombination_51Plus9_ReturnsFalse()
        {
            Assert.That(_service.IsValidCombination(51, 9), Is.False);
        }

        [Test]
        public void IsValidCombination_45Plus14_ReturnsFalse()
        {
            Assert.That(_service.IsValidCombination(45, 14), Is.False);
        }

        [Test]
        public void GetBreakMinutes_50_Returns10()
        {
            Assert.That(_service.GetBreakMinutes(50), Is.EqualTo(10));
        }

        [Test]
        public void GetBreakMinutes_45_Returns15()
        {
            Assert.That(_service.GetBreakMinutes(45), Is.EqualTo(15));
        }

        [Test]
        public void GetBreakMinutes_InvalidWork_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetBreakMinutes(44));
            Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetBreakMinutes(51));
        }
    }
}
