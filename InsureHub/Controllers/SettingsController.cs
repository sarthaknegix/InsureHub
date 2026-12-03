
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using InsureHub.Models;
using InsureHub.ViewModels;

namespace InsureHub.Controllers
{
    [Authorize(Roles = "Admin,Agent,Customer")]
    public class SettingsController : Controller
    {
        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly SignInManager<ApplicationUser>
            _signInManager;

        public SettingsController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // Display account settings
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var model = await BuildProfile(user);

            return View(model);
        }

        // Update profile name
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(
            [Bind("FullName")] ProfileViewModel model)
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (string.IsNullOrWhiteSpace(model.FullName))
            {
                ModelState.AddModelError(
                    nameof(model.FullName),
                    "Full name is required.");
            }

            if (!ModelState.IsValid)
            {
                var profile = await BuildProfile(user);

                profile.FullName = model.FullName;

                return View("Index", profile);
            }

            user.FullName = model.FullName.Trim();

            var result = await _userManager
                .UpdateAsync(user);

            if (result.Succeeded)
            {
                await _signInManager
                    .RefreshSignInAsync(user);

                TempData["Success"] =
                    "Profile updated successfully!";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            return View("Index", await BuildProfile(user));
        }

        // Display change password form
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // Update account password
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (model.CurrentPassword ==
                model.NewPassword)
            {
                ModelState.AddModelError(
                    nameof(model.NewPassword),
                    "Choose a different new password.");

                return View(model);
            }

            var result = await _userManager
                .ChangePasswordAsync(
                    user,
                    model.CurrentPassword,
                    model.NewPassword);

            if (result.Succeeded)
            {
                await _signInManager
                    .RefreshSignInAsync(user);

                TempData["Success"] =
                    "Password changed successfully!";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            return View(model);
        }

        // Prepare account profile
        private async Task<ProfileViewModel> BuildProfile(
            ApplicationUser user)
        {
            var roles = await _userManager
                .GetRolesAsync(user);

            return new ProfileViewModel
            {
                FullName = user.FullName,

                Email = user.Email ?? "",

                Role = string.Join(", ", roles),

                CreatedAt = user.CreatedAt
            };
        }
    }
}
