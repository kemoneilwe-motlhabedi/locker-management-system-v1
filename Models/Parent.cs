namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class Parent
{
    [Key]
    public string ParentID { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string? Email { get; set; }
    public string? MobileNo { get; set; }
    public string? Address { get; set; }
    public string Password { get; set; } = string.Empty;

    // Navigation properties
    public virtual ICollection<ParentStudent> ParentStudents { get; set; } = new List<ParentStudent>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}