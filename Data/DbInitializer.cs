
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Identity;

namespace HyundaiPerformanceMonitoring.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(
            IServiceProvider services,
            IConfiguration configuration)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "Admin", "Supervisor", "User" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                        throw new Exception(string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }

            var email = configuration["BootstrapAdmin:Email"];
            var employeeId = configuration["BootstrapAdmin:EmployeeId"];
            var fullName = configuration["BootstrapAdmin:FullName"];
            var password = configuration["BootstrapAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(employeeId) ||
                string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(password))
                throw new Exception("Bootstrap Admin credentials are missing.");

            var admin = await userManager.FindByEmailAsync(email);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    EmployeeId = employeeId,
                    FullName = fullName,
                    Department = "Administration",
                    IsActive = true
                };

                var result = await userManager.CreateAsync(admin, password);

                if (!result.Succeeded)
                    throw new Exception(string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                var result = await userManager.AddToRoleAsync(admin, "Admin");

                if (!result.Succeeded)
                    throw new Exception(string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }
        }
    }
}
