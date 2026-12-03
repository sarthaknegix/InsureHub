using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.Models;
using InsureHub.Services;
using InsureHub.ViewModels;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent")]
    public class PolicyController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly PremiumCalculatorService
            _premiumCalculator;

        public PolicyController(
            ApplicationDbContext context,
            PremiumCalculatorService premiumCalculator)
        {
            _context = context;
            _premiumCalculator = premiumCalculator;
        }

        // Display all policies
        public async Task<IActionResult> Index(string? search)
        {
            var policies = _context.Policies
                .Include(p => p.Customer)
                .Include(p => p.InsurancePlan)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                policies = policies.Where(p =>
                    p.PolicyNumber.Contains(search) ||
                    p.Customer.FullName.Contains(search) ||
                    p.InsurancePlan.PlanName.Contains(search));
            }

            ViewData["Search"] = search;

            return View(await policies
                .OrderByDescending(p => p.PolicyId)
                .ToListAsync());
        }

        // Display policy registration form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View(new PolicyCreateViewModel());
        }

        // Save new policy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PolicyCreateViewModel model)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == model.CustomerId &&
                    c.IsActive);

            var plan = await _context.InsurancePlans
                .FirstOrDefaultAsync(p =>
                    p.InsurancePlanId ==
                    model.InsurancePlanId &&
                    p.IsActive);

            if (customer == null)
            {
                ModelState.AddModelError(
                    nameof(model.CustomerId),
                    "Please select an active customer.");
            }

            if (plan == null)
            {
                ModelState.AddModelError(
                    nameof(model.InsurancePlanId),
                    "Please select an available plan.");
            }

            if (plan != null)
            {
                if (model.CoverageAmount <
                    plan.MinimumCoverage ||
                    model.CoverageAmount >
                    plan.MaximumCoverage)
                {
                    ModelState.AddModelError(
                        nameof(model.CoverageAmount),
                        $"Coverage must be between " +
                        $"{plan.MinimumCoverage:N0} and " +
                        $"{plan.MaximumCoverage:N0}.");
                }
            }

            if (model.StartDate.Date < DateTime.Today ||
                model.StartDate.Date >
                DateTime.Today.AddYears(1))
            {
                ModelState.AddModelError(
                    nameof(model.StartDate),
                    "Start date must be within the next year.");
            }
            if (decimal.Round(model.CoverageAmount, 2)
                != model.CoverageAmount)
            {
                ModelState.AddModelError(
                    nameof(model.CoverageAmount),
                    "Coverage amount must have a maximum of two decimal places.");
            }
            if (!ModelState.IsValid ||
                customer == null || plan == null)
            {
                await LoadDropdowns();

                return View(model);
            }

            decimal annualPremium =
                _premiumCalculator.CalculateAnnualPremium(
                    model.CoverageAmount,
                    plan.PremiumRate);

            var policy = new Policy
            {
                PolicyNumber =
                    "POL-" + Guid.NewGuid()
                    .ToString("N").ToUpperInvariant(),

                CustomerId = model.CustomerId,

                InsurancePlanId = model.InsurancePlanId,

                CoverageAmount = model.CoverageAmount,

                PremiumAmount = annualPremium,

                DurationInYears = model.DurationInYears,

                StartDate = model.StartDate.Date,

                EndDate = model.StartDate.Date
                    .AddYears(model.DurationInYears),

                Status = "Pending",

                CreatedAt = DateTime.UtcNow
            };

            _context.Policies.Add(policy);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Insurance policy created successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Display complete policy information
        public async Task<IActionResult> Details(int id)
        {
            var policy = await _context.Policies
                .Include(p => p.Customer)
                .Include(p => p.InsurancePlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PolicyId == id);

            if (policy == null)
            {
                return NotFound();
            }

            return View(policy);
        }

        // Activate a pending policy
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Activate(int id)
        {
            var policy = await _context.Policies
                .Include(p => p.Customer)
                .Include(p => p.InsurancePlan)
                .FirstOrDefaultAsync(p => p.PolicyId == id);

            if (policy == null)
            {
                return NotFound();
            }

            if (policy.Status != "Pending" ||
                !policy.Customer.IsActive ||
                !policy.InsurancePlan.IsActive ||
                policy.StartDate.Date > DateTime.Today ||
                policy.EndDate.Date <= DateTime.Today)
            {
                TempData["Error"] =
                    "This policy cannot currently be activated.";

                return RedirectToAction(nameof(Index));
            }

            policy.Status = "Active";

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Policy activated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Load customer and insurance plan dropdowns
        private async Task LoadDropdowns()
        {
            var customers = await _context.Customers
                .Where(c => c.IsActive)
                .OrderBy(c => c.FullName)
                .ToListAsync();

            var plans = await _context.InsurancePlans
                .Where(p => p.IsActive)
                .OrderBy(p => p.PlanName)
                .ToListAsync();

            ViewBag.Customers = new SelectList(
                customers,
                "CustomerId",
                "FullName");

            ViewBag.Plans = new SelectList(
                plans,
                "InsurancePlanId",
                "PlanName");

            ViewBag.PlanData = plans;
        }
    }
}
