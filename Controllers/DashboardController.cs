
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HyundaiPerformanceMonitoring.Data;
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HyundaiPerformanceMonitoring.Controllers
{
    [Authorize(Roles = "Admin,Supervisor,User")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ADMIN DASHBOARD
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Admin()
        {
            return await LoadDashboardAsync("Administrator");
        }

        // SUPERVISOR DASHBOARD
        [HttpGet]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> Supervisor()
        {
            return await LoadDashboardAsync("Supervisor");
        }

        // EMPLOYEE DASHBOARD
        [HttpGet]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> Employee()
        {
            return await LoadDashboardAsync("Employee");
        }

        // LOAD DASHBOARD DATA
        private async Task<IActionResult> LoadDashboardAsync(
            string role)
        {
            // Get logged-in user ID.
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Forbid();
            }

            // Verify current account.
            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
            {
                return Forbid();
            }

            // Active employees.
            var employeeQuery = _context.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .AsQueryable();

            // Service records belonging to active employees.
            var recordQuery = _context.ProductionRecords
                .Include(r => r.Employee)
                .AsNoTracking()
                .Where(r =>
                    r.Employee != null &&
                    r.Employee.IsActive)
                .AsQueryable();

            // ==========================================
            // ROLE-BASED DATA ACCESS
            // ==========================================

            if (role == "Administrator")
            {
                // Admin can view all active employees
                // and their service records.
            }
            else if (role == "Supervisor")
            {
                if (!string.IsNullOrWhiteSpace(
                    currentUser.Department))
                {
                    // Supervisor sees active employees
                    // from their own department.
                    employeeQuery = employeeQuery.Where(
                        u => u.Department ==
                             currentUser.Department);

                    recordQuery = recordQuery.Where(
                        r => r.Employee != null &&
                        r.Employee.Department ==
                        currentUser.Department);
                }
                else
                {
                    // Supervisor without a department
                    // sees only personal information.
                    employeeQuery = employeeQuery.Where(
                        u => u.Id == userId);

                    recordQuery = recordQuery.Where(
                        r => r.EmployeeUserId == userId);
                }
            }
            else if (role == "Employee")
            {
                // Employee sees only personal information.
                employeeQuery = employeeQuery.Where(
                    u => u.Id == userId);

                recordQuery = recordQuery.Where(
                    r => r.EmployeeUserId == userId);
            }
            else
            {
                return Forbid();
            }

            // Retrieve authorized employees.
            var employees = await employeeQuery
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // Retrieve authorized service records.
            var records = await recordQuery
                .OrderByDescending(r => r.ServiceDate)
                .ToListAsync();

            // ==========================================
            // 1. MAIN DASHBOARD STATISTICS
            // ==========================================

            ViewBag.Role = role;

            ViewBag.EmployeeCount = employees.Count;

            ViewBag.TotalRecords = records.Count;

            ViewBag.TotalRequests =
                records.Sum(r => r.TotalRequests);

            ViewBag.CompletedRequests =
                records.Sum(r => r.CompletedRequests);

            ViewBag.PendingRequests =
                records.Sum(r => r.PendingRequests);

            ViewBag.AverageSatisfaction =
                records.Count > 0
                ? records.Average(
                    r => r.CustomerSatisfaction)
                : 0m;

            ViewBag.AverageOEE =
                records.Count > 0
                ? records.Average(r => r.OEE)
                : 0m;

            ViewBag.AverageAvailability =
                records.Count > 0
                ? records.Average(r => r.Availability)
                : 0m;

            ViewBag.AverageProductivity =
                records.Count > 0
                ? records.Average(r => r.Productivity)
                : 0m;

            ViewBag.AverageQuality =
                records.Count > 0
                ? records.Average(r => r.Quality)
                : 0m;

            // ==========================================
            // 2. EMPLOYEE PERFORMANCE COMPARISON
            // ==========================================

            var employeePerformance = records
                .Where(r => r.Employee != null)
                .GroupBy(r => r.EmployeeUserId)
                .Select(group => new
                {
                    EmployeeName =
                        group.First().Employee!.FullName,

                    EmployeeId =
                        group.First().Employee!.EmployeeId,

                    Department =
                        group.First().Employee!.Department,

                    TotalRecords = group.Count(),

                    TotalRequests =
                        group.Sum(r => r.TotalRequests),

                    CompletedRequests =
                        group.Sum(r => r.CompletedRequests),

                    PendingRequests =
                        group.Sum(r => r.PendingRequests),

                    AverageOEE =
                        group.Average(r => r.OEE),

                    AverageSatisfaction =
                        group.Average(
                            r => r.CustomerSatisfaction)
                })
                .OrderByDescending(x => x.AverageOEE)
                .ToList();

            ViewBag.EmployeePerformance =
                employeePerformance;

            // ==========================================
            // 3. TOP FIVE PERFORMERS
            // ==========================================

            ViewBag.TopPerformers = employeePerformance
                .Take(5)
                .ToList();

            // ==========================================
            // 4. DEPARTMENT-WISE PERFORMANCE
            // ==========================================

            var departmentPerformance = records
                .Where(r => r.Employee != null)
                .GroupBy(r =>
                    string.IsNullOrWhiteSpace(
                        r.Employee!.Department)
                        ? "Unassigned"
                        : r.Employee.Department)
                .Select(group => new
                {
                    Department = group.Key,

                    EmployeeCount = group
                        .Select(r => r.EmployeeUserId)
                        .Distinct()
                        .Count(),

                    TotalRecords = group.Count(),

                    TotalRequests =
                        group.Sum(r => r.TotalRequests),

                    CompletedRequests =
                        group.Sum(r => r.CompletedRequests),

                    PendingRequests =
                        group.Sum(r => r.PendingRequests),

                    AverageOEE =
                        group.Average(r => r.OEE),

                    AverageSatisfaction =
                        group.Average(
                            r => r.CustomerSatisfaction)
                })
                .OrderByDescending(x => x.AverageOEE)
                .ToList();

            ViewBag.DepartmentPerformance =
                departmentPerformance;

            // ==========================================
            // 5. PERFORMANCE ALERT OVERVIEW
            // ==========================================

            int criticalAlerts = 0;
            int warningAlerts = 0;

            foreach (var record in records)
            {
                // Availability.
                AddAlert(
                    record.Availability < 85,
                    record.Availability < 70,
                    ref criticalAlerts,
                    ref warningAlerts);

                // Productivity.
                AddAlert(
                    record.Productivity < 80,
                    record.Productivity < 60,
                    ref criticalAlerts,
                    ref warningAlerts);

                // Quality.
                AddAlert(
                    record.Quality < 90,
                    record.Quality < 75,
                    ref criticalAlerts,
                    ref warningAlerts);

                // Customer satisfaction.
                AddAlert(
                    record.CustomerSatisfaction < 3.5m,
                    record.CustomerSatisfaction < 2.5m,
                    ref criticalAlerts,
                    ref warningAlerts);

                // Pending requests.
                AddAlert(
                    record.PendingRequests > 10,
                    record.PendingRequests > 20,
                    ref criticalAlerts,
                    ref warningAlerts);

                // Rework rate.
                if (record.CompletedRequests > 0)
                {
                    decimal reworkRate =
                        (decimal)record.ReworkCount /
                        record.CompletedRequests * 100;

                    AddAlert(
                        reworkRate > 10,
                        reworkRate > 20,
                        ref criticalAlerts,
                        ref warningAlerts);
                }
            }

            ViewBag.CriticalAlerts = criticalAlerts;

            ViewBag.WarningAlerts = warningAlerts;

            ViewBag.TotalAlerts =
                criticalAlerts + warningAlerts;

            // ==========================================
            // 6. DAILY PERFORMANCE TRENDS
            // ==========================================

            ViewBag.DailyTrends = records
                .GroupBy(r => r.ServiceDate.Date)
                .Select(group => new
                {
                    ServiceDate = group.Key,

                    TotalRequests =
                        group.Sum(r => r.TotalRequests),

                    CompletedRequests =
                        group.Sum(r => r.CompletedRequests),

                    AverageOEE =
                        group.Average(r => r.OEE),

                    AverageSatisfaction =
                        group.Average(
                            r => r.CustomerSatisfaction)
                })
                .OrderByDescending(x => x.ServiceDate)
                .ToList();

            // ==========================================
            // 7. MONTHLY PERFORMANCE TRENDS
            // ==========================================

            ViewBag.MonthlyTrends = records
                .GroupBy(r => new
                {
                    r.ServiceDate.Year,
                    r.ServiceDate.Month
                })
                .Select(group => new
                {
                    Year = group.Key.Year,

                    Month = group.Key.Month,

                    MonthLabel = new DateTime(
                        group.Key.Year,
                        group.Key.Month,
                        1).ToString("MMM yyyy"),

                    SortDate = new DateTime(
                        group.Key.Year,
                        group.Key.Month,
                        1),

                    TotalRequests =
                        group.Sum(r => r.TotalRequests),

                    CompletedRequests =
                        group.Sum(r => r.CompletedRequests),

                    AverageOEE =
                        group.Average(r => r.OEE),

                    AverageSatisfaction =
                        group.Average(
                            r => r.CustomerSatisfaction)
                })
                .OrderBy(x => x.SortDate)
                .ToList();

            // Display the dashboard.
            return View("Index");
        }

        // ==========================================
        // ALERT COUNT HELPER
        // ==========================================

        private static void AddAlert(
            bool condition,
            bool isCritical,
            ref int critical,
            ref int warning)
        {
            if (!condition)
            {
                return;
            }

            if (isCritical)
            {
                critical++;
            }
            else
            {
                warning++;
            }
        }
    }
}
