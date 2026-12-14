
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ClosedXML.Excel;
using HyundaiPerformanceMonitoring.Data;
using HyundaiPerformanceMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HyundaiPerformanceMonitoring.Controllers
{
    [Authorize(Roles = "Admin,Supervisor,User")]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get service records authorized for the current user.
        private async Task<IQueryable<ProductionRecord>>
            GetAuthorizedRecordsAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException();
            }

            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser == null || !currentUser.IsActive)
            {
                throw new UnauthorizedAccessException();
            }

            var query = _context.ProductionRecords
                .Include(r => r.Employee)
                .AsNoTracking()
                .AsQueryable();

            if (User.IsInRole("Admin"))
            {
                // Admin can access all service records.
            }
            else if (User.IsInRole("Supervisor"))
            {
                if (!string.IsNullOrWhiteSpace(
                    currentUser.Department))
                {
                    query = query.Where(r =>
                        r.Employee != null &&
                        r.Employee.Department ==
                        currentUser.Department);
                }
                else
                {
                    query = query.Where(r =>
                        r.EmployeeUserId == userId);
                }
            }
            else if (User.IsInRole("User"))
            {
                query = query.Where(r =>
                    r.EmployeeUserId == userId);
            }
            else
            {
                throw new UnauthorizedAccessException();
            }

            return query;
        }

        // Validate report month and year.
        private bool IsValidPeriod(int month, int year)
        {
            return month >= 1 &&
                   month <= 12 &&
                   year >= 2000 &&
                   year <= 2100;
        }

        // MONTHLY REPORT PAGE
        [HttpGet]
        public async Task<IActionResult> Index(
            int? month,
            int? year)
        {
            try
            {
                int selectedMonth =
                    month ?? DateTime.Today.Month;

                int selectedYear =
                    year ?? DateTime.Today.Year;

                if (!IsValidPeriod(
                    selectedMonth,
                    selectedYear))
                {
                    return BadRequest(
                        "Invalid report month or year.");
                }

                var recordsQuery =
                    await GetAuthorizedRecordsAsync();

                var startDate = new DateTime(
                    selectedYear,
                    selectedMonth,
                    1);

                var endDate = startDate.AddMonths(1);

                var records = await recordsQuery
                    .Where(r =>
                        r.ServiceDate >= startDate &&
                        r.ServiceDate < endDate)
                    .OrderByDescending(r => r.ServiceDate)
                    .ToListAsync();

                // Monthly report information.
                ViewBag.SelectedMonth = selectedMonth;
                ViewBag.SelectedYear = selectedYear;
                ViewBag.MonthName =
                    startDate.ToString("MMMM yyyy");

                ViewBag.TotalRecords = records.Count;

                ViewBag.TotalRequests =
                    records.Sum(r => r.TotalRequests);

                ViewBag.CompletedRequests =
                    records.Sum(r => r.CompletedRequests);

                ViewBag.PendingRequests =
                    records.Sum(r => r.PendingRequests);

                ViewBag.AverageOEE = records.Count > 0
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

                ViewBag.AverageSatisfaction =
                    records.Count > 0
                    ? records.Average(
                        r => r.CustomerSatisfaction)
                    : 0m;

                // Employee-wise performance.
                var employeePerformance = records
                    .Where(r => r.Employee != null)
                    .GroupBy(r => new
                    {
                        r.EmployeeUserId,
                        r.Employee!.FullName,
                        r.Employee.EmployeeId,
                        r.Employee.Department
                    })
                    .Select(group => new
                    {
                        EmployeeName = group.Key.FullName,
                        EmployeeId = group.Key.EmployeeId,
                        Department = group.Key.Department,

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
                    .OrderByDescending(e => e.AverageOEE)
                    .ToList();

                ViewBag.EmployeePerformance =
                    employeePerformance;

                return View(records);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // EXPORT MONTHLY REPORT TO EXCEL
        [HttpGet]
        public async Task<IActionResult> ExportExcel(
            int? month,
            int? year)
        {
            try
            {
                int selectedMonth =
                    month ?? DateTime.Today.Month;

                int selectedYear =
                    year ?? DateTime.Today.Year;

                if (!IsValidPeriod(
                    selectedMonth,
                    selectedYear))
                {
                    return BadRequest(
                        "Invalid report month or year.");
                }

                var recordsQuery =
                    await GetAuthorizedRecordsAsync();

                var startDate = new DateTime(
                    selectedYear,
                    selectedMonth,
                    1);

                var endDate = startDate.AddMonths(1);

                var records = await recordsQuery
                    .Where(r =>
                        r.ServiceDate >= startDate &&
                        r.ServiceDate < endDate)
                    .OrderBy(r => r.ServiceDate)
                    .ToListAsync();

                using var workbook = new XLWorkbook();

                // WORKSHEET 1: MONTHLY SUMMARY
                var summary =
                    workbook.Worksheets.Add(
                        "Monthly Summary");

                summary.Cell("A1").Value =
                    "CUSTOMER SERVICE PERFORMANCE";

                summary.Cell("A2").Value =
                    "MONTHLY PERFORMANCE REPORT";

                summary.Cell("A3").Value =
                    startDate.ToString("MMMM yyyy");

                summary.Range("A1:B1").Merge();
                summary.Range("A2:B2").Merge();
                summary.Range("A3:B3").Merge();

                summary.Cell("A5").Value =
                    "Performance Metric";

                summary.Cell("B5").Value = "Value";

                int totalRequests =
                    records.Sum(r => r.TotalRequests);

                int completedRequests =
                    records.Sum(r => r.CompletedRequests);

                int pendingRequests =
                    records.Sum(r => r.PendingRequests);

                decimal averageOEE = records.Count > 0
                    ? records.Average(r => r.OEE)
                    : 0m;

                decimal averageAvailability =
                    records.Count > 0
                    ? records.Average(r => r.Availability)
                    : 0m;

                decimal averageProductivity =
                    records.Count > 0
                    ? records.Average(r => r.Productivity)
                    : 0m;

                decimal averageQuality =
                    records.Count > 0
                    ? records.Average(r => r.Quality)
                    : 0m;

                decimal averageSatisfaction =
                    records.Count > 0
                    ? records.Average(
                        r => r.CustomerSatisfaction)
                    : 0m;

                var metrics =
                    new (string Name, decimal Value)[]
                {
                    ("Total Service Records", records.Count),
                    ("Total Requests", totalRequests),
                    ("Completed Requests", completedRequests),
                    ("Pending Requests", pendingRequests),
                    ("Average Efficiency (%)", averageOEE),
                    ("Average Availability (%)", averageAvailability),
                    ("Average Productivity (%)", averageProductivity),
                    ("Average Quality (%)", averageQuality),
                    ("Customer Satisfaction (/5)", averageSatisfaction)
                };

                int row = 6;

                foreach (var metric in metrics)
                {
                    summary.Cell(row, 1).Value =
                        metric.Name;

                    summary.Cell(row, 2).Value =
                        metric.Value;

                    row++;
                }

                // Summary formatting.
                summary.Range("A1:B3")
                    .Style.Font.Bold = true;

                summary.Range("A1:B3")
                    .Style.Font.FontSize = 15;

                summary.Range("A5:B5")
                    .Style.Font.Bold = true;

                summary.Range("A5:B5")
                    .Style.Fill.BackgroundColor =
                        XLColor.LightBlue;

                summary.Range("A5:B14")
                    .Style.Border.OutsideBorder =
                        XLBorderStyleValues.Thin;

                summary.Columns().AdjustToContents();

                // WORKSHEET 2: SERVICE RECORDS
                var details =
                    workbook.Worksheets.Add(
                        "Service Records");

                string[] headers =
                {
                    "Service Date",
                    "Employee Name",
                    "Employee ID",
                    "Department",
                    "Working Hours",
                    "Productive Hours",
                    "Downtime Hours",
                    "Total Requests",
                    "Completed Requests",
                    "Pending Requests",
                    "Rework Count",
                    "Efficiency (%)",
                    "Customer Satisfaction"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    details.Cell(1, i + 1).Value =
                        headers[i];
                }

                details.Range(
                    1, 1, 1, headers.Length)
                    .Style.Font.Bold = true;

                details.Range(
                    1, 1, 1, headers.Length)
                    .Style.Fill.BackgroundColor =
                        XLColor.LightBlue;

                int detailRow = 2;

                foreach (var record in records)
                {
                    details.Cell(detailRow, 1).Value =
                        record.ServiceDate;

                    details.Cell(detailRow, 2).Value =
                        record.Employee?.FullName ?? "Unknown";

                    details.Cell(detailRow, 3).Value =
                        record.Employee?.EmployeeId ?? "";

                    details.Cell(detailRow, 4).Value =
                        record.Employee?.Department ?? "";

                    details.Cell(detailRow, 5).Value =
                        (double)record.WorkingHours;

                    details.Cell(detailRow, 6).Value =
                        (double)record.ProductiveHours;

                    details.Cell(detailRow, 7).Value =
                        (double)record.DowntimeHours;

                    details.Cell(detailRow, 8).Value =
                        record.TotalRequests;

                    details.Cell(detailRow, 9).Value =
                        record.CompletedRequests;

                    details.Cell(detailRow, 10).Value =
                        record.PendingRequests;

                    details.Cell(detailRow, 11).Value =
                        record.ReworkCount;

                    details.Cell(detailRow, 12).Value =
                        (double)record.OEE;

                    details.Cell(detailRow, 13).Value =
                        (double)record.CustomerSatisfaction;

                    detailRow++;
                }

                // Excel formatting.
                details.Column(1).Style.DateFormat.Format =
                    "dd-MMM-yyyy";

                details.RangeUsed()?.SetAutoFilter();

                details.SheetView.FreezeRows(1);

                details.Columns().AdjustToContents();

                // Generate downloadable Excel file.
                using var stream = new MemoryStream();

                workbook.SaveAs(stream);

                string fileName =
                    $"CustomerService_Monthly_Report_{selectedYear}_{selectedMonth:00}.xlsx";

                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}
