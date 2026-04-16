using AmandlaLockerSystem.Data;
using AmandlaLockerSystem.Models;
using AmandlaLockerSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using AmandlaLockerSystem.Services.Interfaces;

namespace AmandlaLockerSystem.Services;

public class LockerSystemService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LockerSystemService> _logger;
    private readonly IEmailService _emailService;

    public LockerSystemService(ApplicationDbContext context, ILogger<LockerSystemService> logger, IEmailService emailService)
    {
        _context = context;
        _logger = logger;
        _emailService = emailService;
    }

    //public async Task<LockerApplicationResult> ApplyForLockerAsync(string parentId, string studentNo, string grade)
    //{
    //    using var transaction = await _context.Database.BeginTransactionAsync();

    //    try
    //    {
    //        // Check if student already has locker
    //        var student = await _context.Students
    //            .FirstOrDefaultAsync(s => s.StudentNo == studentNo);

    //        if (student?.LockerID != null)
    //            return new LockerApplicationResult(false, false, "Student already has a locker assigned");

    //        // Check for pending applications
    //        var existingApplication = await _context.Bookings
    //            .AnyAsync(b => b.StudentID == studentNo &&
    //                          (b.Status == "provisional" || b.Status == "waiting"));

    //        if (existingApplication)
    //            return new LockerApplicationResult(false, true, "Student already has a pending locker application");

    //        // Check grade limits
    //        var gradeLimit = GetGradeLimit(grade);
    //        if (gradeLimit > 0)
    //        {
    //            var assignedCount = await _context.Students
    //                .CountAsync(s => s.GradeNo == grade && s.LockerID != null);

    //            if (assignedCount >= gradeLimit)
    //            {
    //                await AddToWaitingListAsync(parentId, studentNo);
    //                await transaction.CommitAsync();

    //                return new LockerApplicationResult(true, true,
    //                    "Added to waiting list. You will be notified if a locker becomes available.");
    //            }
    //        }

    //        // Try to assign locker
    //        var locker = await AssignLockerAsync(studentNo);
    //        if (locker != null)
    //        {
    //            await SendEmailAsync(parentId, EmailType.ProvisionalAssignment, locker); // This now sends the email and logs it.
    //            await transaction.CommitAsync();

    //            return new LockerApplicationResult(true, false,
    //                "Locker provisionally assigned. Please make payment to confirm.", locker);
    //        }

    //        // Add to waiting list if no lockers available
    //        await AddToWaitingListAsync(parentId, studentNo);
    //        await transaction.CommitAsync();

    //        return new LockerApplicationResult(true, true,
    //            "Added to waiting list. You will be notified if a locker becomes available.");
    //    }
    //    catch (Exception ex)
    //    {
    //        await transaction.RollbackAsync();
    //        _logger.LogError(ex, "Error applying for locker");
    //        return new LockerApplicationResult(false, false, ex.Message);
    //    }
    //}

    public async Task<LockerApplicationResult> ApplyForLockerAsync(string parentId, string studentNo, string grade)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // Check if student already has locker
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentNo == studentNo);

            if (student?.LockerID != null)
                return new LockerApplicationResult(false, false, "Student already has a locker assigned");

            // Check for pending applications
            var existingApplication = await _context.Bookings
                .AnyAsync(b => b.StudentID == studentNo &&
                              (b.Status == "provisional" || b.Status == "waiting"));

            if (existingApplication)
                return new LockerApplicationResult(false, true, "Student already has a pending locker application");

            // Check grade limits
            var gradeLimit = GetGradeLimit(grade);
            if (gradeLimit > 0)
            {
                var assignedCount = await _context.Students
                    .CountAsync(s => s.GradeNo == grade && s.LockerID != null);

                if (assignedCount >= gradeLimit)
                {
                    await AddToWaitingListAsync(parentId, studentNo);
                    await transaction.CommitAsync();

                    return new LockerApplicationResult(true, true,
                        "Added to waiting list. You will be notified if a locker becomes available.");
                }
            }

            // Try to assign locker
            var locker = await AssignLockerAsync(studentNo);
            if (locker != null)
            {
                var lockerDto = new { locker.LockerID, locker.Location, locker.Size, locker.Status };
                await SendEmailAsync(parentId, EmailType.ProvisionalAssignment, locker);
                await transaction.CommitAsync();
                return new LockerApplicationResult(true, false, "Locker provisionally assigned. Please make payment to confirm.", lockerDto);
            }
            else
            {
                await AddToWaitingListAsync(parentId, studentNo);
                await transaction.CommitAsync();
                return new LockerApplicationResult(true, true, "Added to waiting list. You will be notified if a locker becomes available.");
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error applying for locker");
            return new LockerApplicationResult(false, false, ex.Message);
        }
    }

    private int GetGradeLimit(string grade)
    {
        return grade switch
        {
            "Grade8" => 10,
            "Grade12" => 5,
            _ => 0
        };
    }

    private async Task<Locker?> AssignLockerAsync(string studentNo)
    {
        var availableLocker = await _context.Lockers
            .FirstOrDefaultAsync(l => l.Status == "Available");

        if (availableLocker == null) return null;

        // Update locker status
        availableLocker.Status = "Assigned";

        // Create booking
        var booking = new Booking
        {
            StudentID = studentNo,
            LockerID = availableLocker.LockerID,
            BookingDate = DateTime.Now,
            Status = "provisional"
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        return availableLocker;
    }

    private async Task AddToWaitingListAsync(string parentId, string studentNo)
    {
        var booking = new Booking
        {
            StudentID = studentNo,
            BookingDate = DateTime.Now,
            Status = "waiting"
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        await SendEmailAsync(parentId, EmailType.WaitingList); // This now sends the email and logs it.
    }

    public class LockerApplicationResult
    {
        public bool Success { get; set; }
        public bool IsWaitingList { get; set; }
        public string Message { get; set; }
        public object Locker { get; set; } // Use object or create a proper LockerDto

        public LockerApplicationResult(bool success, bool isWaitingList, string message, object locker = null)
        {
            Success = success;
            IsWaitingList = isWaitingList;
            Message = message;
            Locker = locker;
        }
    }

    public async Task<PaymentResult> ConfirmPaymentAsync(string parentId, string studentNo, string proofOfPayment)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var provisionalBooking = await _context.Bookings
                .Include(b => b.Student)
                    .ThenInclude(s => s.ParentStudents)
                .FirstOrDefaultAsync(b =>
                    b.Student!.ParentStudents.Any(ps => ps.ParentID == parentId) &&
                    b.StudentID == studentNo &&
                    b.Status == "provisional");

            if (provisionalBooking == null)
                return new PaymentResult(false, "No provisional booking found for this student");

            // Record payment
            var payment = new Payment
            {
                ParentID = parentId,
                Amount = 100.00m,
                PaymentDate = DateTime.Now,
                ProofOfPayment = proofOfPayment,
                Status = "pending_confirmation"
            };

            _context.Payments.Add(payment);

            // Update booking status
            provisionalBooking.Status = "pending_confirmation"; //provisional

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new PaymentResult(true,
                "Payment submitted successfully. Waiting for admin confirmation.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error confirming payment");
            return new PaymentResult(false, ex.Message);
        }
    }

    public async Task SendEmailAsync(string parentId, EmailType emailType, Locker? locker = null)
    {
        var parent = await _context.Parents.FindAsync(parentId);
        if (parent == null) return;

        var subject = GetEmailSubject(emailType);
        var message = GetEmailMessage(emailType, locker);

        // 1. Send the actual email
        await _emailService.SendEmailAsync(parent.Email, subject, message);

        // 2. Log the email
        var emailLog = new EmailLog
        {
            ParentID = parentId,
            Email = parent.Email,
            Subject = subject,
            Message = message,
            SentDate = DateTime.Now
        };

        _context.EmailLogs.Add(emailLog);
        await _context.SaveChangesAsync();
    }

    private string GetEmailSubject(EmailType emailType)
    {
        return emailType switch
        {
            EmailType.ProvisionalAssignment => "Provisional Locker Assignment",
            EmailType.WaitingList => "Added to Waiting List",
            EmailType.ConfirmedAssignment => "Locker Assignment Confirmed",
            _ => "Locker System Notification"
        };
    }

    private string GetEmailMessage(EmailType emailType, Locker? locker)
    {
        return emailType switch
        {
            EmailType.ProvisionalAssignment =>
                $"Your student has been provisionally assigned locker {locker?.LockerID} at {locker?.Location}. Please make payment of R100 to confirm the assignment.",
            EmailType.WaitingList =>
                "Your student has been added to the waiting list for a locker. We will notify you if a locker becomes available.",
            EmailType.ConfirmedAssignment =>
                $"Your payment has been received and locker {locker?.LockerID} has been confirmed for your student.",
            _ => "Locker system notification"
        };
    }
}

public record LockerApplicationResult(
    bool Success,
    bool OnWaitingList = false,
    string Message = "",
    Locker? Locker = null
);

public record PaymentResult(
    bool Success,
    string Message = ""
);

public enum EmailType
{
    ProvisionalAssignment,
    WaitingList,
    ConfirmedAssignment
}