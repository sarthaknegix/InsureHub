
using System.ComponentModel.DataAnnotations;

namespace InsureHub.ViewModels
{
    public class PolicyCreateViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a customer.")]
        public int CustomerId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select an insurance plan.")]
        public int InsurancePlanId { get; set; }

        [Range(1, 100000000,
            ErrorMessage = "Enter a valid coverage amount.")]
        public decimal CoverageAmount { get; set; }

        [Range(1, 30)]
        public int DurationInYears { get; set; } = 1;

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }
            = DateTime.Today;
    }
}
