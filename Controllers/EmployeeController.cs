
using System.ComponentModel.DataAnnotations;
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HyundaiPerformanceMonitoring.Controllers
{
    [Authorize(Roles = "Admin")]
    public class EmployeeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        private static readonly string[] AllowedRoles =
        {
            "Admin",
            "Supervisor",
            "User"
        };

        public EmployeeController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ==========================================
        // EMPLOYEE LIST
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var employees = await _userManager.Users
                .OrderBy(u => u.EmployeeId)
                .ToListAsync();

            return View(employees);
        }

        // ==========================================
        // CREATE EMPLOYEE - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadRoles();
            return View();
        }

        // ==========================================
        // CREATE EMPLOYEE - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string fullName,
            string employeeId,
            string email,
            string department,
            string password,
            string role)
        {
            await LoadRoles();

            fullName = fullName?.Trim() ?? "";
            employeeId = employeeId?.Trim() ?? "";
            email = email?.Trim() ?? "";
            department = department?.Trim() ?? "";
            role = role?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(employeeId) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(role))
            {
                ModelState.AddModelError(
                    "", "Fill all required fields.");

                return View();
            }

            if (!new EmailAddressAttribute().IsValid(email))
            {
                ModelState.AddModelError(
                    "", "Enter a valid email address.");

                return View();
            }

            if (!AllowedRoles.Contains(role))
            {
                ModelState.AddModelError(
                    "", "Invalid role selected.");

                return View();
            }

            if (!await _roleManager.RoleExistsAsync(role))
            {
                ModelState.AddModelError(
                    "", "Selected role does not exist.");

                return View();
            }

            bool employeeIdExists = await _userManager.Users
                .AnyAsync(u =>
                    u.EmployeeId.ToUpper() == employeeId.ToUpper());

            if (employeeIdExists)
            {
                ModelState.AddModelError(
                    "", "Employee ID already exists.");

                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                EmployeeId = employeeId,
                Department = department,
                IsActive = true
            };

            // Identity securely hashes the password.
            var createResult =
                await _userManager.CreateAsync(user, password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        "", error.Description);
                }

                return View();
            }

            var roleResult =
                await _userManager.AddToRoleAsync(user, role);

            if (!roleResult.Succeeded)
            {
                // Remove the account if role assignment fails.
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        "", error.Description);
                }

                return View();
            }

            TempData["Success"] =
                "Employee created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // EDIT EMPLOYEE - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var employee =
                await _userManager.FindByIdAsync(id);

            if (employee == null)
                return NotFound();

            await LoadRoles();

            var currentRoles =
                await _userManager.GetRolesAsync(employee);

            ViewBag.CurrentRole =
                currentRoles.FirstOrDefault() ?? "";

            return View(employee);
        }

        // ==========================================
        // EDIT EMPLOYEE - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id,
            string fullName,
            string employeeId,
            string email,
            string department,
            string role)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var employee =
                await _userManager.FindByIdAsync(id);

            if (employee == null)
                return NotFound();

            await LoadRoles();

            fullName = fullName?.Trim() ?? "";
            employeeId = employeeId?.Trim() ?? "";
            email = email?.Trim() ?? "";
            department = department?.Trim() ?? "";
            role = role?.Trim() ?? "";

            var currentRoles =
                await _userManager.GetRolesAsync(employee);

            string currentRole =
                currentRoles.FirstOrDefault() ?? "";

            ViewBag.CurrentRole = currentRole;

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(employeeId) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(role))
            {
                ModelState.AddModelError(
                    "", "Fill all required fields.");

                return View(employee);
            }

            if (!new EmailAddressAttribute().IsValid(email))
            {
                ModelState.AddModelError(
                    "", "Enter a valid email address.");

                return View(employee);
            }

            if (!AllowedRoles.Contains(role))
            {
                ModelState.AddModelError(
                    "", "Invalid role selected.");

                return View(employee);
            }

            if (!await _roleManager.RoleExistsAsync(role))
            {
                ModelState.AddModelError(
                    "", "Selected role does not exist.");

                return View(employee);
            }

            bool employeeIdExists = await _userManager.Users
                .AnyAsync(u =>
                    u.Id != id &&
                    u.EmployeeId.ToUpper() == employeeId.ToUpper());

            if (employeeIdExists)
            {
                ModelState.AddModelError(
                    "", "Employee ID already exists.");

                return View(employee);
            }

            // Prevent an Admin from changing their own role.
            string currentUserId =
                _userManager.GetUserId(User) ?? "";

            if (employee.Id == currentUserId &&
                currentRoles.Contains("Admin") &&
                role != "Admin")
            {
                ModelState.AddModelError(
                    "", "You cannot remove your own Admin role.");

                return View(employee);
            }

            // Prevent removal of the last active Admin.
            if (currentRoles.Contains("Admin") &&
                role != "Admin" &&
                await IsLastActiveAdminAsync(employee))
            {
                ModelState.AddModelError(
                    "", "You cannot remove the last active Admin.");

                return View(employee);
            }

            employee.FullName = fullName;
            employee.EmployeeId = employeeId;
            employee.Email = email;
            employee.UserName = email;
            employee.Department = department;

            var updateResult =
                await _userManager.UpdateAsync(employee);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(
                        "", error.Description);
                }

                return View(employee);
            }

            if (currentRole != role ||
                currentRoles.Count != 1)
            {
                if (currentRoles.Count > 0)
                {
                    var removeResult =
                        await _userManager.RemoveFromRolesAsync(
                            employee, currentRoles);

                    if (!removeResult.Succeeded)
                    {
                        foreach (var error in removeResult.Errors)
                        {
                            ModelState.AddModelError(
                                "", error.Description);
                        }

                        return View(employee);
                    }
                }

                var addResult =
                    await _userManager.AddToRoleAsync(
                        employee, role);

                if (!addResult.Succeeded)
                {
                    // Attempt to restore previous roles.
                    if (currentRoles.Count > 0)
                    {
                        await _userManager.AddToRolesAsync(
                            employee, currentRoles);
                    }

                    foreach (var error in addResult.Errors)
                    {
                        ModelState.AddModelError(
                            "", error.Description);
                    }

                    return View(employee);
                }
            }

            TempData["Success"] =
                "Employee updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // ACTIVATE / DEACTIVATE EMPLOYEE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var employee =
                await _userManager.FindByIdAsync(id);

            if (employee == null)
                return NotFound();

            string currentUserId =
                _userManager.GetUserId(User) ?? "";

            // Prevent self-deactivation.
            if (employee.Id == currentUserId)
            {
                TempData["Error"] =
                    "You cannot deactivate your own account.";

                return RedirectToAction(nameof(Index));
            }

            var roles =
                await _userManager.GetRolesAsync(employee);

            // Prevent deactivation of the last active Admin.
            if (employee.IsActive &&
                roles.Contains("Admin") &&
                await IsLastActiveAdminAsync(employee))
            {
                TempData["Error"] =
                    "You cannot deactivate the last active Admin.";

                return RedirectToAction(nameof(Index));
            }

            employee.IsActive = !employee.IsActive;

            var result =
                await _userManager.UpdateAsync(employee);

            if (result.Succeeded)
            {
                TempData["Success"] = employee.IsActive
                    ? "Employee account activated successfully."
                    : "Employee account deactivated successfully.";
            }
            else
            {
                TempData["Error"] = string.Join(
                    ", ",
                    result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // RESET PASSWORD - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var employee =
                await _userManager.FindByIdAsync(id);

            if (employee == null)
                return NotFound();

            LoadEmployeeDetails(employee);

            return View();
        }

        // ==========================================
        // RESET PASSWORD - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string id,
            string newPassword,
            string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var employee =
                await _userManager.FindByIdAsync(id);

            if (employee == null)
                return NotFound();

            LoadEmployeeDetails(employee);

            if (string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError(
                    "", "Enter and confirm the new password.");

                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError(
                    "", "Passwords do not match.");

                return View();
            }

            // Identity generates a reset token and securely
            // updates the password hash.
            var token =
                await _userManager.GeneratePasswordResetTokenAsync(
                    employee);

            var result =
                await _userManager.ResetPasswordAsync(
                    employee, token, newPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "", error.Description);
                }

                return View();
            }

            TempData["Success"] =
                $"Password reset successfully for {employee.EmployeeId}.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // HELPER: CHECK LAST ACTIVE ADMIN
        // ==========================================

        private async Task<bool> IsLastActiveAdminAsync(
            ApplicationUser employee)
        {
            var admins =
                await _userManager.GetUsersInRoleAsync("Admin");

            int activeAdminCount =
                admins.Count(u => u.IsActive);

            return employee.IsActive &&
                   activeAdminCount <= 1;
        }

        // ==========================================
        // HELPER: LOAD EMPLOYEE DETAILS
        // ==========================================

        private void LoadEmployeeDetails(
            ApplicationUser employee)
        {
            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.EmployeeId;
            ViewBag.UserId = employee.Id;
        }

        // ==========================================
        // HELPER: LOAD APPROVED ROLES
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
