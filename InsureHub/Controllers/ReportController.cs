
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.ViewModels;
using System.Globalization;
using System.Text;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Reports dashboard
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var today = DateTime.UtcNow.Date;

            var start = (fromDate ??
                new DateTime(today.Year, today.Month, 1)
                    .AddMonths(-5)).Date;

            var end = (toDate ?? today).Date;

            if (!IsValidRange(start, end))
            {
                TempData["Error"] =
                    "Select a valid date range of up to one year.";

                return RedirectToAction(nameof(Index));
            }

            var endExclusive = end.AddDays(1);

            var payments = _context.Payments
                .Where(p =>
                    p.Status == "Paid" &&
                    p.PaymentDate >= start &&
                    p.PaymentDate < endExclusive);

            var customers = _context.Customers
                .Where(c =>
                    c.CreatedAt >= start &&
                    c.CreatedAt < endExclusive);

            var policies = _context.Policies
                .Where(p =>
                    p.CreatedAt >= start &&
                    p.CreatedAt < endExclusive);

            var claims = _context.Claims
                .Where(c =>
                    c.ClaimDate >= start &&
                    c.ClaimDate < endExclusive);

            int approved = await claims.CountAsync(
                c => c.Status == "Approved");

            int rejected = await claims.CountAsync(
                c => c.Status == "Rejected");

            int pending = await claims.CountAsync(
                c => c.Status == "Pending");

            int reviewed = approved + rejected;

            var model = new ReportViewModel
            {
                FromDate = start,

                ToDate = end,

                TotalRevenue = await payments
                    .SumAsync(p => p.Amount),

                TotalCoverage = await policies
                    .SumAsync(p => p.CoverageAmount),

                ApprovedClaimAmount = await claims
                    .Where(c => c.Status == "Approved")
                    .SumAsync(c => c.ClaimAmount),

                ClaimApprovalRate = reviewed > 0
                    ? Math.Round(
                        (decimal)approved / reviewed * 100,
                        2)
                    : 0,

                TotalCustomers =
                    await customers.CountAsync(),

                TotalPolicies =
                    await policies.CountAsync(),

                TotalClaims =
                    await claims.CountAsync(),

                TotalTransactions =
                    await payments.CountAsync(),

                ClaimLabels = new List<string>
                {
                    "Pending",
                    "Approved",
                    "Rejected"
                },

                ClaimCounts = new List<int>
                {
                    pending,
                    approved,
                    rejected
                }
            };

            // Monthly premium collection
            var monthlyPayments = await payments
                .GroupBy(p => new
                {
                    p.PaymentDate.Year,
                    p.PaymentDate.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Total = g.Sum(p => p.Amount)
                })
                .ToListAsync();

            // Monthly customer registrations
            var monthlyCustomers = await customers
                .GroupBy(c => new
                {
                    c.CreatedAt.Year,
                    c.CreatedAt.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Count = g.Count()
                })
                .ToListAsync();

            var month = new DateTime(
                start.Year, start.Month, 1);

            while (month <= end)
            {
                model.MonthLabels.Add(
                    month.ToString("MMM yyyy",
                        CultureInfo.InvariantCulture));

                var revenue = monthlyPayments
                    .FirstOrDefault(p =>
                        p.Year == month.Year &&
                        p.Month == month.Month);

                model.MonthlyRevenue.Add(
                    revenue?.Total ?? 0);

                var registrations = monthlyCustomers
                    .FirstOrDefault(c =>
                        c.Year == month.Year &&
                        c.Month == month.Month);

                model.MonthlyCustomers.Add(
                    registrations?.Count ?? 0);

                month = month.AddMonths(1);
            }

            // Insurance policy distribution
            var distribution = await policies
                .GroupBy(p =>
                    p.InsurancePlan.InsuranceType)
                .Select(g => new
                {
                    InsuranceType = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(g => g.Count)
                .ToListAsync();

            foreach (var item in distribution)
            {
                model.PolicyLabels.Add(
                    item.InsuranceType);

                model.PolicyCounts.Add(
                    item.Count);
            }

            return View(model);
        }

        // Export payment report as CSV
        [HttpGet]
        public async Task<IActionResult> ExportCsv(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var today = DateTime.UtcNow.Date;

            var start = (fromDate ??
                new DateTime(today.Year, today.Month, 1)
                    .AddMonths(-5)).Date;

            var end = (toDate ?? today).Date;

            if (!IsValidRange(start, end))
            {
                return BadRequest("Invalid date range.");
            }

            var endExclusive = end.AddDays(1);

            var payments = await _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.Customer)
                .Include(p => p.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .Where(p =>
                    p.Status == "Paid" &&
                    p.PaymentDate >= start &&
                    p.PaymentDate < endExclusive)
                .AsNoTracking()
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(
                "Transaction Number,Customer,Policy Number," +
                "Insurance Plan,Amount,Payment Method," +
                "Payment Date UTC,Status");

            foreach (var payment in payments)
            {
                csv.AppendLine(string.Join(",",
                    EscapeCsv(payment.TransactionNumber),
                    EscapeCsv(payment.Policy.Customer.FullName),
                    EscapeCsv(payment.Policy.PolicyNumber),
                    EscapeCsv(payment.Policy.InsurancePlan.PlanName),
                    payment.Amount.ToString(
                        CultureInfo.InvariantCulture),
                    EscapeCsv(payment.PaymentMethod),
                    payment.PaymentDate.ToString(
                        "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture),
                    EscapeCsv(payment.Status)
                ));
            }

            var encoding = new UTF8Encoding(true);

            var bytes = encoding.GetPreamble()
                .Concat(encoding.GetBytes(csv.ToString()))
                .ToArray();

            return File(
                bytes,
                "text/csv; charset=utf-8",
                $"InsureHub-Payments-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
        }

        // Validate report date range
        private static bool IsValidRange(
            DateTime start, DateTime end)
        {
            return start.Year >= 1900 &&
                   start <= end &&
                   end <= DateTime.UtcNow.Date &&
                   (end - start).TotalDays <= 365;
        }

        // Escape CSV fields and reduce formula injection risk
        private static string EscapeCsv(string? value)
        {
            value ??= string.Empty;

            var trimmed = value.TrimStart();

            if (trimmed.Length > 0 &&
                "=+-@".Contains(trimmed[0]))
            {
                value = "'" + value;
            }

            return "\"" +
                value.Replace("\"", "\"\"") +
                "\"";
        }
    }
}
