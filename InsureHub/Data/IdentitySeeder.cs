
using Microsoft.AspNetCore.Identity;
using InsureHub.Models;

namespace InsureHub.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services)
        {
            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();

            var configuration = services
                .GetRequiredService<IConfiguration>();

            string[] roles =
            {
                "Admin",
                "Agent",
                "Customer"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            string.Join(", ",
                                result.Errors.Select(
                                    e => e.Description)));
                    }
                }
            }

            string? adminEmail =
                configuration["AdminAccount:Email"];

            string? adminPassword =
                configuration["AdminAccount:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            var existingAdmin =
                await userManager.FindByEmailAsync(adminEmail);

            if (existingAdmin == null)
            {
                var admin = new ApplicationUser
                {
                    FullName = "System Administrator",
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    LockoutEnabled = true
                };

                var result = await userManager.CreateAsync(
                    admin, adminPassword);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ",
                            result.Errors.Select(
                                e => e.Description)));
                }

                var roleResult =
                    await userManager.AddToRoleAsync(
                        admin, "Admin");

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ",
                            roleResult.Errors.Select(
                                e => e.Description)));
                }
            }
            else if (!await userManager.IsInRoleAsync(
                existingAdmin, "Admin"))
            {
                throw new InvalidOperationException(
                    "The configured admin email already belongs " +
                    "to a non-admin account.");
            }
        }
    }
}
