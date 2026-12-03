
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.Models;
using InsureHub.ViewModels;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CustomerPortalController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public CustomerPortalController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Retrieve authenticated customer
        private async Task<Customer?> GetCustomerAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user?.CustomerId == null)
            {
                return null;
            }

            return await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == user.CustomerId &&
                    c.IsActive);
        }

        // Customer dashboard
        public async Task<IActionResult> Index()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var today = DateTime.Today;

            var policies = _context.Policies
                .Where(p =>
                    p.CustomerId == customer.CustomerId);

            var claims = _context.Claims
                .Where(c =>
                    c.Policy.CustomerId ==
                    customer.CustomerId);

            var payments = _context.Payments
                .Where(p =>
                    p.Policy.CustomerId ==
                    customer.CustomerId &&
                    p.Status == "Paid");

            var totalPremium = await policies
                .SumAsync(p =>
                    p.PremiumAmount *
                    p.DurationInYears);

            var totalPaid = await payments
                .SumAsync(p => p.Amount);

            var model = new CustomerDashboardViewModel
            {
                CustomerName = customer.FullName,

                TotalPolicies =
                    await policies.CountAsync(),

                ActivePolicies =
                    await policies.CountAsync(p =>
                        p.Status == "Active" &&
                        p.StartDate <= today &&
                        p.EndDate > today),

                TotalClaims =
                    await claims.CountAsync(),

                PendingClaims =
                    await claims.CountAsync(c =>
                        c.Status == "Pending"),

                ApprovedClaims =
                    await claims.CountAsync(c =>
                        c.Status == "Approved"),

                TotalPremium = totalPremium,

                TotalPaid = totalPaid,

                OutstandingBalance =
                    Math.Max(0, totalPremium - totalPaid)
            };

            return View(model);
        }

        // Display own policies
        public async Task<IActionResult> MyPolicies()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var policies = await _context.Policies
                .Include(p => p.InsurancePlan)
                .Include(p => p.Customer)
                .Where(p =>
                    p.CustomerId == customer.CustomerId)
                .AsNoTracking()
                .OrderByDescending(p => p.PolicyId)
                .ToListAsync();

            return View(policies);
        }

        // Display own policy details
        public async Task<IActionResult> PolicyDetails(int id)
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var policy = await _context.Policies
                .Include(p => p.Customer)
                .Include(p => p.InsurancePlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.PolicyId == id &&
                    p.CustomerId == customer.CustomerId);

            if (policy == null)
            {
                return NotFound();
            }

            return View(policy);
        }

        // Display own claims
        public async Task<IActionResult> MyClaims()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var claims = await _context.Claims
                .Include(c => c.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .Where(c =>
                    c.Policy.CustomerId ==
                    customer.CustomerId)
                .AsNoTracking()
                .OrderByDescending(c => c.ClaimId)
                .ToListAsync();

            return View(claims);
        }

        // Display claim submission form
        [HttpGet]
        public async Task<IActionResult> SubmitClaim()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            await LoadPolicies(customer.CustomerId);

            return View(new ClaimCreateViewModel());
        }

        // Submit own insurance claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitClaim(
            ClaimCreateViewModel model)
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var today = DateTime.Today;

            var policy = await _context.Policies
                .FirstOrDefaultAsync(p =>
                    p.PolicyId == model.PolicyId &&
                    p.CustomerId == customer.CustomerId &&
                    p.Status == "Active" &&
                    p.StartDate <= today &&
                    p.EndDate > today);

            if (policy == null)
            {
                ModelState.AddModelError(
                    nameof(model.PolicyId),
                    "Select one of your active policies.");
            }
            else
            {
                if (model.ClaimAmount >
                    policy.CoverageAmount)
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimAmount),
                        "Claim exceeds policy coverage.");
                }

                if (model.IncidentDate.Date <
                    policy.StartDate.Date ||
                    model.IncidentDate.Date >=
                    policy.EndDate.Date)
                {
                    ModelState.AddModelError(
                        nameof(model.IncidentDate),
                        "Incident must occur during coverage.");
                }
            }

            if (model.IncidentDate.Date > today)
            {
                ModelState.AddModelError(
                    nameof(model.IncidentDate),
                    "Incident date cannot be in the future.");
            }

            if (decimal.Round(model.ClaimAmount, 2)
                != model.ClaimAmount)
            {
                ModelState.AddModelError(
                    nameof(model.ClaimAmount),
                    "Use a maximum of two decimal places.");
            }

            if (!ModelState.IsValid || policy == null)
            {
                await LoadPolicies(customer.CustomerId);

                return View(model);
            }

            var claim = new Claim
            {
                ClaimNumber = "CLM-" +
                    Guid.NewGuid().ToString("N")
                    .ToUpperInvariant(),

                PolicyId = policy.PolicyId,

                ClaimAmount = model.ClaimAmount,

                Description = model.Description,

                IncidentDate = model.IncidentDate.Date,

                ClaimDate = DateTime.UtcNow,

                Status = "Pending"
            };

            _context.Claims.Add(claim);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your claim has been submitted successfully.";

            return RedirectToAction(nameof(MyClaims));
        }

        // Display own payment history
        public async Task<IActionResult> MyPayments()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var payments = await _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .Where(p =>
                    p.Policy.CustomerId ==
                    customer.CustomerId)
                .AsNoTracking()
                .OrderByDescending(p => p.PaymentId)
                .ToListAsync();

            return View(payments);
        }

        // Display own payment receipt
        public async Task<IActionResult> Receipt(int id)
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var payment = await _context.Payments
                .Include(p => p.Policy)
                .ThenInclude(p => p.Customer)
                .Include(p => p.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == id &&
                    p.Policy.CustomerId ==
                    customer.CustomerId);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }

        // Browse available insurance plans
        public async Task<IActionResult> Plans()
        {
            var customer = await GetCustomerAsync();

            if (customer == null)
            {
                return Forbid();
            }

            var plans = await _context.InsurancePlans
                .Where(p => p.IsActive)
                .AsNoTracking()
                .ToListAsync();

            return View(plans);
        }

        // Load only the current customer's active policies
        private async Task LoadPolicies(int customerId)
        {
            var today = DateTime.Today;

            var policies = await _context.Policies
                .Where(p =>
                    p.CustomerId == customerId &&
                    p.Status == "Active" &&
                    p.StartDate <= today &&
                    p.EndDate > today)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Policies = new SelectList(
                policies,
                "PolicyId",
                "PolicyNumber");
        }
    }
}
