
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using InsureHub.Models;
using InsureHub.ViewModels;

namespace InsureHub.Controllers
{
    public class AccountController : Controller
    {
        
        private readonly SignInManager<ApplicationUser>
            _signInManager;

        private readonly UserManager<ApplicationUser>
            _userManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }


        // Display login page
        
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Customer"))
                {
                    return RedirectToAction(
                        "Index", "CustomerPortal");
                }

                if (User.IsInRole("Admin") ||
                    User.IsInRole("Agent"))
                {
                    return RedirectToAction("Index", "Home");
                }

                return RedirectToAction(nameof(AccessDenied));
            }

            ViewData["ReturnUrl"] = returnUrl;

            return View(new LoginViewModel());
        }


        // Process login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result =
                await _signInManager.PasswordSignInAsync(
                    model.Email,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true);

            
            if (result.Succeeded)
            {
                var user = await _userManager
                    .FindByEmailAsync(model.Email);

                if (user != null)
                {
                    if (await _userManager.IsInRoleAsync(
                        user, "Customer"))
                    {
                        return RedirectToAction(
                            "Index", "CustomerPortal");
                    }

                    if (await _userManager.IsInRoleAsync(
                            user, "Admin") ||
                        await _userManager.IsInRoleAsync(
                            user, "Agent"))
                    {
                        if (!string.IsNullOrEmpty(returnUrl) &&
                            Url.IsLocalUrl(returnUrl))
                        {
                            return LocalRedirect(returnUrl);
                        }

                        return RedirectToAction("Index", "Home");
                    }
                }

                await _signInManager.SignOutAsync();

                return RedirectToAction(nameof(AccessDenied));
            }


            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Account temporarily locked. Try again later.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");
            }

            return View(model);
        }

        // Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }

        // Access denied
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
