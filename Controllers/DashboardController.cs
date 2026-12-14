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
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction(nameof(Admin));
            }

            if (User.IsInRole("Supervisor"))
            {
                return RedirectToAction(nameof(Supervisor));
            }

            if (User.IsInRole("User"))
            {
                return RedirectToAction(nameof(Employee));
            }

            return Forbid();
        }

        // ADMIN DASHBOARD
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Admin(
            DateTime? fromDate,
            DateTime? toDate,
            string? employeeUserId,
            string? range)
        {
            return await LoadDashboardAsync(
                "Administrator",
                fromDate,
                toDate,
                employeeUserId,
                range);
        }

        // SUPERVISOR DASHBOARD
        [HttpGet]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> Supervisor(
            DateTime? fromDate,
            DateTime? toDate,
            string? employeeUserId,
            string? range)
        {
            return await LoadDashboardAsync(
                "Supervisor",
                fromDate,
                toDate,
                employeeUserId,
                range);
        }

        // EMPLOYEE DASHBOARD
        [HttpGet]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> Employee(
            DateTime? fromDate,
            DateTime? toDate,
            string? employeeUserId,
            string? range)
        {
            return await LoadDashboardAsync(
                "Employee",
                fromDate,
                toDate,
                employeeUserId,
                range);
        }

        private async Task<IActionResult> LoadDashboardAsync(
            string role,
            DateTime? fromDate,
            DateTime? toDate,
            string? employeeUserId,
            string? range)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Forbid();
            }

            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
            {
                return Forbid();
            }

            // ==========================================
            // ROLE-BASED DATA ACCESS
            // ==========================================

            var employeeQuery = _context.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .AsQueryable();

            var recordQuery = _context.ProductionRecords
                .AsNoTracking()
                .Where(r => r.Employee != null && r.Employee.IsActive)
                .AsQueryable();

            if (role == "Administrator")
            {
                // Administrators can see all active employees and records.
            }
            else if (role == "Supervisor")
            {
                if (!string.IsNullOrWhiteSpace(currentUser.Department))
                {
                    employeeQuery = employeeQuery.Where(
                        u => u.Department == currentUser.Department);

                    recordQuery = recordQuery.Where(
                        r => r.Employee != null &&
                             r.Employee.Department == currentUser.Department);
                }
                else
                {
                    employeeQuery = employeeQuery.Where(u => u.Id == userId);

                    recordQuery = recordQuery.Where(
                        r => r.EmployeeUserId == userId);
                }
            }
            else if (role == "Employee")
            {
                employeeQuery = employeeQuery.Where(u => u.Id == userId);

                recordQuery = recordQuery.Where(
                    r => r.EmployeeUserId == userId);
            }
            else
            {
                return Forbid();
            }

            var authorizedEmployees = await employeeQuery
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // ==========================================
            // EMPLOYEE FILTER
            // ==========================================

            string? selectedEmployeeUserId = null;
            string filterError = string.Empty;

            if (role == "Employee")
            {
                // An employee can never widen access through a query string.
                selectedEmployeeUserId = userId;
            }
            else if (!string.IsNullOrWhiteSpace(employeeUserId))
            {
                if (authorizedEmployees.Any(u => u.Id == employeeUserId))
                {
                    selectedEmployeeUserId = employeeUserId;
                }
                else
                {
                    filterError =
                        "The selected employee is not available within your access scope.";
                }
            }

            if (selectedEmployeeUserId != null)
            {
                recordQuery = recordQuery.Where(
                    r => r.EmployeeUserId == selectedEmployeeUserId);
            }

            // ==========================================
            // DATE FILTER + QUICK RANGES
            // ==========================================

            var (effectiveFrom, effectiveTo, activeRange) =
                ResolveDateRange(range, fromDate, toDate);

            bool invalidDateRange =
                effectiveFrom.HasValue &&
                effectiveTo.HasValue &&
                effectiveFrom.Value.Date > effectiveTo.Value.Date;

            if (invalidDateRange)
            {
                filterError = "From Date cannot be later than To Date.";

                // Never display unfiltered data for an invalid range.
                recordQuery = recordQuery.Where(r => false);
            }
            else
            {
                if (effectiveFrom.HasValue)
                {
                    var startDate = effectiveFrom.Value.Date;

                    recordQuery = recordQuery.Where(
                        r => r.ServiceDate >= startDate);
                }

                if (effectiveTo.HasValue)
                {
                    var endDate = effectiveTo.Value.Date;

                    if (endDate == DateTime.MaxValue.Date)
                    {
                        recordQuery = recordQuery.Where(
                            r => r.ServiceDate <= endDate);
                    }
                    else
                    {
                        var endDateExclusive = endDate.AddDays(1);

                        recordQuery = recordQuery.Where(
                            r => r.ServiceDate < endDateExclusive);
                    }
                }
            }

            var records = await recordQuery
                .OrderByDescending(r => r.ServiceDate)
                .ThenByDescending(r => r.Id)
                .ToListAsync();

            // ==========================================
            // KPIs
            // ==========================================

            int totalRequests = records.Sum(r => r.TotalRequests);
            int completedRequests = records.Sum(r => r.CompletedRequests);
            int pendingRequests = records.Sum(r => r.PendingRequests);

            decimal productiveHours = Math.Round(
                records.Sum(r => r.ProductiveHours), 2);

            decimal downtimeHours = Math.Round(
                records.Sum(r => r.DowntimeHours), 2);

            // Each employee contributes exactly one efficiency value.
            var employeeEfficiencies = records
                .GroupBy(r => r.EmployeeUserId)
                .Select(group => Math.Round(
                    CalculateServiceEfficiency(
                        group.Sum(r => r.WorkingHours),
                        group.Sum(r => r.DowntimeHours),
                        group.Sum(r => r.TargetRequests),
                        group.Sum(r => r.CompletedRequests),
                        group.Sum(r => r.ReworkCount)),
                    2))
                .ToList();

            decimal averageServiceEfficiency =
                employeeEfficiencies.Count > 0
                    ? Math.Round(employeeEfficiencies.Average(), 2)
                    : 0m;

            var model = new DashboardViewModel
            {
                Role = role,
                FromDate = effectiveFrom?.ToString("yyyy-MM-dd")
                    ?? string.Empty,
                ToDate = effectiveTo?.ToString("yyyy-MM-dd")
                    ?? string.Empty,
                ActiveRange = activeRange,
                FilterError = filterError,
                HasDateFilter = effectiveFrom.HasValue || effectiveTo.HasValue,
                SelectedEmployeeUserId =
                    selectedEmployeeUserId ?? string.Empty,
                EmployeeOptions = authorizedEmployees
                    .Select(u => new DashboardEmployeeOption
                    {
                        UserId = u.Id,
                        EmployeeName = u.FullName,
                        EmployeeId = u.EmployeeId,
                        Department = u.Department ?? string.Empty
                    })
                    .ToList(),
                Kpis = new DashboardKpiSummary
                {
                    TotalRequests = totalRequests,
                    CompletedRequests = completedRequests,
                    PendingRequests = pendingRequests,
                    AverageServiceEfficiency = averageServiceEfficiency,
                    TotalProductiveHours = productiveHours,
                    TotalDowntimeHours = downtimeHours
                },
                RecentRecords = records
                    .Take(10)
                    .Select(r => new DashboardRecentRecord
                    {
                        ServiceDate = r.ServiceDate,
                        TotalRequests = r.TotalRequests,
                        CompletedRequests = r.CompletedRequests,
                        PendingRequests = r.PendingRequests,
                        ServiceEfficiency = Math.Round(
                            CalculateServiceEfficiency(
                                r.WorkingHours,
                                r.DowntimeHours,
                                r.TargetRequests,
                                r.CompletedRequests,
                                r.ReworkCount),
                            2)
                    })
                    .ToList(),
                Charts = new DashboardChartData
                {
                    // The data model supports exactly two request states:
                    // completed and pending. No separate status exists.
                    RequestStatusLabels = new List<string>
                    {
                        "Completed",
                        "Pending"
                    },
                    RequestStatusValues = new List<int>
                    {
                        completedRequests,
                        pendingRequests
                    },
                    OperationalLabels = new List<string>
                    {
                        "Productive Hours",
                        "Downtime Hours"
                    },
                    OperationalValues = new List<decimal>
                    {
                        productiveHours,
                        downtimeHours
                    }
                }
            };

            return View("Index", model);
        }

        // ==========================================
        // DATE RANGE HELPERS
        // ==========================================

        private static (
            DateTime? From,
            DateTime? To,
            string ActiveRange) ResolveDateRange(
                string? range,
                DateTime? fromDate,
                DateTime? toDate)
        {
            string normalized = (range ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            DateTime today = DateTime.Today;

            switch (normalized)
            {
                case "today":
                    return (today, today, "today");

                case "week":
                    // Monday through today.
                    int daysSinceMonday =
                        ((int)today.DayOfWeek + 6) % 7;

                    return (
                        today.AddDays(-daysSinceMonday),
                        today,
                        "week");

                case "month":
                    return (
                        new DateTime(today.Year, today.Month, 1),
                        today,
                        "month");

                default:
                    bool hasDate = fromDate.HasValue || toDate.HasValue;

                    return (
                        fromDate,
                        toDate,
                        hasDate ? "custom" : "all");
            }
        }

        private static decimal CalculateServiceEfficiency(
            decimal workingHours,
            decimal downtimeHours,
            int targetRequests,
            int completedRequests,
            int reworkCount)
        {
            decimal availability = workingHours > 0
                ? (workingHours - downtimeHours) /
                  workingHours * 100m
                : 0m;

            decimal performance = targetRequests > 0
                ? Math.Min(
                    100m,
                    (decimal)completedRequests /
                    targetRequests * 100m)
                : 0m;

            decimal quality = completedRequests > 0
                ? Math.Max(
                    0m,
                    (decimal)(completedRequests - reworkCount) /
                    completedRequests * 100m)
                : 0m;

            return availability * performance * quality / 10000m;
        }
    }
}
