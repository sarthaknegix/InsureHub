
using InsureHub.Models;

namespace InsureHub.ViewModels
{
    public class DashboardViewModel
    {
        public string UserName { get; set; }
            = string.Empty;

        public int TotalCustomers { get; set; }

        public int ActiveCustomers { get; set; }

        public int ActivePolicies { get; set; }

        public int PendingClaims { get; set; }

        public int ApprovedClaims { get; set; }

        public int RejectedClaims { get; set; }

        public decimal TotalPremium { get; set; }

        public List<ActivityViewModel> RecentActivities
            { get; set; } = new();

        public List<Policy> ExpiringPolicies
            { get; set; } = new();

        public List<string> MonthLabels
            { get; set; } = new();

        public List<decimal> MonthlyRevenue
            { get; set; } = new();
    }
}
