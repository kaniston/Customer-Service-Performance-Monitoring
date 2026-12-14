using System;
using System.Collections.Generic;

namespace HyundaiPerformanceMonitoring.Models
{
    // Strongly typed dashboard data. Every value is derived from
    // ProductionRecords after the current user's access rules are applied.
    public class DashboardViewModel
    {
        public string Role { get; set; } = string.Empty;

        public string FromDate { get; set; } = string.Empty;

        public string ToDate { get; set; } = string.Empty;

        public string ActiveRange { get; set; } = "all";

        public string SelectedEmployeeUserId { get; set; } = string.Empty;

        public string FilterError { get; set; } = string.Empty;

        public bool HasDateFilter { get; set; }

        public List<DashboardEmployeeOption> EmployeeOptions { get; set; }
            = new();

        public List<DashboardRecentRecord> RecentRecords { get; set; }
            = new();

        public DashboardKpiSummary Kpis { get; set; } = new();

        public DashboardChartData Charts { get; set; } = new();
    }

    public class DashboardEmployeeOption
    {
        public string UserId { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string EmployeeId { get; set; } = string.Empty;

        public string Department { get; set; } = string.Empty;

        public string DisplayName =>
            string.IsNullOrWhiteSpace(Department)
                ? $"{EmployeeName} ({EmployeeId})"
                : $"{EmployeeName} ({EmployeeId}) - {Department}";
    }

    public class DashboardKpiSummary
    {
        public int TotalRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int PendingRequests { get; set; }

        public decimal AverageServiceEfficiency { get; set; }

        public decimal TotalProductiveHours { get; set; }

        public decimal TotalDowntimeHours { get; set; }
    }

    public class DashboardRecentRecord
    {
        public DateTime ServiceDate { get; set; }

        public int TotalRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int PendingRequests { get; set; }

        public decimal ServiceEfficiency { get; set; }
    }

    // Values consumed by Chart.js. They are calculated on the server
    // from the same filtered records used by the KPI cards and table.
    public class DashboardChartData
    {
        public List<string> RequestStatusLabels { get; set; } = new();

        public List<int> RequestStatusValues { get; set; } = new();

        public List<string> OperationalLabels { get; set; } = new();

        public List<decimal> OperationalValues { get; set; } = new();
    }
}
