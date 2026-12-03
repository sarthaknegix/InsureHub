
using InsureHub.Services;
using Xunit;

namespace InsureHub.Tests
{
    public class PremiumCalculatorTests
    {
        private readonly PremiumCalculatorService
            _calculator = new();

        [Fact]
        public void HealthInsurance_CalculatesCorrectPremium()
        {
            decimal result =
                _calculator.CalculateAnnualPremium(
                    500000m, 2m);

            Assert.Equal(10000m, result);
        }

        [Fact]
        public void LifeInsurance_CalculatesCorrectPremium()
        {
            decimal result =
                _calculator.CalculateAnnualPremium(
                    1000000m, 1.5m);

            Assert.Equal(15000m, result);
        }

        [Fact]
        public void MotorInsurance_CalculatesCorrectPremium()
        {
            decimal result =
                _calculator.CalculateAnnualPremium(
                    200000m, 3m);

            Assert.Equal(6000m, result);
        }

        [Fact]
        public void PropertyInsurance_CalculatesCorrectPremium()
        {
            decimal result =
                _calculator.CalculateAnnualPremium(
                    500000m, 1m);

            Assert.Equal(5000m, result);
        }

        [Fact]
        public void ZeroCoverage_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                _calculator.CalculateAnnualPremium(
                    0m, 2m));
        }

        [Fact]
        public void NegativeCoverage_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                _calculator.CalculateAnnualPremium(
                    -100000m, 2m));
        }

        [Fact]
        public void ZeroRate_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                _calculator.CalculateAnnualPremium(
                    500000m, 0m));
        }

        [Fact]
        public void ExcessiveRate_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                _calculator.CalculateAnnualPremium(
                    500000m, 101m));
        }

        [Fact]
        public void NegativeRate_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                _calculator.CalculateAnnualPremium(
                    500000m, -2m));
        }

        [Fact]
        public void Premium_RoundsToTwoDecimalPlaces()
        {
            decimal result =
                _calculator.CalculateAnnualPremium(
                    100000.50m, 1m);

            Assert.Equal(1000.01m, result);
        }
    }
}
