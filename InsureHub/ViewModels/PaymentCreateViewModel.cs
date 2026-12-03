
using System.ComponentModel.DataAnnotations;

namespace InsureHub.ViewModels
{
    public class PaymentCreateViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a policy.")]
        public int PolicyId { get; set; }

        [Range(typeof(decimal), "0.01", "3000000000",
            ErrorMessage = "Enter a valid payment amount.")]
        public decimal Amount { get; set; }

        [Required]
        [RegularExpression(
            "^(UPI|Card|Cash|Bank Transfer)$",
            ErrorMessage = "Select a valid payment method.")]
        public string PaymentMethod { get; set; }
            = string.Empty;

        [StringLength(250)]
        public string? Remarks { get; set; }
    }
}
