using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InsureHub.Data;
using InsureHub.Models;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent")]
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // READ: Display and search customers
        public async Task<IActionResult> Index(string? search)
        {
            var customers = _context.Customers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                customers = customers.Where(c =>
                    c.FullName.Contains(search) ||
                    c.Email.Contains(search) ||
                    c.PhoneNumber.Contains(search));
            }

            ViewData["Search"] = search;

            return View(await customers
                .OrderByDescending(c => c.CustomerId)
                .ToListAsync());
        }

        // CREATE: Display registration form
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // CREATE: Save customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FullName,Email,PhoneNumber,DateOfBirth,Gender,Address,City,State,PinCode")]
            Customer customer)
        {
            ValidateCustomer(customer);

            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            customer.CreatedAt = DateTime.UtcNow;
            customer.IsActive = true;

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Customer added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // READ: View customer details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // UPDATE: Display edit form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // UPDATE: Save edited customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("CustomerId,FullName,Email,PhoneNumber,DateOfBirth,Gender,Address,City,State,PinCode")]
            Customer customer)
        {
            if (id != customer.CustomerId)
            {
                return BadRequest();
            }

            ValidateCustomer(customer);

            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            var existingCustomer = await _context.Customers
                .FindAsync(id);

            if (existingCustomer == null)
            {
                return NotFound();
            }

            existingCustomer.FullName = customer.FullName;
            existingCustomer.Email = customer.Email;
            existingCustomer.PhoneNumber = customer.PhoneNumber;
            existingCustomer.DateOfBirth = customer.DateOfBirth;
            existingCustomer.Gender = customer.Gender;
            existingCustomer.Address = customer.Address;
            existingCustomer.City = customer.City;
            existingCustomer.State = customer.State;
            existingCustomer.PinCode = customer.PinCode;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Customer updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // SOFT DELETE: Change customer status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            customer.IsActive = !customer.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = customer.IsActive
                ? "Customer activated successfully!"
                : "Customer deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Common validation method
        private void ValidateCustomer(Customer customer)
        {
            if (customer.DateOfBirth.Date >= DateTime.Today ||
                customer.DateOfBirth.Year < 1900)
            {
                ModelState.AddModelError(
                    nameof(customer.DateOfBirth),
                    "Please enter a valid date of birth.");
            }
        }
    }
}
