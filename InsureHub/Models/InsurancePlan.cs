
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsureHub.Models
{
    public class InsurancePlan
    {
        [Key]
        public int InsurancePlanId { get; set; }

        [Required]
        [StringLength(100)]
        public string PlanName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string InsuranceType { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinimumCoverage { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MaximumCoverage { get; set; }

        [Range(0.01, 100)]
        [Column(TypeName = "decimal(5,2)")]
        public decimal PremiumRate { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;
    }
}
