
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace InsureHub.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; }
            = string.Empty;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public int? CustomerId { get; set; }

        public Customer? Customer { get; set; }
    }
}
