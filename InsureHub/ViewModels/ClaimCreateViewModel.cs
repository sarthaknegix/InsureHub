
using System.ComponentModel.DataAnnotations;

namespace InsureHub.ViewModels
{
    public class ClaimCreateViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a policy.")]
        public int PolicyId { get; set; }

        [Range(1, 100000000,
            ErrorMessage = "Enter a valid claim amount.")]
        public decimal ClaimAmount { get; set; }

        [Required]
        [StringLength(1000)]
        public string Description { get; set; }
            = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime IncidentDate { get; set; }
            = DateTime.Today;
    }
}
