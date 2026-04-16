using AmandlaLockerSystem.Data;
using AmandlaLockerSystem.Models.ViewModels;
using AmandlaLockerSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmandlaLockerSystem.Controllers;

public class ParentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly LockerSystemService _lockerService;
    private readonly ILogger<ParentController> _logger;

    public ParentController(ApplicationDbContext context, LockerSystemService lockerService, ILogger<ParentController> logger)
    {
        _context = context;
        _lockerService = lockerService;
        _logger = logger;
    }

    private bool IsParent() => HttpContext.Session.GetString("UserType") == "parent";

    public IActionResult ParentDashboard()
    {
        if (!IsParent())
            return RedirectToAction("Login", "Home");

        ViewBag.ParentName = HttpContext.Session.GetString("ParentName");
        return View();
    }

    public IActionResult ApplyForLocker()
    {
        if (!IsParent())
            return RedirectToAction("Login", "Home");

        return View();
    }

    public IActionResult MyStudents()
    {
        if (!IsParent())
            return RedirectToAction("Login", "Home");

        return View();
    }

    public IActionResult Payments()
    {
        if (!IsParent())
            return RedirectToAction("Login", "Home");

        return View();
    }

    // ===============================
    // API ENDPOINTS
    // ===============================

    [HttpGet]
    public async Task<IActionResult> GetMyStudents()
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized - Please login again" });

            var students = await _context.Students
                .Where(s => s.ParentStudents.Any(ps => ps.ParentID == parentId))
                .Select(s => new
                {
                    s.StudentNo,
                    s.Name,
                    s.Surname,
                    s.GradeNo,
                    s.LockerID,
                    HasLocker = s.LockerID != null,
                    HasPendingApplication = s.Bookings.Any(b =>
                        b.Status == "provisional" || b.Status == "waiting" || b.Status == "pending_confirmation")
                })
                .ToListAsync();

            return Ok(new { success = true, students });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting parent's students");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> ApplyForLocker([FromBody] ApplyForLockerRequest request)
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var result = await _lockerService.ApplyForLockerAsync(parentId, request.StudentNo, request.Grade);

            return (result.Success && result.Message.Contains("Added"))
                ? Ok(new { success = true, Message = result.Message, redirectTo = Url.Action("Payments", "Parent") })
                : Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying for locker");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> SubmitPayment()
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized - Please login again" });

            var form = await HttpContext.Request.ReadFormAsync();
            var studentNo = form["studentNo"].ToString();
            var file = form.Files["proofOfPayment"];

            if (string.IsNullOrEmpty(studentNo))
                return BadRequest(new { success = false, message = "Student selection is required" });

            if (file == null || file.Length == 0)
                return BadRequest(new { success = false, message = "Please upload a valid proof of payment file" });

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "application/pdf" };
            if (!allowedTypes.Contains(file.ContentType))
                return BadRequest(new { success = false, message = "Invalid file type. Please upload JPG, PNG, or PDF files only." });

            // Handle file upload
            var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "payments");
            if (!Directory.Exists(uploadsPath))
                Directory.CreateDirectory(uploadsPath);

            var fileName = $"{Guid.NewGuid()}_{studentNo}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var result = await _lockerService.ConfirmPaymentAsync(parentId, studentNo, fileName);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting payment");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetMyPayments()
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var payments = await _context.Payments
                .Where(p => p.ParentID == parentId)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.PaymentID,
                    p.Amount,
                    p.PaymentDate,
                    p.ProofOfPayment,
                    p.Status,
                    StudentName = p.Parent!.ParentStudents
                        .Select(ps => ps.Student)
                        .Where(s => s != null)
                        .Select(s => $"{s!.Name} {s.Surname}")
                        .FirstOrDefault() ?? "Unknown"
                })
                .ToListAsync();

            return Ok(new { success = true, payments });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payments");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetMyBookings()
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized" });

            var bookings = await _context.Bookings
                .Include(b => b.Student)
                .Include(b => b.Locker)
                .Where(b => b.Student!.ParentStudents.Any(ps => ps.ParentID == parentId))
                .OrderByDescending(b => b.BookingDate)
                .Select(b => new
                {
                    b.BookingID,
                    b.StudentID,
                    StudentName = $"{b.Student!.Name} {b.Student.Surname}",
                    b.Student.GradeNo,
                    b.LockerID,
                    LockerLocation = b.Locker != null ? b.Locker.Location : "Not assigned",
                    b.BookingDate,
                    b.Status
                })
                .ToListAsync();

            return Ok(new { success = true, bookings });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bookings");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    // ===============================
    // STUDENT LINKING
    // ===============================

    [HttpPost]
    public async Task<IActionResult> LinkStudent([FromBody] LinkStudentRequest request)
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Please login first" });

            var parent = await _context.Parents.FirstOrDefaultAsync(p => p.ParentID == parentId);
            if (parent == null)
                return BadRequest(new { success = false, message = "Parent not found" });

            var existingStudent = await _context.Students.FirstOrDefaultAsync(s => s.StudentNo == request.StudentNo);

            if (existingStudent != null)
            {
                if (!string.Equals(existingStudent.Surname?.Trim(), parent.Surname?.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Student surname '{existingStudent.Surname}' does not match parent surname '{parent.Surname}'. Please verify the information."
                    });
                }

                var existingLink = await _context.ParentStudents.FirstOrDefaultAsync(ps => ps.StudentNo == request.StudentNo);
                if (existingLink != null)
                    return BadRequest(new { success = false, message = "This student is already linked to another parent account." });
            }
            else
            {
                var gradeExists = await _context.Grades.AnyAsync(g => g.GradeNo == request.Grade);
                if (!gradeExists)
                    return BadRequest(new { success = false, message = "Invalid grade selected." });

                var newStudent = new AmandlaLockerSystem.Models.Student
                {
                    StudentNo = request.StudentNo,
                    Name = request.Name,
                    Surname = request.Surname,
                    GradeNo = request.Grade,
                    LockerID = null
                };

                _context.Students.Add(newStudent);
                await _context.SaveChangesAsync();
            }

            var parentStudent = new AmandlaLockerSystem.Models.ParentStudent
            {
                ParentID = parentId,
                StudentNo = request.StudentNo
            };

            _context.ParentStudents.Add(parentStudent);
            await _context.SaveChangesAsync();

            await LogActivityAsync(
                "Student Linked",
                $"Parent {parentId} linked to student {request.StudentNo} ({request.Name} {request.Surname})"
            );

            return Ok(new { success = true, message = $"Student {request.Name} {request.Surname} added successfully!" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error linking student");
            return StatusCode(500, new { success = false, message = "An error occurred while adding student" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetLinkedStudents()
    {
        try
        {
            var parentId = HttpContext.Session.GetString("ParentID");
            if (string.IsNullOrEmpty(parentId))
                return Unauthorized(new { success = false, message = "Unauthorized - Please login again" });

            var students = await _context.ParentStudents
                .Where(ps => ps.ParentID == parentId)
                .Join(_context.Students,
                    ps => ps.StudentNo,
                    s => s.StudentNo,
                    (ps, s) => new
                    {
                        s.StudentNo,
                        s.Name,
                        s.Surname,
                        s.GradeNo,
                        s.LockerID,
                        HasLocker = s.LockerID != null,
                        HasPendingApplication = s.Bookings.Any(b =>
                            b.Status == "provisional" || b.Status == "waiting" || b.Status == "pending_confirmation")
                    })
                .ToListAsync();

            return Ok(new { success = true, students });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting linked students");
            return StatusCode(500, new { success = false, message = "Error retrieving students" });
        }
    }

    private async Task LogActivityAsync(string title, string description)
    {
        try
        {
            var activity = new AmandlaLockerSystem.Models.ActivityLog
            {
                activity_title = title,
                activity_description = description,
                activity_date = DateTime.Now,
                admin_id = null,
                user_type = "parent"
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log activity");
        }
    }

    // Record definition
    public record LinkStudentRequest(string StudentNo, string Name, string Surname, string Grade);
}
