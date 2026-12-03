using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent")]
    public class InsurancePlanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InsurancePlanController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all insurance plans
        public async Task<IActionResult> Index()
        {
            var plans = await _context.InsurancePlans
                .AsNoTracking()
                .OrderBy(p => p.InsurancePlanId)
                .ToListAsync();

            return View(plans);
        }

        // Display insurance plan details
        public async Task<IActionResult> Details(int id)
        {
            var plan = await _context.InsurancePlans
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.InsurancePlanId == id);

            if (plan == null)
            {
                return NotFound();
            }

            return View(plan);
        }
    }
}
