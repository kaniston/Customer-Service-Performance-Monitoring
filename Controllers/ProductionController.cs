
using System.Security.Claims;
using HyundaiPerformanceMonitoring.Data;
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HyundaiPerformanceMonitoring.Controllers
{
    [Authorize]
    public class ProductionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // SERVICE RECORD LIST
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var currentUser = await GetCurrentUserAsync();

            if (currentUser == null)
                return Forbid();

            var userId = currentUser.Id;

            var recordsQuery = _context.ProductionRecords
                .Include(r => r.Employee)
                .AsQueryable();

            // ROLE-BASED ACCESS
            if (User.IsInRole("Admin"))
            {
                // Admin can view all records.
            }
            else if (User.IsInRole("Supervisor"))
            {
                if (!string.IsNullOrWhiteSpace(currentUser.Department))
                {
                    recordsQuery = recordsQuery.Where(r =>
                        r.Employee != null &&
                        r.Employee.Department == currentUser.Department);
                }
                else
                {
                    recordsQuery = recordsQuery.Where(r =>
                        r.EmployeeUserId == userId);
                }
            }
            else if (User.IsInRole("User"))
            {
                recordsQuery = recordsQuery.Where(r =>
                    r.EmployeeUserId == userId);
            }
            else
            {
                return Forbid();
            }

            // DATE FILTER VALIDATION
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            bool validDateRange = true;

            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                ViewBag.FilterError =
                    "From Date cannot be later than To Date.";

                validDateRange = false;
            }

            // APPLY DATE FILTERS
            if (validDateRange)
            {
                if (fromDate.HasValue)
                {
                    var startDate = fromDate.Value.Date;

                    recordsQuery = recordsQuery.Where(r =>
                        r.ServiceDate >= startDate);
                }

                if (toDate.HasValue)
                {
                    var endDate = toDate.Value.Date;

                    if (endDate == DateTime.MaxValue.Date)
                    {
                        recordsQuery = recordsQuery.Where(r =>
                            r.ServiceDate <= endDate);
                    }
                    else
                    {
                        var endDateExclusive = endDate.AddDays(1);

                        recordsQuery = recordsQuery.Where(r =>
                            r.ServiceDate < endDateExclusive);
                    }
                }
            }
            else
            {
                // An invalid date range must not display unfiltered records.
                recordsQuery = recordsQuery.Where(r => false);
            }

            var records = await recordsQuery
                .AsNoTracking()
                .OrderByDescending(r => r.ServiceDate)
                .ToListAsync();

            // KPI CALCULATIONS
            ViewBag.TotalRecords = records.Count;

            ViewBag.AverageOEE = records.Count > 0
                ? records.Average(r => r.OEE)
                : 0m;

            ViewBag.TotalRequests =
                records.Sum(r => r.TotalRequests);

            ViewBag.CompletedRequests =
                records.Sum(r => r.CompletedRequests);

            ViewBag.PendingRequests =
                records.Sum(r => r.PendingRequests);

            ViewBag.AverageSatisfaction = records.Count > 0
                ? records.Average(r => r.CustomerSatisfaction)
                : 0m;

            return View(records);
        }

        // ==========================================
        // LOAD AUTHORIZED EMPLOYEES
        // ==========================================

        private async Task LoadEmployees()
        {
            var currentUser = await GetCurrentUserAsync();

            if (currentUser == null)
            {
                ViewBag.Employees = new SelectList(
                    new List<ApplicationUser>(),
                    "Id",
                    "FullName");

                return;
            }

            var employeesQuery = _context.Users
                .Where(u => u.IsActive)
                .AsQueryable();

            if (User.IsInRole("Supervisor"))
            {
                if (!string.IsNullOrWhiteSpace(currentUser.Department))
                {
                    employeesQuery = employeesQuery.Where(u =>
                        u.Department == currentUser.Department);
                }
                else
                {
                    employeesQuery = employeesQuery.Where(u =>
                        u.Id == currentUser.Id);
                }
            }

            var employees = await employeesQuery
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewBag.Employees = new SelectList(
                employees,
                "Id",
                "FullName");
        }

        // ==========================================
        // CREATE SERVICE RECORD - GET
        // ==========================================

        [Authorize(Roles = "Admin,Supervisor")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var currentUser = await GetCurrentUserAsync();

            if (currentUser == null)
                return Forbid();

            await LoadEmployees();

            return View(new ProductionRecord());
        }

        // ==========================================
        // CREATE SERVICE RECORD - POST
        // ==========================================

        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(
                "EmployeeUserId," +
                "ServiceDate," +
                "WorkingHours," +
                "ProductiveHours," +
                "DowntimeHours," +
                "TargetRequests," +
                "TotalRequests," +
                "CompletedRequests," +
                "ReworkCount," +
                "CustomerSatisfaction")]
            ProductionRecord record)
        {
            var currentUser = await GetCurrentUserAsync();

            if (currentUser == null)
                return Forbid();

            // Do not accept navigation data from the browser.
            record.Employee = null;

            // VERIFY SELECTED EMPLOYEE
            var employeeQuery = _context.Users
                .Where(u =>
                    u.Id == record.EmployeeUserId &&
                    u.IsActive);

            if (User.IsInRole("Supervisor"))
            {
                if (!string.IsNullOrWhiteSpace(currentUser.Department))
                {
                    employeeQuery = employeeQuery.Where(u =>
                        u.Department == currentUser.Department);
                }
                else
                {
                    employeeQuery = employeeQuery.Where(u =>
                        u.Id == currentUser.Id);
                }
            }
            else if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var employee = await employeeQuery
                .FirstOrDefaultAsync();

            if (employee == null)
            {
                ModelState.AddModelError(
                    nameof(record.EmployeeUserId),
                    "Select an active employee within your authorized department.");
            }

            // VERIFY WORKING HOURS
            if (record.DowntimeHours > record.WorkingHours)
            {
                ModelState.AddModelError(
                    nameof(record.DowntimeHours),
                    "Downtime cannot exceed working hours.");
            }

            if (record.ProductiveHours > record.WorkingHours)
            {
                ModelState.AddModelError(
                    nameof(record.ProductiveHours),
                    "Productive hours cannot exceed working hours.");
            }

            if (record.ProductiveHours + record.DowntimeHours >
                record.WorkingHours)
            {
                ModelState.AddModelError(
                    nameof(record.ProductiveHours),
                    "Productive hours and downtime cannot exceed working hours combined.");
            }

            // VERIFY REQUEST COUNTS
            if (record.CompletedRequests > record.TotalRequests)
            {
                ModelState.AddModelError(
                    nameof(record.CompletedRequests),
                    "Completed requests cannot exceed total requests.");
            }

            if (record.ReworkCount > record.CompletedRequests)
            {
                ModelState.AddModelError(
                    nameof(record.ReworkCount),
                    "Rework count cannot exceed completed requests.");
            }

            // STOP INVALID DATA FROM ENTERING DATABASE
            if (!ModelState.IsValid)
            {
                await LoadEmployees();

                return View(record);
            }

            // SAVE VERIFIED RECORD
            _context.ProductionRecords.Add(record);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Customer service performance record saved successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // CURRENT USER VALIDATION
        // ==========================================

        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
                return null;

            return currentUser;
        }
    }
}
