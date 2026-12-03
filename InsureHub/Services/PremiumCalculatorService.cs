
namespace InsureHub.Services
{
    public class PremiumCalculatorService
    {
        public decimal CalculateAnnualPremium(
            decimal coverageAmount,
            decimal premiumRate)
        {
            if (coverageAmount <= 0)
            {
                throw new ArgumentException(
                    "Coverage amount must be positive.");
            }

            if (premiumRate <= 0 || premiumRate > 100)
            {
                throw new ArgumentException(
                    "Invalid premium rate.");
            }

            decimal premium =
                coverageAmount * premiumRate / 100;

            return Math.Round(
                premium,
                2,
                MidpointRounding.AwayFromZero);
        }
    }
}
