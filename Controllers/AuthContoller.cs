using AmandlaLockerSystem.Data;
using AmandlaLockerSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace AmandlaLockerSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ApplicationDbContext context, ILogger<AuthController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpPost("register-parent")]
    public async Task<IActionResult> RegisterParent([FromBody] RegisterParentRequest request)
    {
        try
        {
            // Simplified null/empty check
            var requiredFields = new[] { request.ParentId, request.Email, request.Password, request.Name, request.Surname, request.Address };
            if (requiredFields.Any(string.IsNullOrWhiteSpace))
                return BadRequest(new { success = false, message = "All fields are required" });

            var existingParent = await _context.Parents
                .FirstOrDefaultAsync(p => p.ParentID == request.ParentId || p.Email == request.Email);

            return existingParent != null
                ? BadRequest(new { success = false, message = "Parent ID or Email already exists" })
                : await CreateNewParent(request);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during parent registration");
            return StatusCode(500, new { success = false, message = "An error occurred. Please try again." });
        }
    }

    private async Task<IActionResult> CreateNewParent(RegisterParentRequest request)
    {
        var parent = new AmandlaLockerSystem.Models.Parent
        {
            ParentID = request.ParentId,
            Name = request.Name,
            Surname = request.Surname,
            Email = request.Email,
            MobileNo = request.MobileNo,
            Address = request.Address,
            Password = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        _context.Parents.Add(parent);
        await _context.SaveChangesAsync();

        await LogActivityAsync(
            "Parent Registration",
            $"New parent {request.ParentId} ({request.Name} {request.Surname}) registered"
        );

        return Ok(new
        {
            success = true,
            message = "Parent registered successfully! You can now login and link your students."
        });
    }

    [HttpPost("login-parent")]
    public async Task<IActionResult> LoginParent([FromBody] LoginRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { success = false, message = "Email and password are required" });
            }

            var parent = await _context.Parents
                .FirstOrDefaultAsync(p => p.Email == request.Email);

            if (parent == null || !BCrypt.Net.BCrypt.Verify(request.Password, parent.Password))
            {
                return BadRequest(new { success = false, message = "Invalid email or password" });
            }

            // Set session
            HttpContext.Session.SetString("ParentID", parent.ParentID);
            HttpContext.Session.SetString("ParentEmail", parent.Email ?? "");
            HttpContext.Session.SetString("ParentName", $"{parent.Name} {parent.Surname}");
            HttpContext.Session.SetString("UserType", "parent");

            // Log activity
            await LogActivityAsync($"Parent login", $"Parent {parent.ParentID} logged in");

            return Ok(new
            {
                success = true,
                message = "Login successful",
                user = new
                {
                    id = parent.ParentID,
                    name = $"{parent.Name} {parent.Surname}",
                    email = parent.Email
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in parent login");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("login-admin")]
    public async Task<IActionResult> LoginAdmin([FromBody] LoginRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { success = false, message = "Email and password are required" });
            }

            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Email == request.Email);

            if (admin == null || !BCrypt.Net.BCrypt.Verify(request.Password, admin.Password))
            {
                return BadRequest(new { success = false, message = "Invalid admin email or password" });
            }

            // Set session
            HttpContext.Session.SetInt32("AdminID", admin.AdminID);
            HttpContext.Session.SetString("AdminEmail", admin.Email);
            HttpContext.Session.SetString("AdminName", admin.Name);
            HttpContext.Session.SetString("UserType", "admin");

            // Log activity
            await LogActivityAsync($"Admin login", $"Admin {admin.Name} logged in", admin.AdminID);

            return Ok(new
            {
                success = true,
                message = "Admin login successful",
                user = new
                {
                    id = admin.AdminID,
                    name = admin.Name,
                    email = admin.Email
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in admin login");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var userType = HttpContext.Session.GetString("UserType");
        var userId = userType == "admin"
            ? HttpContext.Session.GetInt32("AdminID")?.ToString() ?? "Unknown"
            : HttpContext.Session.GetString("ParentID") ?? "Unknown";

        HttpContext.Session.Clear();
        _logger.LogInformation("User {UserId} of type {UserType} logged out", userId, userType);

        return Ok(new { success = true, message = "Logged out successfully" });
    }

    [HttpGet("check-session")]
    public IActionResult CheckSession()
    {
        var userType = HttpContext.Session.GetString("UserType");

        return userType switch
        {
            "parent" => Ok(new
            {
                success = true,
                user_type = "parent",
                user = new
                {
                    id = HttpContext.Session.GetString("ParentID"),
                    name = HttpContext.Session.GetString("ParentName"),
                    email = HttpContext.Session.GetString("ParentEmail")
                }
            }),
            "admin" => Ok(new
            {
                success = true,
                user_type = "admin",
                user = new
                {
                    id = HttpContext.Session.GetInt32("AdminID"),
                    name = HttpContext.Session.GetString("AdminName"),
                    email = HttpContext.Session.GetString("AdminEmail")
                }
            }),
            _ => Ok(new { success = false, message = "No active session" })
        };
    }

    private async Task LogActivityAsync(string title, string description, int? adminId = null)
    {
        try
        {
            var activity = new AmandlaLockerSystem.Models.ActivityLog
            {
                activity_title = title,
                activity_description = description,
                activity_date = DateTime.Now,
                admin_id = adminId,
                user_type = adminId.HasValue ? "admin" : "system"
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