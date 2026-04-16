using AmandlaLockerSystem.Data;
using AmandlaLockerSystem.Models;
using AmandlaLockerSystem.Models.ViewModels;
using AmandlaLockerSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AmandlaLockerSystem.Services;

public class AdminDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminDashboardService> _logger;
    private readonly IEmailService _emailService;

    public AdminDashboardService(ApplicationDbContext context, ILogger<AdminDashboardService> logger, IEmailService emailService)
    {
        _context = context;
        _logger = logger;
        _emailService = emailService;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var totalLockers = await _context.Lockers.CountAsync();
        var assignedLockers = await _context.Lockers.CountAsync(l => l.Status == "Assigned");

        var availableLockers = await _context.Lockers.CountAsync(l => l.Status == "Available");
        var maintenanceLockers = await _context.Lockers.CountAsync(l => l.Status == "Maintenance");
        var waitingListCount = await _context.Bookings.CountAsync(b => b.Status == "provisional");
        var pendingConfirmations = await _context.Bookings.CountAsync(b => b.Status == "pending_confirmation");

        return new DashboardStats(
            totalLockers,
            assignedLockers,
            availableLockers,
            maintenanceLockers,
            waitingListCount,
            pendingConfirmations
        );
    }

    //public async Task<List<Locker>> GetAllLockersAsync()
    //{
    //    return await _context.Lockers.AsNoTracking()
    //        // .Include(l => l.Students) // Removed to prevent circular reference/serialization error
    //        .OrderBy(l => l.LockerID)
    //        .ToListAsync();
    //}

    public async Task<List<object>> GetAllLockersAsync()
    {
        var lockers = await _context.Lockers
            .AsNoTracking()
            .OrderBy(l => l.LockerID)
            .Select(l => new
            {
                lockerID = l.LockerID,
                location = l.Location,
                size = l.Size,
                status = l.Status,

                // Get the student(s) linked to this locker
                students = _context.Students
                    .Where(s => s.LockerID == l.LockerID)
                    .Select(s => new
                    {
                        studentNo = s.StudentNo,
                        name = s.Name,
                        surname = s.Surname
                    })
                    .ToList(),

                // Optional: keep bookings info for other admin views
                bookings = _context.Bookings
                    .Where(b => b.LockerID == l.LockerID)
                    .Select(b => new
                    {
                        bookingId = b.BookingID,
                        status = b.Status,
                        studentId = b.StudentID
                    })
                    .ToList()
            })
            .ToListAsync();

        return lockers.Cast<object>().ToList();
    }


    public async Task<bool> AddLockerAsync(string location, string size, string status)
    {
        try
        {
            var maxLockerId = await _context.Lockers.MaxAsync(l => (int?)l.LockerID) ?? 0;
            var newLockerId = maxLockerId + 1;

            var locker = new Locker
            {
                LockerID = newLockerId,
                Location = location,
                Size = size,
                Status = status
            };

            _context.Lockers.Add(locker);
            var result = await _context.SaveChangesAsync() > 0;

            await LogActivityAsync(null, "New Locker Added",
                $"Locker {newLockerId} added at {location} ({size}) with status: {status}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding locker");
            return false;
        }
    }
    public async Task<bool> UpdateLockerAsync(int lockerId, string location, string size, string status)
    {
        try
        {
            var locker = await _context.Lockers.FindAsync(lockerId);
            if (locker == null)
                return false;

            locker.Location = location;
            locker.Size = size;
            locker.Status = status;

            var result = await _context.SaveChangesAsync() > 0;

            await LogActivityAsync(null, "Locker Updated",
                $"Locker {lockerId} updated to {location} ({size}) with status: {status}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating locker");
            return false;
        }
    }

    public async Task<bool> DeleteLockerAsync(int lockerId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var locker = await _context.Lockers.FindAsync(lockerId);
            if (locker == null)
                return false;

            // Check for any active bookings/assignments before deleting
            var hasActiveBooking = await _context.Bookings.AnyAsync(b => b.LockerID == lockerId && b.Status != "confirmed");
            if (hasActiveBooking)
                throw new InvalidOperationException("Cannot delete locker with active bookings.");

            _context.Lockers.Remove(locker);
            var result = await _context.SaveChangesAsync() > 0;
            await transaction.CommitAsync();

            await LogActivityAsync(null, "Locker Deleted",
                $"Locker {lockerId} deleted from the system.");

            return result;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error deleting locker");
            return false;
        }
    }


    public async Task<List<object>> GetWaitingListAsync()
    {
        var waitingList = await _context.Bookings.AsNoTracking()
            .Where(b => b.Status == "provisional")
            .OrderBy(b => b.BookingDate)
            .Select(b => new
            {
                bookingID = b.BookingID,
                studentID = b.StudentID,
                lockerID = b.LockerID,
                bookingDate = b.BookingDate,
                status = b.Status,

                student = new
                {
                    studentNo = b.Student!.StudentNo,
                    gradeNo = b.Student.GradeNo,
                    name = b.Student.Name,
                    surname = b.Student.Surname,
                    parentStudents = b.Student.ParentStudents.Select(ps => new
                    {
                        parent = new
                        {
                            parentID = ps.Parent.ParentID,
                            name = ps.Parent.Name,
                            surname = ps.Parent.Surname,
                            email = ps.Parent.Email
                        }
                    }).ToList()
                },

                locker = new
                {
                    lockerID = b.Locker.LockerID,
                    location = b.Locker.Location,
                    size = b.Locker.Size,
                    status = b.Locker.Status
                }
            })
            .ToListAsync();

        return waitingList.Cast<object>().ToList();
    }


    public async Task<List<Student>> GetAllStudentsAsync()
    {
        return await _context.Students.AsNoTracking()
            .Include(s => s.ParentStudents)
                .ThenInclude(ps => ps.Parent)
            .Include(s => s.Grade)
            .Select(s => new Student
            {
                StudentNo = s.StudentNo,
                GradeNo = s.GradeNo,
                Name = s.Name,
                Surname = s.Surname,
                LockerID = s.LockerID,
                Grade = s.Grade,
                Locker = s.Locker, // Safe to include as it's not included in the main query
                ParentStudents = s.ParentStudents.Select(ps => new ParentStudent
                {
                    ParentID = ps.ParentID,
                    StudentNo = ps.StudentNo,
                    Parent = new Parent
                    {
                        ParentID = ps.Parent.ParentID,
                        Name = ps.Parent.Name,
                        Surname = ps.Parent.Surname,
                        Email = ps.Parent.Email,
                        MobileNo = ps.Parent.MobileNo,
                        Address = ps.Parent.Address,
                        // DO NOT include ParentStudents or Payments here to break the cycle
                    }
                }).ToList()
            })
            .OrderBy(s => s.GradeNo)
            .ThenBy(s => s.Name)
            .ToListAsync();
    }
    public async Task<object?> GetPaymentDetailsAsync(int paymentId)
    {
        return await _context.Payments
            .AsNoTracking()
            .Where(p => p.PaymentID == paymentId)
            .Select(p => new
            {
                p.PaymentID,
                p.Amount,
                p.PaymentDate,
                p.Status,
                p.ProofOfPayment, // Crucial for viewing proof
                Parent = p.Parent != null ? new
                {
                    p.Parent.ParentID,
                    p.Parent.Name,
                    p.Parent.Surname,
                    p.Parent.Email
                } : null
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<Payment>> GetAllPaymentsAsync()
    {
        return await _context.Payments.AsNoTracking()
            .Include(p => p.Parent)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();
    }

    public async Task<List<object>> GetPendingConfirmationsAsync()
    {
        var pending = await _context.Bookings.AsNoTracking()
            .Where(b => b.Status == "pending_confirmation")
            .OrderBy(b => b.BookingDate)
            .Select(b => new
            {
                bookingID = b.BookingID,
                studentID = b.StudentID,
                lockerID = b.LockerID,
                bookingDate = b.BookingDate,
                status = b.Status,

                student = new
                {
                    studentNo = b.Student!.StudentNo,
                    name = b.Student.Name,
                    surname = b.Student.Surname,
                    gradeNo = b.Student.GradeNo,
                    parentStudents = b.Student.ParentStudents.Select(ps => new
                    {
                        parent = new
                        {
                            parentID = ps.Parent.ParentID,
                            name = ps.Parent.Name,
                            surname = ps.Parent.Surname,
                            email = ps.Parent.Email,
                            payments = ps.Parent.Payments
                                .Where(p => p.Status == "pending_confirmation" || p.Status == "confirmed")
                                .Select(p => new
                                {
                                    paymentID = p.PaymentID,
                                    amount = p.Amount,
                                    paymentDate = p.PaymentDate,
                                    proofOfPayment = p.ProofOfPayment,
                                    status = p.Status
                                }).ToList()
                        }
                    }).ToList()
                },

                locker = new
                {
                    lockerID = b.Locker.LockerID,
                    location = b.Locker.Location,
                    size = b.Locker.Size,
                    status = b.Locker.Status
                }
            })
            .ToListAsync();

        return pending.Cast<object>().ToList();
    }


    public async Task<bool> ConfirmAssignmentAsync(int bookingId, int adminId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var booking = await _context.Bookings
                  .Include(b => b.Student)
                .Include(b => b.Locker)
                .Include(b => b.Student!.ParentStudents)
                    .ThenInclude(ps => ps.Parent)
                .FirstOrDefaultAsync(b => b.BookingID == bookingId);

            if (booking?.Student == null || booking.Locker == null)
                throw new Exception($"Booking with ID {bookingId} not found or incomplete");

            if (booking.Status != "pending_confirmation")
                throw new Exception($"Booking status is '{booking.Status}' but should be 'pending_confirmation'");

            // Update locker status
            booking.Locker.Status = "Assigned";

            // Update booking status
            booking.Status = "confirmed";

            // Assign locker to student
            booking.Student.LockerID = booking.LockerID;

            // Update payment status if exists
            // Find the payment associated with this booking (assuming a link or a clear way to identify it)
            // Since there is no direct link, we'll assume the payment is the one that is 'pending' for the student's parent.
            var parent = booking.Student.ParentStudents.FirstOrDefault()?.Parent;
            if (parent != null)
            {
                // Assuming the payment is linked to the booking via the parent and is the one marked as 'pending'
                var payment = await _context.Payments
                    .Where(p => p.ParentID == parent.ParentID && p.Status == "pending_confirmation")
                    .OrderByDescending(p => p.PaymentDate)
                    .FirstOrDefaultAsync();

                if (payment != null)
                {
                    payment.Status = "confirmed";
                    await LogActivityAsync(adminId, "Payment Confirmed",
                        $"Payment {payment.PaymentID} confirmed for Parent {parent.Name} {parent.Surname} (Student: {booking.Student.Name} {booking.Student.Surname})");
                }
                // Send confirmation email
                string subject = "Locker Assignment Confirmed";
                string message = $@"
                    <h3>Locker Assignment Confirmation</h3>
                    <p>Dear {parent.Name} {parent.Surname},</p>
                    <p>We are pleased to inform you that your student <strong>{booking.Student.Name} {booking.Student.Surname}</strong> 
                    has been successfully assigned a locker.</p>
                    <h4>Locker Details:</h4>
                    <ul>
                        <li><strong>Locker ID:</strong> {booking.Locker.LockerID}</li>
                        <li><strong>Location:</strong> {booking.Locker.Location}</li>
                        <li><strong>Size:</strong> {booking.Locker.Size}</li>
                        <li><strong>Status:</strong> {booking.Locker.Status}</li>
                    </ul>
                    <p>Thank you for your payment and for using the Amandla Locker System.</p>
                    <p>Kind regards,<br/>Amandla Locker Administration</p>";

                await _emailService.SendEmailAsync(parent.Email, subject, message);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await LogActivityAsync(adminId, "Locker assignment confirmed",
                $"Locker {booking.LockerID} assigned to student {booking.Student.Name} {booking.Student.Surname}");

            return true;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error confirming assignment");
            return false;
        }
    }

    public async Task<List<ActivityLog>> GetRecentActivitiesAsync(int limit = 10)
    {
        return await _context.ActivityLogs.AsNoTracking()
            .Include(a => a.Admin)
            .OrderByDescending(a => a.activity_date)
            .Take(limit)
            .ToListAsync();
    }

    private async Task LogActivityAsync(int? adminId, string title, string description)
    {
        var activity = new ActivityLog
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


    // ===========================
    //          REPORTS
    // ===========================

    public async Task<object> GetLockerUtilizationReportAsync()
    {
        // 🔹 Add logging right here to test data retrieval
        _logger.LogInformation("Fetching locker utilization data...");

        var totalLockers = await _context.Lockers.CountAsync();
        var assignedLockers = await _context.Lockers.CountAsync(l => l.Status == "Assigned");
        var availableLockers = await _context.Lockers.CountAsync(l => l.Status == "Available");
        var maintenanceLockers = await _context.Lockers.CountAsync(l => l.Status == "Maintenance");

        var utilizationRate = totalLockers > 0 ? (double)assignedLockers / totalLockers : 0.0;

        return new
        {
            Total = totalLockers,
            Assigned = assignedLockers,
            Available = availableLockers,
            Maintenance = maintenanceLockers,
            UtilizationRate = utilizationRate
        };
    }

    public async Task<object> GetGradeDistributionReportAsync()
    {
        var distribution = await _context.Students.AsNoTracking()
            .GroupBy(s => s.GradeNo)
            .Select(g => new
            {
                Grade = g.Key,
                Count = g.Count()
            })
            .OrderBy(x => x.Grade)
            .ToListAsync();

        return distribution;
    }

    public async Task<object> GetWaitingListAnalysisReportAsync()
    {
        // Group by booking date to show waiting list trend
        var analysis = await _context.Bookings.AsNoTracking()
            .Where(b => b.Status == "provisional")
            .GroupBy(b => b.BookingDate.Date)
            .Select(g => new
            {
                Date = g.Key,
                Count = g.Count()
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        return analysis;
    }

    public async Task<object> GetPaymentTrackingReportAsync()
    {
        var tracking = await _context.Payments.AsNoTracking()
            .GroupBy(p => p.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count(),
                TotalAmount = g.Sum(p => p.Amount)
            })
            .ToListAsync();

        return tracking;
    }



    public async Task<bool> UpdateStudentAsync(string studentNo, string name, string surname, string gradeNo, int? lockerId)
    {
        try
        {
            var student = await _context.Students
                .Include(s => s.ParentStudents)
                    .ThenInclude(ps => ps.Parent)
                .Include(s => s.Locker)
                .FirstOrDefaultAsync(s => s.StudentNo == studentNo);

            if (student == null)
                return false;

            // Track old data before updating
            var oldName = student.Name;
            var oldSurname = student.Surname;
            var oldGrade = student.GradeNo;
            var oldLockerId = student.LockerID;

            // Handle locker reassignment logic
            if (student.LockerID != lockerId)
            {
                // Free old locker
                if (student.LockerID.HasValue)
                {
                    var oldLocker = await _context.Lockers.FindAsync(student.LockerID.Value);
                    if (oldLocker != null)
                        oldLocker.Status = "Available";
                }

                // Assign new locker
                if (lockerId.HasValue)
                {
                    var newLocker = await _context.Lockers.FindAsync(lockerId.Value);
                    if (newLocker != null)
                        newLocker.Status = "Assigned";
                }
            }

            // Update student info
            student.Name = name;
            student.Surname = surname;
            student.GradeNo = gradeNo;
            student.LockerID = lockerId;

            await _context.SaveChangesAsync();

            // Log admin action
            await LogActivityAsync(null, "Student Updated",
                $"Student {studentNo} updated: Name={name}, Surname={surname}, Grade={gradeNo}, LockerID={lockerId}");

            // ✅ Send Email Notification to Parent
            var parent = student.ParentStudents.FirstOrDefault()?.Parent;
            if (parent != null)
            {
                string subject = "Student Record Updated";
                string message = $@"
                <h3>Update to Student Record</h3>
                <p>Dear {parent.Name} {parent.Surname},</p>
                <p>The student record for <strong>{oldName} {oldSurname}</strong> has been updated in the Amandla Locker System.</p>

                <h4>Updated Details:</h4>
                <ul>
                    <li><strong>Name:</strong> {name} {surname}</li>
                    <li><strong>Grade:</strong> {gradeNo}</li>
                    <li><strong>Locker:</strong> {(lockerId.HasValue ? lockerId.ToString() : "None assigned")}</li>
                </ul>

                <p><strong>Previous Locker:</strong> {(oldLockerId.HasValue ? oldLockerId.ToString() : "None")}</p>

                <p>If this change was not expected, please contact the school administration.</p>
                <p>Kind regards,<br/>Amandla Locker Administration</p>";

                await _emailService.SendEmailAsync(parent.Email, subject, message);

                // (Optional) Log the email
                _context.EmailLogs.Add(new EmailLog
                {
                    ParentID = parent.ParentID,
                    Email = parent.Email,
                    Subject = subject,
                    Message = message,
                    SentDate = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating student");
            return false;
        }
    }


    public async Task<bool> DeleteStudentAsync(string studentNo)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var student = await _context.Students
                .Include(s => s.ParentStudents)
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(s => s.StudentNo == studentNo);

            if (student == null)
                return false;

            // Remove all related ParentStudent entries
            _context.ParentStudents.RemoveRange(student.ParentStudents);

            // Remove all related Bookings
            _context.Bookings.RemoveRange(student.Bookings);

            // If the student has a locker assigned, update the locker status
            if (student.LockerID.HasValue)
            {
                var locker = await _context.Lockers.FindAsync(student.LockerID.Value);
                if (locker != null)
                {
                    locker.Status = "Available";
                }
            }

            _context.Students.Remove(student);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await LogActivityAsync(null, "Student Deleted",
                $"Student {studentNo} ({student.Name} {student.Surname}) deleted from the system.");

            return true;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error deleting student");
            return false;
        }
    }



    public async Task<bool> UpdateLockerAsync(int lockerId, string location, string size, string status, string notes)
    {
        try
        {
            var locker = await _context.Lockers.FindAsync(lockerId);
            if (locker == null)
                return false;

            locker.Location = location;
            locker.Size = size;
            locker.Status = status;
            //locker. = notes;

            await _context.SaveChangesAsync();

            await LogActivityAsync(null, "Locker Updated",
                $"Locker {lockerId} updated: Location={location}, Status={status}");

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating locker");
            return false;
        }
    }
}



