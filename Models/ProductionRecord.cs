
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HyundaiPerformanceMonitoring.Models
{
    public class ProductionRecord
    {
        public int Id { get; set; }

        // Employee relationship
        [Required]
        public string EmployeeUserId { get; set; } = string.Empty;

        [ForeignKey(nameof(EmployeeUserId))]
        public ApplicationUser? Employee { get; set; }

        // Service information
        [Required]
        public DateTime ServiceDate { get; set; } = DateTime.Today;

        // Working time
        [Column(TypeName = "decimal(5,2)")]
        [Range(0.01, 24)]
        public decimal WorkingHours { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 24)]
        public decimal ProductiveHours { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 24)]
        public decimal DowntimeHours { get; set; }

        // Customer requests
        [Range(1, int.MaxValue)]
        public int TargetRequests { get; set; }

        [Range(0, int.MaxValue)]
        public int TotalRequests { get; set; }

        [Range(0, int.MaxValue)]
        public int CompletedRequests { get; set; }

        [Range(0, int.MaxValue)]
        public int ReworkCount { get; set; }

        // Customer satisfaction (1 to 5)
        [Column(TypeName = "decimal(5,2)")]
        [Range(1, 5)]
        public decimal CustomerSatisfaction { get; set; }

        // Calculated values

        [NotMapped]
        public int PendingRequests =>
            Math.Max(0, TotalRequests - CompletedRequests);

        [NotMapped]
        public decimal Availability =>
            WorkingHours > 0
            ? (WorkingHours - DowntimeHours) / WorkingHours * 100
            : 0;

        [NotMapped]
        public decimal Productivity =>
            WorkingHours > 0
            ? ProductiveHours / WorkingHours * 100
            : 0;

        [NotMapped]
        public decimal Performance =>
            TargetRequests > 0
            ? Math.Min(100, (decimal)CompletedRequests / TargetRequests * 100)
            : 0;

        [NotMapped]
        public decimal Quality =>
            CompletedRequests > 0
            ? (decimal)(CompletedRequests - ReworkCount)
                / CompletedRequests * 100
            : 0;

        [NotMapped]
        public decimal OEE =>
            Availability * Performance * Quality / 10000;

        [NotMapped]
        public decimal OperationalLossHours =>
            Math.Max(0, WorkingHours - ProductiveHours);
    }
}
