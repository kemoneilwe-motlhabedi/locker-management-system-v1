namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class EmailLog
{
    [Key]
    public int EmailLogID { get; set; }
    public string? ParentID { get; set; }
    public string? Email { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
    public DateTime SentDate { get; set; } = DateTime.Now;

    // Navigation properties
    public virtual Parent? Parent { get; set; }
}