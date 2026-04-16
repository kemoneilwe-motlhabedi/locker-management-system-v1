using AmandlaLockerSystem.Data;
using AmandlaLockerSystem.Services;
using AmandlaLockerSystem.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmandlaLockerSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PaymentController> _logger;
    private readonly IWebHostEnvironment _environment;
    private readonly LockerSystemService _lockerSystemService;

    public PaymentController(ApplicationDbContext context, ILogger<PaymentController> logger, IWebHostEnvironment environment, LockerSystemService lockerSystemService)
    {
        _context = context;
        _logger = logger;
        _environment = environment;
        _lockerSystemService = lockerSystemService;
    }

    [HttpGet("pending-confirmations")]
    public async Task<IActionResult> GetPendingConfirmations()
    {
        try
        {
            if (HttpContext.Session.GetString("UserType") != "admin")
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var pendingConfirmations = await _context.Bookings
                .Where(b => b.Status == "pending_confirmation")
                .Include(b => b.Student)
                .Include(b => b.Locker)
                .Include(b => b.Student!.ParentStudents)
                    .ThenInclude(ps => ps.Parent)
                .Include(b => b.Student!.ParentStudents)
                    .ThenInclude(ps => ps.Parent!.Payments)
                .Select(b => new
                {
                    b.BookingID,
                    StudentName = $"{b.Student!.Name} {b.Student.Surname}",
                    b.Student.GradeNo,
                    b.Student.StudentNo,
                    LockerInfo = b.Locker != null ? $"Locker {b.Locker.LockerID} - {b.Locker.Location}" : "Not assigned",
                    ParentName = $"{b.Student.ParentStudents.First().Parent!.Name} {b.Student.ParentStudents.First().Parent.Surname}",
                    ParentEmail = b.Student.ParentStudents.First().Parent!.Email,
                    PaymentInfo = b.Student.ParentStudents.First().Parent!.Payments
                        .OrderByDescending(p => p.PaymentDate)
                        .Select(p => new
                        {
                            p.PaymentID,
                            p.Amount,
                            p.PaymentDate,
                            p.ProofOfPayment,
                            p.Status
                        })
                        .FirstOrDefault(),
                    b.BookingDate
                })
                .ToListAsync();

            return Ok(new { success = true, pending_confirmations = pendingConfirmations });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending confirmations");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("confirm-payment")]
    public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentRequest request)
    {
        try
        {
            if (HttpContext.Session.GetString("UserType") != "admin")
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var payment = await _context.Payments
                .Include(p => p.Parent)
                .ThenInclude(p => p.ParentStudents)
                .ThenInclude(ps => ps.Student)
                .FirstOrDefaultAsync(p => p.PaymentID == request.PaymentId);

            if (payment == null)
                return BadRequest(new { success = false, message = "Payment not found" });

            // Update payment status
            payment.Status = "confirmed";

            // Find related booking and update status
            var studentNo = payment.Parent?.ParentStudents.FirstOrDefault()?.StudentNo;
            if (!string.IsNullOrEmpty(studentNo))
            {
                var booking = await _context.Bookings
                    .FirstOrDefaultAsync(b => b.StudentID == studentNo && b.Status == "pending_confirmation");

                if (booking != null)
                {
                    booking.Status = "confirmed";

                    // Update locker status if assigned
                    if (booking.LockerID.HasValue)
                    {
                        var locker = await _context.Lockers.FindAsync(booking.LockerID.Value);
                        if (locker != null)
                        {
                            locker.Status = "Assigned";

                            // Send email about applying successful and student now has a locker
                            var parentId = payment.ParentID;
                            await _lockerSystemService.SendEmailAsync(parentId, EmailType.ConfirmedAssignment, locker);
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();

            // Log activity
            var adminId = HttpContext.Session.GetInt32("AdminID") ?? 0;
            await LogActivityAsync(adminId, "Payment confirmed",
                $"Payment {payment.PaymentID} confirmed for parent {payment.ParentID}");

            return Ok(new { success = true, message = "Payment confirmed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming payment");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("all-payments")]
    public async Task<IActionResult> GetAllPayments()
    {
        try
        {
            if (HttpContext.Session.GetString("UserType") != "admin")
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var payments = await _context.Payments
                .Include(p => p.Parent)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.PaymentID,
                    p.ParentID,
                    ParentName = $"{p.Parent!.Name} {p.Parent.Surname}",
                    p.Amount,
                    p.PaymentDate,
                    p.ProofOfPayment,
                    p.Status,
                    StudentInfo = p.Parent.ParentStudents
                        .Select(ps => new
                        {
                            StudentNo = ps.StudentNo,
                            StudentName = $"{ps.Student!.Name} {ps.Student.Surname}",
                            Grade = ps.Student.GradeNo
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Ok(new { success = true, payments });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all payments");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("reject-payment")]
    public async Task<IActionResult> RejectPayment([FromBody] RejectPaymentRequest request)
    {
        try
        {
            if (HttpContext.Session.GetString("UserType") != "admin")
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var payment = await _context.Payments.FindAsync(request.PaymentId);
            if (payment == null)
                return BadRequest(new { success = false, message = "Payment not found" });

            payment.Status = "rejected";
            await _context.SaveChangesAsync();

            // Log activity
            var adminId = HttpContext.Session.GetInt32("AdminID") ?? 0;
            await LogActivityAsync(adminId, "Payment rejected",
                $"Payment {payment.PaymentID} rejected for parent {payment.ParentID}");

            return Ok(new { success = true, message = "Payment rejected successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting payment");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    private async Task LogActivityAsync(int adminId, string title, string description)
    {
        try
        {
            var activity = new Models.ActivityLog
            {
                activity_title = title,
                activity_description = description,
                activity_date = DateTime.Now,
                admin_id = adminId,
                user_type = "admin"
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log activity");
        }
    }
}

public record ConfirmPaymentRequest(int PaymentId);
public record RejectPaymentRequest(int PaymentId);