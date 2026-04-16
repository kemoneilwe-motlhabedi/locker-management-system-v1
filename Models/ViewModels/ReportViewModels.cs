using System;
using System.Collections.Generic;

namespace AmandlaLockerSystem.Models.ViewModels
{
    // --- Report ViewModels ---

    public class LockerUtilizationReportViewModel
    {
        public int Total { get; set; }
        public int Assigned { get; set; }
        public int Available { get; set; }
        public int Maintenance { get; set; }
        public double UtilizationRate { get; set; } // 0.0 to 1.0
    }

    public class GradeDistributionItem
    {
        public int Grade { get; set; }
        public int Count { get; set; }
    }

    public class GradeDistributionReportViewModel : List<GradeDistributionItem>
    {
        // Inherits from List<GradeDistributionItem>
    }

    public class WaitingListAnalysisItem
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }

    public class WaitingListAnalysisReportViewModel : List<WaitingListAnalysisItem>
    {
        // Inherits from List<WaitingListAnalysisItem>
    }

    public class PaymentTrackingItem
    {
        public string Status { get; set; } // "confirmed", "pending", "rejected"
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class PaymentTrackingReportViewModel : List<PaymentTrackingItem>
    {
        // Inherits from List<PaymentTrackingItem>
    }

    // --- Request ViewModel for PDF Generation ---

    public class ReportRequestViewModel
    {
        public string ReportTitle { get; set; }
        public string HtmlContent { get; set; }
    }
}
