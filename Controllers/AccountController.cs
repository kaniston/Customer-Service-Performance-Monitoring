
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HyundaiPerformanceMonitoring.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        private static readonly string[] AllowedRoles =
        {
            "Admin",
            "Supervisor",
            "User"
        };

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        // ==========================================
        // LOGIN - GET
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            await LoadRoles();

            return View(new LoginViewModel());
        }

        // ==========================================
        // LOGIN - POST
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            await LoadRoles();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string loginValue = model.EmployeeIdOrEmail.Trim();

            string normalizedEmail =
                _userManager.NormalizeEmail(loginValue);

            string normalizedEmployeeId =
                loginValue.ToUpperInvariant();

            // Find account using Employee ID or Email.
            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.NormalizedEmail == normalizedEmail ||
                u.EmployeeId.ToUpper() == normalizedEmployeeId);

            // Reject missing or inactive accounts.
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login details or role.");

                return View(model);
            }

            // Check that the selected role is permitted.
            if (string.IsNullOrWhiteSpace(model.SelectedRole) ||
                !AllowedRoles.Contains(model.SelectedRole))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login details or role.");

                return View(model);
            }

            // Confirm that the role exists and belongs to this employee.
            bool roleExists =
                await _roleManager.RoleExistsAsync(model.SelectedRole);

            bool userHasRole =
                await _userManager.IsInRoleAsync(user, model.SelectedRole);

            if (!roleExists || !userHasRole)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login details or role.");

                return View(model);
            }

            // Verify password and apply Identity lockout protection.
            var signInResult = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (!signInResult.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login details or role.");

                return View(model);
            }

            // Redirect according to the verified role.
            return model.SelectedRole switch
            {
                "Admin" => RedirectToAction("Admin", "Dashboard"),

                "Supervisor" => RedirectToAction(
                    "Supervisor", "Dashboard"),

                "User" => RedirectToAction(
                    "Employee", "Dashboard"),

                _ => RedirectToAction("Login", "Account")
            };
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login", "Account");
        }

        // ==========================================
        // ACCESS DENIED
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ==========================================
        // LOAD ALLOWED ROLES
        // ==========================================

        private async Task LoadRoles()
        {
            ViewBag.Roles = await _roleManager.Roles
                .Where(r =>
                    r.Name != null &&
                    AllowedRoles.Contains(r.Name))
                .Select(r => r.Name!)
                .OrderBy(r => r)
                .ToListAsync();
        }
    }
}
