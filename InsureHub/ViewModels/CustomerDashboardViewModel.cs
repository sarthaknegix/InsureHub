
namespace InsureHub.ViewModels
{
    public class CustomerDashboardViewModel
    {
        public string CustomerName { get; set; }
            = string.Empty;

        public int TotalPolicies { get; set; }

        public int ActivePolicies { get; set; }

        public int TotalClaims { get; set; }

        public int PendingClaims { get; set; }

        public int ApprovedClaims { get; set; }

        public decimal TotalPremium { get; set; }

        public decimal TotalPaid { get; set; }

        public decimal OutstandingBalance { get; set; }
    }
}
