
using System;
using System.Collections.Generic;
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
    public class PerformanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PerformanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate)
        {
            // Get current logged-in user.
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Forbid();
            }

            // Verify account status.
            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
            {
                return Forbid();
            }

            // Get active employees' service records.
            var recordsQuery = _context.ProductionRecords
                .Include(r => r.Employee)
                .AsNoTracking()
                .Where(r =>
                    r.Employee != null &&
                    r.Employee.IsActive)
                .AsQueryable();

            // Apply role-based authorization.
            if (User.IsInRole("Admin"))
            {
                // Admin can view all active employees.
            }
            else if (User.IsInRole("Supervisor"))
            {
                if (string.IsNullOrWhiteSpace(
                    currentUser.Department))
                {
                    // Supervisor without a department sees own records.
                    recordsQuery = recordsQuery.Where(
                        r => r.EmployeeUserId == userId);
                }
                else
                {
                    // Supervisor sees only their department.
                    recordsQuery = recordsQuery.Where(
                        r => r.Employee != null &&
                        r.Employee.Department ==
                        currentUser.Department);
                }
            }
            else if (User.IsInRole("User"))
            {
                // Employee sees only personal performance.
                recordsQuery = recordsQuery.Where(
                    r => r.EmployeeUserId == userId);
            }
            else
            {
                return Forbid();
            }

            // Validate date range.
            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                ViewBag.FilterError =
                    "From date cannot be later than To date.";

                ViewBag.FromDate =
                    fromDate.Value.ToString("yyyy-MM-dd");

                ViewBag.ToDate =
                    toDate.Value.ToString("yyyy-MM-dd");

                ViewBag.EmployeeCount = 0;
                ViewBag.AverageEfficiency = 0m;
                ViewBag.TopPerformer = "No Data";
                ViewBag.IsPersonalView =
                    User.IsInRole("User");

                return View(
                    new List<EmployeePerformanceComparisonViewModel>());
            }

            // Apply starting date filter.
            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                recordsQuery = recordsQuery.Where(
                    r => r.ServiceDate >= startDate);
            }

            // Apply ending date filter.
            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);

                recordsQuery = recordsQuery.Where(
                    r => r.ServiceDate < endDate);
            }

            // Retrieve authorized records.
            var records = await recordsQuery
                .OrderByDescending(r => r.ServiceDate)
                .ToListAsync();

            // Group records employee-wise.
            var employeeGroups = records
                .GroupBy(r => r.EmployeeUserId);

            var performanceList =
                new List<EmployeePerformanceComparisonViewModel>();

            foreach (var group in employeeGroups)
            {
                var employeeRecords = group.ToList();

                var employee =
                    employeeRecords.First().Employee;

                if (employee == null)
                {
                    continue;
                }

                // Aggregate service data.
                int totalRecords = employeeRecords.Count;

                int totalRequests = employeeRecords.Sum(
                    r => r.TotalRequests);

                int targetRequests = employeeRecords.Sum(
                    r => r.TargetRequests);

                int completedRequests = employeeRecords.Sum(
                    r => r.CompletedRequests);

                int pendingRequests = Math.Max(
                    0,
                    totalRequests - completedRequests);

                int reworkCount = employeeRecords.Sum(
                    r => r.ReworkCount);

                decimal workingHours = employeeRecords.Sum(
                    r => r.WorkingHours);

                decimal productiveHours = employeeRecords.Sum(
                    r => r.ProductiveHours);

                decimal downtimeHours = employeeRecords.Sum(
                    r => r.DowntimeHours);

                // Availability.
                decimal availability = workingHours > 0
                    ? (workingHours - downtimeHours)
                        / workingHours * 100
                    : 0m;

                // Productivity.
                decimal productivity = workingHours > 0
                    ? productiveHours / workingHours * 100
                    : 0m;

                // Performance.
                decimal performance = targetRequests > 0
                    ? Math.Min(
                        100m,
                        (decimal)completedRequests /
                        targetRequests * 100)
                    : 0m;

                // Quality.
                decimal quality = completedRequests > 0
                    ? Math.Max(
                        0m,
                        (decimal)(completedRequests - reworkCount)
                        / completedRequests * 100)
                    : 0m;

                // OEE-inspired Service Efficiency.
                decimal serviceEfficiency =
                    availability *
                    performance *
                    quality / 10000m;

                // Average customer satisfaction.
                decimal customerSatisfaction =
                    employeeRecords.Average(
                        r => r.CustomerSatisfaction);

                performanceList.Add(
                    new EmployeePerformanceComparisonViewModel
                    {
                        EmployeeUserId = employee.Id,
                        EmployeeName = employee.FullName,
                        EmployeeId = employee.EmployeeId,
                        Department = employee.Department,

                        TotalRecords = totalRecords,
                        TotalRequests = totalRequests,
                        TargetRequests = targetRequests,
                        CompletedRequests = completedRequests,
                        PendingRequests = pendingRequests,
                        ReworkCount = reworkCount,

                        WorkingHours =
                            Math.Round(workingHours, 2),

                        ProductiveHours =
                            Math.Round(productiveHours, 2),

                        DowntimeHours =
                            Math.Round(downtimeHours, 2),

                        Availability =
                            Math.Round(availability, 2),

                        Productivity =
                            Math.Round(productivity, 2),

                        Performance =
                            Math.Round(performance, 2),

                        Quality =
                            Math.Round(quality, 2),

                        ServiceEfficiency =
                            Math.Round(serviceEfficiency, 2),

                        CustomerSatisfaction =
                            Math.Round(customerSatisfaction, 2)
                    });
            }

            // Rank employees by service efficiency.
            performanceList = performanceList
                .OrderByDescending(
                    e => e.ServiceEfficiency)
                .ThenByDescending(
                    e => e.CustomerSatisfaction)
                .ThenByDescending(
                    e => e.CompletedRequests)
                .ToList();

            // Assign ranks only to comparison roles.
            if (!User.IsInRole("User"))
            {
                for (int i = 0; i < performanceList.Count; i++)
                {
                    performanceList[i].Rank = i + 1;
                }
            }

            // Dashboard summary values.
            ViewBag.EmployeeCount =
                performanceList.Count;

            ViewBag.AverageEfficiency =
                performanceList.Count > 0
                ? Math.Round(
                    performanceList.Average(
                        e => e.ServiceEfficiency), 2)
                : 0m;

            ViewBag.TopPerformer =
                performanceList.FirstOrDefault()?.EmployeeName
                ?? "No Data";

            ViewBag.IsPersonalView =
                User.IsInRole("User");

            ViewBag.FromDate =
                fromDate?.ToString("yyyy-MM-dd");

            ViewBag.ToDate =
                toDate?.ToString("yyyy-MM-dd");

            return View(performanceList);
        }
    }
}
