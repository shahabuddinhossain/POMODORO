using System;
using NUnit.Framework;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.Tests
{
    [TestFixture]
    public class PerformanceServiceTests
    {
        private PerformanceService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new PerformanceService("DataSource=:memory:");
        }

        [Test]
        public void GetAnimalTitle_0Percent_ReturnsFatBeaver()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(10, out emoji, out title, out tagline);
            Assert.That(emoji, Is.EqualTo("\u2605"));
            Assert.That(title, Is.EqualTo("Fat Beaver"));
        }

        [Test]
        public void GetAnimalTitle_30Percent_ReturnsCow()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(30, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Cow"));
        }

        [Test]
        public void GetAnimalTitle_50Percent_ReturnsPanda()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(50, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Panda"));
        }

        [Test]
        public void GetAnimalTitle_70Percent_ReturnsDeer()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(70, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Deer"));
        }

        [Test]
        public void GetAnimalTitle_85Percent_ReturnsTiger()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(85, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Tiger"));
        }

        [Test]
        public void GetAnimalTitle_100Percent_ReturnsLion()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(100, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Lion"));
        }

        [Test]
        public void GetAnimalTitle_110Percent_ReturnsDragon()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(110, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Dragon"));
        }

        [Test]
        public void GetAnimalTitle_150Percent_ReturnsDragon()
        {
            string emoji, title, tagline;
            _service.GetAnimalTitle(150, out emoji, out title, out tagline);
            Assert.That(title, Is.EqualTo("Dragon"));
        }

        [Test]
        public void CalculateDailyPerformance_5HoursOf8_Returns62_5()
        {
            double result = _service.CalculateDailyPerformance(1, DateTime.Today, 5, 8);
            Assert.That(result, Is.EqualTo(62.5).Within(0.01));
        }

        [Test]
        public void CalculateDailyPerformance_ZeroHours_ReturnsZero()
        {
            double result = _service.CalculateDailyPerformance(1, DateTime.Today, 0, 8);
            Assert.That(result, Is.EqualTo(0));
        }

        [Test]
        public void IsLowPerformance_40Percent_ReturnsTrue()
        {
            Assert.That(_service.IsLowPerformance(3.2, 8), Is.True);
        }

        [Test]
        public void IsLowPerformance_60Percent_ReturnsFalse()
        {
            Assert.That(_service.IsLowPerformance(4.8, 8), Is.False);
        }
    }
}
