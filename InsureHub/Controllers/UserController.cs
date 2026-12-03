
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
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly ApplicationDbContext _context;

        public UserController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Display all user accounts
        public async Task<IActionResult> Index(
            string? search)
        {
            var query = _userManager.Users
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    u.FullName.Contains(search) ||
                    (u.Email != null &&
                     u.Email.Contains(search)));
            }

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var result = new List<UserListViewModel>();

            foreach (var user in users)
            {
                var roles =
                    await _userManager.GetRolesAsync(user);

                result.Add(new UserListViewModel
                {
                    Id = user.Id,

                    FullName = user.FullName,

                    Email = user.Email ?? "",

                    Role = string.Join(", ", roles),

                    CreatedAt = user.CreatedAt,

                    IsLocked =
                        await _userManager
                            .IsLockedOutAsync(user)
                });
            }

            ViewData["Search"] = search;

            ViewBag.AdminCount =
                (await _userManager
                    .GetUsersInRoleAsync("Admin")).Count;

            ViewBag.AgentCount =
                (await _userManager
                    .GetUsersInRoleAsync("Agent")).Count;

            ViewBag.CustomerCount =
                (await _userManager
                    .GetUsersInRoleAsync("Customer")).Count;

            return View(result);
        }

        // Display create account form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCustomers();

            return View(new UserCreateViewModel());
        }

        // Create a new user account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            UserCreateViewModel model)
        {
            if (model.Role != "Agent" &&
                model.Role != "Customer")
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Invalid user role.");
            }

            if (model.Role == "Customer")
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c =>
                        c.CustomerId == model.CustomerId &&
                        c.IsActive);

                if (customer == null)
                {
                    ModelState.AddModelError(
                        nameof(model.CustomerId),
                        "Select an active customer.");
                }
                else
                {
                    bool alreadyLinked =
                        await _userManager.Users.AnyAsync(u =>
                            u.CustomerId == customer.CustomerId);

                    if (alreadyLinked)
                    {
                        ModelState.AddModelError(
                            nameof(model.CustomerId),
                            "This customer already has an account.");
                    }

                    if (!string.Equals(
                        customer.Email,
                        model.Email,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError(
                            nameof(model.Email),
                            "Email must match the customer record.");
                    }
                }
            }

            if (await _userManager
                .FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email is already registered.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCustomers();

                return View(model);
            }

            var user = new ApplicationUser
            {
                FullName = model.FullName,

                UserName = model.Email,

                Email = model.Email,

                EmailConfirmed = false,

                CreatedAt = DateTime.UtcNow,

                LockoutEnabled = true,

                CustomerId = model.Role == "Customer"
                    ? model.CustomerId
                    : null
            };

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (result.Succeeded)
            {
                var roleResult =
                    await _userManager.AddToRoleAsync(
                        user, model.Role);

                if (roleResult.Succeeded)
                {
                    await transaction.CommitAsync();

                    TempData["Success"] =
                        "User account created successfully!";

                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }
            }

            await transaction.RollbackAsync();

            await LoadCustomers();

            return View(model);
        }

        // Load customers without user accounts
        private async Task LoadCustomers()
        {
            var customers = await _context.Customers
                .Where(c => c.IsActive &&
                    !_context.Users.Any(u =>
                        u.CustomerId == c.CustomerId))
                .OrderBy(c => c.FullName)
                .ToListAsync();

            ViewBag.Customers = new SelectList(
                customers,
                "CustomerId",
                "FullName");
        }
    }
}
