using AmandlaLockerSystem.Models.ViewModels;
using AmandlaLockerSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace AmandlaLockerSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminDashboardService _adminService;
        private readonly PdfGenerationService _pdfService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(AdminDashboardService adminService, PdfGenerationService pdfService, ILogger<AdminController> logger)
        {
            _adminService = adminService;
            _pdfService = pdfService;
            _logger = logger;
        }
        private IActionResult CheckAdminAuth()
    => HttpContext.Session.GetString("UserType") switch
    {
        "admin" => null,
        _ => RedirectToAction("Login", "Home")
    };

        // ===========================
        //        PAGE VIEWS
        // ===========================
        public IActionResult AdminDashboard()
        {
            var authResult = CheckAdminAuth();
            return authResult ?? View();
        }

        // Simplified action methods with expression-bodied members
        public IActionResult ManageLockers() => CheckAdminAuth() ?? View();
        public IActionResult WaitingList() => CheckAdminAuth() ?? View();
        public IActionResult ManageStudents() => CheckAdminAuth() ?? View();
        public IActionResult Reports() => CheckAdminAuth() ?? View();

        // ===========================
        //       DASHBOARD DATA
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var stats = await _adminService.GetDashboardStatsAsync();
                return Ok(new { success = true, stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard stats");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //       LOCKER MANAGEMENT
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetLockers()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var lockers = await _adminService.GetAllLockersAsync();
                return Ok(new { success = true, lockers });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lockers");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public class AddLockerRequest
        {
            public string Location { get; set; }
            public string Size { get; set; }
            public string Status { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> AddLocker([FromBody] AddLockerRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var result = await _adminService.AddLockerAsync(request.Location, request.Size, request.Status);
                return result ?
                    Ok(new { success = true, message = "Locker added successfully" }) :
                    BadRequest(new { success = false, message = "Failed to add locker" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding locker");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public class UpdateLockerRequest
        {
            public int LockerId { get; set; }
            public string? Location { get; set; }
            public string? Size { get; set; }
            public string? Status { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateLocker([FromBody] UpdateLockerRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var result = await _adminService.UpdateLockerAsync(request.LockerId, request.Location, request.Size, request.Status);
                return result ?
                    Ok(new { success = true, message = "Locker updated successfully" }) :
                    BadRequest(new { success = false, message = "Failed to update locker" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating locker");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public class DeleteLockerRequest
        {
            public int LockerId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteLocker([FromBody] DeleteLockerRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var result = await _adminService.DeleteLockerAsync(request.LockerId);
                return result ?
                    Ok(new { success = true, message = "Locker deleted successfully" }) :
                    BadRequest(new { success = false, message = "Failed to delete locker" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting locker");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //        WAITING LIST
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetWaitingList()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var waitingList = await _adminService.GetWaitingListAsync();
                return Ok(new { success = true, waiting_list = waitingList });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting waiting list");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //        STUDENT DATA
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetStudents()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var students = await _adminService.GetAllStudentsAsync();
                return Ok(new { success = true, students });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting students");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //     CONFIRM ASSIGNMENTS
        // ===========================
        public class ConfirmAssignmentRequest
        {
            public int BookingId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmAssignment([FromBody] ConfirmAssignmentRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var adminId = HttpContext.Session.GetInt32("AdminID") ?? 0;
                var result = await _adminService.ConfirmAssignmentAsync(request.BookingId, adminId);

                return result ?
                    Ok(new { success = true, message = "Locker assignment confirmed successfully" }) :
                    BadRequest(new { success = false, message = "Failed to confirm locker assignment" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming assignment");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPendingConfirmations()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var pending = await _adminService.GetPendingConfirmationsAsync();
                return Ok(new { success = true, pending_confirmations = pending });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending confirmations");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //        PAYMENTS
        // ===========================

        [HttpGet]
        public async Task<IActionResult> GetPaymentDetails(int paymentID)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var payment = await _adminService.GetPaymentDetailsAsync(paymentID);

                if (payment == null)
                    return NotFound(new { success = false, message = "Payment not found" });

                return Ok(new { success = true, payment });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment details for ID {PaymentID}", paymentID);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetAllPayments()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var payments = await _adminService.GetAllPaymentsAsync();
                return Ok(new { success = true, payments });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payments");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //        RECENT ACTIVITIES
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetRecentActivities()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var activities = await _adminService.GetRecentActivitiesAsync();
                return Ok(new { success = true, activities });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent activities");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //   STUDENT MANAGEMENT API
        // ===========================
        public class UpdateStudentRequest
        {
            public string StudentNo { get; set; }
            public string Name { get; set; }
            public string Surname { get; set; }
            public string GradeNo { get; set; }
            public int? LockerId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStudent([FromBody] UpdateStudentRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var result = await _adminService.UpdateStudentAsync(
                    request.StudentNo,
                    request.Name,
                    request.Surname,
                    request.GradeNo,
                    request.LockerId
                );

                return result ?
                    Ok(new { success = true, message = "Student updated successfully" }) :
                    BadRequest(new { success = false, message = "Failed to update student." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating student");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public class DeleteStudentRequest
        {
            public string StudentNo { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudent([FromBody] DeleteStudentRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var result = await _adminService.DeleteStudentAsync(request.StudentNo);
                return result ?
                    Ok(new { success = true, message = "Student deleted successfully" }) :
                    BadRequest(new { success = false, message = "Failed to delete student. Check if there are related records." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting student");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //          REPORTS
        // ===========================
        [HttpGet]
        public async Task<IActionResult> GetLockerUtilizationReport()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var report = await _adminService.GetLockerUtilizationReportAsync();
                return Ok(new { success = true, report });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Locker Utilization Report");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetGradeDistributionReport()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var report = await _adminService.GetGradeDistributionReportAsync();
                return Ok(new { success = true, report });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Grade Distribution Report");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetWaitingListAnalysisReport()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var report = await _adminService.GetWaitingListAnalysisReportAsync();
                return Ok(new { success = true, report });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Waiting List Analysis Report");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPaymentTrackingReport()
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var report = await _adminService.GetPaymentTrackingReportAsync();
                return Ok(new { success = true, report });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Payment Tracking Report");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ===========================
        //      PDF GENERATION
        // ===========================
        public class GeneratePdfRequest
        {
            public string ReportTitle { get; set; }
            public string HtmlContent { get; set; }
        }

        [HttpPost]
        public IActionResult GeneratePdf([FromBody] GeneratePdfRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                if (string.IsNullOrEmpty(request.HtmlContent) || string.IsNullOrEmpty(request.ReportTitle))
                    return BadRequest(new { success = false, message = "Invalid request data: HTML content or title is empty" });

                _logger.LogInformation("Generating PDF for report: {ReportTitle}", request.ReportTitle);

                var pdfBytes = _pdfService.GenerateReportPdf(request.ReportTitle, request.HtmlContent);

                if (pdfBytes == null || pdfBytes.Length == 0)
                    throw new Exception("PDF generation returned empty result");

                var filename = $"{request.ReportTitle.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}.pdf";

                _logger.LogInformation("PDF generated successfully: {FileName}, Size: {Size} bytes", filename, pdfBytes.Length);

                return File(pdfBytes, "application/pdf", filename);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating PDF for report: {ReportTitle}", request?.ReportTitle ?? "Unknown");
                return StatusCode(500, new { success = false, message = $"PDF generation failed: {ex.Message}" });
            }
        }

        // ===========================
        //   STUDENT MANAGEMENT API
        // ===========================


        //public class DeleteStudentRequest
        //{
        //    public string StudentNo { get; set; }
        //}



        //[HttpPost]
        //public async Task<IActionResult> DeleteStudent([FromBody] DeleteStudentRequest request)
        //{
        //    try
        //    {
        //        if (HttpContext.Session.GetString("UserType") != "admin")
        //            return Unauthorized(new { success = false, message = "Unauthorized" });

        //        var result = await _adminService.DeleteStudentAsync(request.StudentNo);
        //        return result ?
        //            Ok(new { success = true, message = "Student deleted successfully" }) :
        //            BadRequest(new { success = false, message = "Failed to delete student. Check if there are related records." });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error deleting student");
        //        return StatusCode(500, new { success = false, message = ex.Message });
        //    }
        //}

        public class AssignLockerRequest
        {
            public string StudentNo { get; set; }
            public int LockerId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> AssignLockerToStudent([FromBody] AssignLockerRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                return Ok(new { success = true, message = "Locker assignment not yet implemented" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning locker");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public class RemoveLockerRequest
        {
            public string StudentNo { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveLockerAssignment([FromBody] RemoveLockerRequest request)
        {
            try
            {
                if (HttpContext.Session.GetString("UserType") != "admin")
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                return Ok(new { success = true, message = "Locker removal not yet implemented" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing locker");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}