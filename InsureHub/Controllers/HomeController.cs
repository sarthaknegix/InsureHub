
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.Models;
using InsureHub.ViewModels;
using System.Globalization;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent")]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public HomeController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            var user = await _userManager
                .GetUserAsync(User);

            var model = new DashboardViewModel
            {
                UserName =
                    user?.FullName ?? "User",

                TotalCustomers =
                    await _context.Customers.CountAsync(),

                ActiveCustomers =
                    await _context.Customers.CountAsync(
                        c => c.IsActive),

                ActivePolicies =
                    await _context.Policies.CountAsync(p =>
                        p.Status == "Active" &&
                        p.StartDate <= today &&
                        p.EndDate > today),

                PendingClaims =
                    await _context.Claims.CountAsync(
                        c => c.Status == "Pending"),

                ApprovedClaims =
                    await _context.Claims.CountAsync(
                        c => c.Status == "Approved"),

                RejectedClaims =
                    await _context.Claims.CountAsync(
                        c => c.Status == "Rejected"),

                TotalPremium =
                    await _context.Payments
                        .Where(p => p.Status == "Paid")
                        .SumAsync(p => p.Amount)
            };

            model.ExpiringPolicies =
                await _context.Policies
                    .Include(p => p.Customer)
                    .Include(p => p.InsurancePlan)
                    .Where(p =>
                        p.Status == "Active" &&
                        p.StartDate <= today &&
                        p.EndDate > today &&
                        p.EndDate <= today.AddDays(30))
                    .OrderBy(p => p.EndDate)
                    .Take(5)
                    .AsNoTracking()
                    .ToListAsync();

            model.RecentActivities =
                await GetRecentActivities();

            await LoadMonthlyRevenue(model);

            return View(model);
        }

        // Retrieve recent business activity
        private async Task<List<ActivityViewModel>>
            GetRecentActivities()
        {
            var activities =
                new List<ActivityViewModel>();

            // Recent customer registrations
            var customers = await _context.Customers
                .OrderByDescending(c => c.CreatedAt)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();

            activities.AddRange(
                customers.Select(c =>
                    new ActivityViewModel
                    {
                        Title = "New customer registered",

                        Description = c.FullName,

                        Icon = "bi-person-plus",

                        Color = "icon-blue",

                        ActivityDate = c.CreatedAt,

                        Controller = "Customer",

                        Action = "Details",

                        RecordId = c.CustomerId
                    }));

            // Recent insurance policies
            var policies = await _context.Policies
                .Include(p => p.Customer)
                .Include(p => p.InsurancePlan)
                .OrderByDescending(p => p.CreatedAt)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();

            activities.AddRange(
                policies.Select(p =>
                    new ActivityViewModel
                    {
                        Title = "Insurance policy created",

                        Description =
                            p.Customer.FullName + " - " +
                            p.InsurancePlan.PlanName,

                        Icon = "bi-shield-check",

                        Color = "icon-green",

                        ActivityDate = p.CreatedAt,

                        Controller = "Policy",

                        Action = "Details",

                        RecordId = p.PolicyId
                    }));

            // Recent claim submissions
            var claims = await _context.Claims
                .Include(c => c.Policy)
                .ThenInclude(p => p.Customer)
                .OrderByDescending(c => c.ClaimDate)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();

            activities.AddRange(
                claims.Select(c =>
                    new ActivityViewModel
                    {
                        Title = "Insurance claim submitted",

                        Description =
                            c.Policy.Customer.FullName +
                            " - " +
                            FormatMoney(c.ClaimAmount),

                        Icon = "bi-clipboard-plus",

                        Color = "icon-orange",

                        ActivityDate = c.ClaimDate,

                        Controller = "Claim",

                        Action = "Details",

                        RecordId = c.ClaimId
                    }));

            // Recently reviewed claims
            var reviewedClaims = await _context.Claims
                .Include(c => c.Policy)
                .ThenInclude(p => p.Customer)
                .Where(c => c.ReviewedAt != null)
                .OrderByDescending(c => c.ReviewedAt)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();

            activities.AddRange(
                reviewedClaims.Select(c =>
                    new ActivityViewModel
                    {
                        Title = "Insurance claim " +
                            c.Status.ToLowerInvariant(),

                        Description =
                            c.Policy.Customer.FullName +
                            " - " +
                            FormatMoney(c.ClaimAmount),

                        Icon = "bi-clipboard-check",

                        Color = c.Status == "Approved"
                            ? "icon-green"
                            : "icon-orange",

                        ActivityDate = c.ReviewedAt!.Value,

                        Controller = "Claim",

                        Action = "Details",

                        RecordId = c.ClaimId
                    }));

            // Recent premium payments
            var payments = await _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.Customer)
                .Where(p => p.Status == "Paid")
                .OrderByDescending(p => p.PaymentDate)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();

            activities.AddRange(
                payments.Select(p =>
                    new ActivityViewModel
                    {
                        Title = "Premium payment recorded",

                        Description =
                            p.Policy.Customer.FullName +
                            " - " +
                            FormatMoney(p.Amount),

                        Icon = "bi-wallet2",

                        Color = "icon-purple",

                        ActivityDate = p.PaymentDate,

                        Controller = "Payment",

                        Action = "Receipt",

                        RecordId = p.PaymentId
                    }));

            return activities
                .OrderByDescending(a => a.ActivityDate)
                .Take(8)
                .ToList();
        }

        // Monthly premium collection
        private async Task LoadMonthlyRevenue(
            DashboardViewModel model)
        {
            var now = DateTime.UtcNow;

            var start = new DateTime(
                now.Year, now.Month, 1)
                .AddMonths(-5);

            var end = start.AddMonths(6);

            var revenue = await _context.Payments
                .Where(p =>
                    p.Status == "Paid" &&
                    p.PaymentDate >= start &&
                    p.PaymentDate < end)
                .GroupBy(p => new
                {
                    p.PaymentDate.Year,
                    p.PaymentDate.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Amount = g.Sum(p => p.Amount)
                })
                .ToListAsync();

            for (int i = 0; i < 6; i++)
            {
                var month = start.AddMonths(i);

                model.MonthLabels.Add(
                    month.ToString("MMM yyyy",
                        CultureInfo.InvariantCulture));

                var record = revenue.FirstOrDefault(r =>
                    r.Year == month.Year &&
                    r.Month == month.Month);

                model.MonthlyRevenue.Add(
                    record?.Amount ?? 0);
            }
        }

        private static string FormatMoney(decimal amount)
        {
            return amount.ToString(
                "C2", new CultureInfo("en-IN"));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
