namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;


public class ActivityLog
{
    [Key]
    public int activity_id { get; set; }
    public string activity_title { get; set; } = string.Empty;
    public string? activity_description { get; set; }
    public DateTime activity_date { get; set; } = DateTime.Now;
    public int? admin_id { get; set; }
    public string user_type { get; set; } = "admin";

    // Navigation properties
    public virtual Admin? Admin { get; set; }
}