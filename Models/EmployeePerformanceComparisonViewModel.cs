
namespace HyundaiPerformanceMonitoring.Models
{
    public class EmployeePerformanceComparisonViewModel
    {
        public int Rank { get; set; }

        public string EmployeeUserId { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string EmployeeId { get; set; } = string.Empty;

        public string Department { get; set; } = string.Empty;

        public int TotalRecords { get; set; }

        public int TotalRequests { get; set; }

        public int TargetRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int PendingRequests { get; set; }

        public int ReworkCount { get; set; }

        public decimal WorkingHours { get; set; }

        public decimal ProductiveHours { get; set; }

        public decimal DowntimeHours { get; set; }

        public decimal Availability { get; set; }

        public decimal Productivity { get; set; }

        public decimal Performance { get; set; }

        public decimal Quality { get; set; }

        public decimal ServiceEfficiency { get; set; }

        public decimal CustomerSatisfaction { get; set; }
    }
}
