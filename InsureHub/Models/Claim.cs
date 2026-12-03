
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsureHub.Models
{
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        [Required]
        [StringLength(50)]
        public string ClaimNumber { get; set; }
            = string.Empty;

        public int PolicyId { get; set; }

        [ForeignKey("PolicyId")]
        public Policy Policy { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal ClaimAmount { get; set; }

        [Required]
        [StringLength(1000)]
        public string Description { get; set; }
            = string.Empty;

        [DataType(DataType.Date)]
        public DateTime IncidentDate { get; set; }

        public DateTime ClaimDate { get; set; }
            = DateTime.UtcNow;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? Remarks { get; set; }

        public DateTime? ReviewedAt { get; set; }
    }
}
