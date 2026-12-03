
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsureHub.Models
{
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }

        [Required]
        [StringLength(50)]
        public string TransactionNumber { get; set; }
            = string.Empty;

        public int PolicyId { get; set; }

        [ForeignKey("PolicyId")]
        public Policy Policy { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; }
            = string.Empty;

        public DateTime PaymentDate { get; set; }
            = DateTime.UtcNow;

        [Required]
        [StringLength(20)]
        public string Status { get; set; }
            = "Paid";

        [StringLength(250)]
        public string? Remarks { get; set; }
    }
}
