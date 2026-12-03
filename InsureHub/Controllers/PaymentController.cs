using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.Models;
using InsureHub.ViewModels;
using System.Data;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent")]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PaymentController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Display payment history
        public async Task<IActionResult> Index(string? search)
        {
            var payments = _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.Customer)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                payments = payments.Where(p =>
                    p.TransactionNumber.Contains(search) ||
                    p.Policy.PolicyNumber.Contains(search) ||
                    p.Policy.Customer.FullName.Contains(search));
            }

            ViewData["Search"] = search;

            ViewBag.TotalCollected =
                await _context.Payments
                    .Where(p => p.Status == "Paid")
                    .SumAsync(p => p.Amount);

            ViewBag.TotalTransactions =
                await _context.Payments
                    .CountAsync(p => p.Status == "Paid");

            var totalPremium = await _context.Policies
                .Where(p =>
                    p.Status == "Active" ||
                    p.Status == "Pending")
                .SumAsync(p =>
                    p.PremiumAmount * p.DurationInYears);

            var collected = await _context.Payments
                .Where(p => p.Status == "Paid" &&
                    (p.Policy.Status == "Active" ||
                     p.Policy.Status == "Pending"))
                .SumAsync(p => p.Amount);

            ViewBag.Outstanding =
                Math.Max(0, totalPremium - collected);

            return View(await payments
                .OrderByDescending(p => p.PaymentId)
                .ToListAsync());
        }

        // Display payment form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadPolicies();

            return View(new PaymentCreateViewModel());
        }

        // Save payment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PaymentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadPolicies();

                return View(model);
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            var today = DateTime.Today;

            var policy = await _context.Policies
                .FirstOrDefaultAsync(p =>
                    p.PolicyId == model.PolicyId &&
                    (p.Status == "Active" ||
                     p.Status == "Pending") &&
                    p.EndDate > today);

            if (policy == null)
            {
                ModelState.AddModelError(
                    nameof(model.PolicyId),
                    "Please select an eligible policy.");
            }
            else
            {
                var totalPremium =
                    policy.PremiumAmount *
                    policy.DurationInYears;

                var alreadyPaid =
                    await _context.Payments
                    .Where(p =>
                        p.PolicyId == model.PolicyId &&
                        p.Status == "Paid")
                    .SumAsync(p => p.Amount);

                var balance =
                    totalPremium - alreadyPaid;

                if (model.Amount > balance)
                {
                    ModelState.AddModelError(
                        nameof(model.Amount),
                        $"Payment exceeds the outstanding " +
                        $"balance of {balance:N2}.");
                }

                if (decimal.Round(model.Amount, 2)
                    != model.Amount)
                {
                    ModelState.AddModelError(
                        nameof(model.Amount),
                        "Use a maximum of two decimal places.");
                }
            }

            if (!ModelState.IsValid || policy == null)
            {
                await transaction.RollbackAsync();

                await LoadPolicies();

                return View(model);
            }

            var payment = new Payment
            {
                TransactionNumber =
                    "TXN-" + Guid.NewGuid()
                    .ToString("N").ToUpperInvariant(),

                PolicyId = model.PolicyId,

                Amount = model.Amount,

                PaymentMethod = model.PaymentMethod,

                PaymentDate = DateTime.UtcNow,

                Status = "Paid",

                Remarks = model.Remarks
            };

            _context.Payments.Add(payment);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                "Premium payment recorded successfully!";

            return RedirectToAction(
                nameof(Receipt),
                new { id = payment.PaymentId });
        }

        // Display payment receipt
        public async Task<IActionResult> Receipt(int id)
        {
            var payment = await _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.Customer)
                .Include(p => p.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.PaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }

        // Load eligible policies
        private async Task LoadPolicies()
        {
            var today = DateTime.Today;

            var policies = await _context.Policies
                .Where(p =>
                    (p.Status == "Active" ||
                     p.Status == "Pending") &&
                    p.EndDate > today)
                .Select(p => new
                {
                    p.PolicyId,

                    p.PolicyNumber,

                    CustomerName =
                        p.Customer.FullName,

                    PlanName =
                        p.InsurancePlan.PlanName,

                    TotalPremium =
                        p.PremiumAmount *
                        p.DurationInYears,

                    PaidAmount = _context.Payments
                        .Where(x =>
                            x.PolicyId == p.PolicyId &&
                            x.Status == "Paid")
                        .Sum(x => (decimal?)x.Amount) ?? 0
                })
                .ToListAsync();

            var available = policies
                .Where(p =>
                    p.TotalPremium > p.PaidAmount)
                .Select(p => new
                {
                    p.PolicyId,

                    DisplayName =
                        p.CustomerName + " - " +
                        p.PlanName + " - " +
                        p.PolicyNumber,

                    p.TotalPremium,

                    p.PaidAmount,

                    Balance =
                        p.TotalPremium - p.PaidAmount
                })
                .ToList();

            ViewBag.Policies = new SelectList(
                available,
                "PolicyId",
                "DisplayName");

            ViewBag.PolicyData = available;
        }
    }
}
