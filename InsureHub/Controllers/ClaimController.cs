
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
    public class ClaimController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClaimController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display and search claims
        public async Task<IActionResult> Index(
            string? search, string? status)
        {
            var claims = _context.Claims
                .Include(c => c.Policy)
                .ThenInclude(p => p.Customer)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                claims = claims.Where(c =>
                    c.ClaimNumber.Contains(search) ||
                    c.Policy.PolicyNumber.Contains(search) ||
                    c.Policy.Customer.FullName.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                claims = claims.Where(c =>
                    c.Status == status);
            }

            ViewData["Search"] = search;
            ViewData["Status"] = status;

            ViewBag.PendingClaims =
                await _context.Claims.CountAsync(
                    c => c.Status == "Pending");

            ViewBag.ApprovedClaims =
                await _context.Claims.CountAsync(
                    c => c.Status == "Approved");

            ViewBag.RejectedClaims =
                await _context.Claims.CountAsync(
                    c => c.Status == "Rejected");

            return View(await claims
                .OrderByDescending(c => c.ClaimId)
                .ToListAsync());
        }

        // Display claim registration form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadPolicies();

            return View(new ClaimCreateViewModel());
        }

        // Register new claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ClaimCreateViewModel model)
        {
            var today = DateTime.Today;

            var policy = await _context.Policies
                .FirstOrDefaultAsync(p =>
                    p.PolicyId == model.PolicyId &&
                    p.Status == "Active" &&
                    p.StartDate <= today &&
                    p.EndDate > today);

            if (policy == null)
            {
                ModelState.AddModelError(
                    nameof(model.PolicyId),
                    "Please select a valid active policy.");
            }
            else
            {
                if (model.ClaimAmount >
                    policy.CoverageAmount)
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimAmount),
                        "Claim amount exceeds policy coverage.");
                }

                if (model.IncidentDate.Date <
                    policy.StartDate.Date ||
                    model.IncidentDate.Date >=
                    policy.EndDate.Date)
                {
                    ModelState.AddModelError(
                        nameof(model.IncidentDate),
                        "Incident must occur during policy coverage.");
                }
            }

            // Validate incident date
            if (model.IncidentDate.Date > today)
            {
                ModelState.AddModelError(
                    nameof(model.IncidentDate),
                    "Incident date cannot be in the future.");
            }

            // NEW: Validate financial decimal precision
            if (decimal.Round(model.ClaimAmount, 2)
                != model.ClaimAmount)
            {
                ModelState.AddModelError(
                    nameof(model.ClaimAmount),
                    "Claim amount must have a maximum of two decimal places.");
            }

            // Check all validation rules
            if (!ModelState.IsValid || policy == null)
            {
                await LoadPolicies();

                return View(model);
            }

            var claim = new Claim
            {
                ClaimNumber = "CLM-" +
                    Guid.NewGuid().ToString("N")
                    .ToUpperInvariant(),

                PolicyId = model.PolicyId,

                ClaimAmount = model.ClaimAmount,

                Description = model.Description,

                IncidentDate = model.IncidentDate.Date,

                ClaimDate = DateTime.UtcNow,

                Status = "Pending"
            };

            _context.Claims.Add(claim);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Insurance claim submitted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // View claim details
        public async Task<IActionResult> Details(int id)
        {
            var claim = await _context.Claims
                .Include(c => c.Policy)
                .ThenInclude(p => p.Customer)
                .Include(c => c.Policy)
                .ThenInclude(p => p.InsurancePlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            return View(claim);
        }

        // Approve or reject claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review(
            int id, string decision, string? remarks)
        {
            if (decision != "Approved" &&
                decision != "Rejected")
            {
                return BadRequest();
            }

            if (string.IsNullOrWhiteSpace(remarks) ||
                remarks.Length > 500)
            {
                TempData["Error"] =
                    "Enter review remarks (maximum 500 characters).";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            var claim = await _context.Claims
                .Include(c => c.Policy)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            if (claim.Status != "Pending")
            {
                TempData["Error"] =
                    "This claim has already been reviewed.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            if (decision == "Approved")
            {
                var approvedAmount =
                    await _context.Claims
                    .Where(c =>
                        c.PolicyId == claim.PolicyId &&
                        c.Status == "Approved")
                    .SumAsync(c => c.ClaimAmount);

                if (approvedAmount + claim.ClaimAmount >
                    claim.Policy.CoverageAmount)
                {
                    TempData["Error"] =
                        "Approval would exceed remaining policy coverage.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
            }

            claim.Status = decision;
            claim.Remarks = remarks.Trim();
            claim.ReviewedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                $"Claim {decision.ToLowerInvariant()} successfully!";

            return RedirectToAction(
                nameof(Details), new { id });
        }

        // Load active insurance policies
        private async Task LoadPolicies()
        {
            var today = DateTime.Today;

            var policies = await _context.Policies
                .Include(p => p.Customer)
                .Where(p =>
                    p.Status == "Active" &&
                    p.StartDate <= today &&
                    p.EndDate > today)
                .AsNoTracking()
                .ToListAsync();

            var options = policies.Select(p => new
            {
                p.PolicyId,

                DisplayName =
                    p.Customer.FullName + " - " +
                    p.PolicyNumber
            });

            ViewBag.Policies = new SelectList(
                options,
                "PolicyId",
                "DisplayName");
        }
    }
}
