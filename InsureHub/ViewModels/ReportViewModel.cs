
namespace InsureHub.ViewModels
{
    public class ReportViewModel
    {
        public DateTime FromDate { get; set; }

        public DateTime ToDate { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal TotalCoverage { get; set; }

        public decimal ApprovedClaimAmount { get; set; }

        public decimal ClaimApprovalRate { get; set; }

        public int TotalCustomers { get; set; }

        public int TotalPolicies { get; set; }

        public int TotalClaims { get; set; }

        public int TotalTransactions { get; set; }

        public List<string> MonthLabels { get; set; }
            = new();

        public List<decimal> MonthlyRevenue { get; set; }
            = new();

        public List<int> MonthlyCustomers { get; set; }
            = new();

        public List<string> PolicyLabels { get; set; }
            = new();

        public List<int> PolicyCounts { get; set; }
            = new();

        public List<string> ClaimLabels { get; set; }
            = new();

        public List<int> ClaimCounts { get; set; }
            = new();
    }
}
