
using System;

namespace HyundaiPerformanceMonitoring.Models
{
    public class PerformanceAlertViewModel
    {
        public int RecordId { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        public string EmployeeId { get; set; } = string.Empty;

        public string Department { get; set; } = string.Empty;

        public DateTime ServiceDate { get; set; }

        public string AlertType { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string Severity { get; set; } = string.Empty;

        public decimal ActualValue { get; set; }

        public decimal ThresholdValue { get; set; }
    }
}
