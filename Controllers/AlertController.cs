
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
    public class AlertController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AlertController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate)
        {
            // Get the logged-in employee ID.
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Forbid();
            }

            // Verify that the employee exists and is active.
            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
            {
                return Forbid();
            }

            // Prepare the authorized service records query.
            var recordsQuery = _context.ProductionRecords
                .Include(r => r.Employee)
                .AsNoTracking()
                .AsQueryable();

            // Apply role-based access restrictions.
            if (User.IsInRole("Admin"))
            {
                // Admin can view all employee alerts.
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
                // Employee sees only personal records.
                recordsQuery = recordsQuery.Where(
                    r => r.EmployeeUserId == userId);
            }
            else
            {
                return Forbid();
            }

            // Validate date filters.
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

                ViewBag.AlertCount = 0;
                ViewBag.CriticalCount = 0;
                ViewBag.WarningCount = 0;

                return View(
                    new List<PerformanceAlertViewModel>());
            }

            // Apply starting date.
            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                recordsQuery = recordsQuery.Where(
                    r => r.ServiceDate >= startDate);
            }

            // Apply ending date.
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

            // Generate performance alerts.
            var alerts =
                new List<PerformanceAlertViewModel>();

            foreach (var record in records)
            {
                // 1. AVAILABILITY ALERT
                if (record.Availability < 85)
                {
                    AddAlert(
                        alerts,
                        record,
                        "Low Availability",
                        "Availability is below the target of 85%.",
                        record.Availability,
                        85,
                        record.Availability < 70
                            ? "Critical"
                            : "Warning");
                }

                // 2. PRODUCTIVITY ALERT
                if (record.Productivity < 80)
                {
                    AddAlert(
                        alerts,
                        record,
                        "Low Productivity",
                        "Productivity is below the target of 80%.",
                        record.Productivity,
                        80,
                        record.Productivity < 60
                            ? "Critical"
                            : "Warning");
                }

                // 3. QUALITY ALERT
                if (record.Quality < 90)
                {
                    AddAlert(
                        alerts,
                        record,
                        "Low Quality",
                        "Service quality is below the target of 90%.",
                        record.Quality,
                        90,
                        record.Quality < 75
                            ? "Critical"
                            : "Warning");
                }

                // 4. CUSTOMER SATISFACTION ALERT
                if (record.CustomerSatisfaction < 3.5m)
                {
                    AddAlert(
                        alerts,
                        record,
                        "Low Customer Satisfaction",
                        "Customer satisfaction is below 3.5 out of 5.",
                        record.CustomerSatisfaction,
                        3.5m,
                        record.CustomerSatisfaction < 2.5m
                            ? "Critical"
                            : "Warning");
                }

                // 5. PENDING REQUEST ALERT
                if (record.PendingRequests > 10)
                {
                    AddAlert(
                        alerts,
                        record,
                        "High Pending Requests",
                        "Pending requests exceed the limit of 10.",
                        record.PendingRequests,
                        10,
                        record.PendingRequests > 20
                            ? "Critical"
                            : "Warning");
                }

                // 6. REWORK RATE ALERT
                decimal reworkRate =
                    record.CompletedRequests > 0
                    ? (decimal)record.ReworkCount /
                      record.CompletedRequests * 100
                    : 0m;

                if (reworkRate > 10)
                {
                    AddAlert(
                        alerts,
                        record,
                        "High Rework Rate",
                        "Rework rate exceeds the limit of 10%.",
                        reworkRate,
                        10,
                        reworkRate > 20
                            ? "Critical"
                            : "Warning");
                }
            }

            // Sort critical alerts first, then newest records.
            alerts = alerts
                .OrderByDescending(
                    a => a.Severity == "Critical")
                .ThenByDescending(
                    a => a.ServiceDate)
                .ToList();

            // Calculate alert summary.
            ViewBag.AlertCount = alerts.Count;

            ViewBag.CriticalCount = alerts.Count(
                a => a.Severity == "Critical");

            ViewBag.WarningCount = alerts.Count(
                a => a.Severity == "Warning");

            // Preserve selected date filters.
            ViewBag.FromDate =
                fromDate?.ToString("yyyy-MM-dd");

            ViewBag.ToDate =
                toDate?.ToString("yyyy-MM-dd");

            return View(alerts);
        }

        // Helper method to create an alert.
        private static void AddAlert(
            List<PerformanceAlertViewModel> alerts,
            ProductionRecord record,
            string alertType,
            string message,
            decimal actualValue,
            decimal thresholdValue,
            string severity)
        {
            alerts.Add(
                new PerformanceAlertViewModel
                {
                    RecordId = record.Id,

                    EmployeeName =
                        record.Employee?.FullName
                        ?? "Unknown Employee",

                    EmployeeId =
                        record.Employee?.EmployeeId
                        ?? "N/A",

                    Department =
                        record.Employee?.Department
                        ?? "N/A",

                    ServiceDate = record.ServiceDate,

                    AlertType = alertType,

                    Message = message,

                    Severity = severity,

                    ActualValue =
                        Math.Round(actualValue, 2),

                    ThresholdValue = thresholdValue
                });
        }
    }
}
