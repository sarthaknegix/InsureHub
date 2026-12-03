
using System.ComponentModel.DataAnnotations;

namespace InsureHub.ViewModels
{
    public class UserCreateViewModel
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; }
            = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; }
            = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; }
            = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }
            = string.Empty;

        [Required]
        [RegularExpression("^(Agent|Customer)$",
            ErrorMessage = "Select a valid role.")]
        public string Role { get; set; }
            = string.Empty;

        public int? CustomerId { get; set; }
    }
}
