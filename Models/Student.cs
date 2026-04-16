namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class Student
{
    [Key]
    public string StudentNo { get; set; } = string.Empty;
    public string? GradeNo { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public int? LockerID { get; set; }

    // Navigation properties
    public virtual Grade? Grade { get; set; }
    public virtual Locker? Locker { get; set; }
    public virtual ICollection<ParentStudent> ParentStudents { get; set; } = new List<ParentStudent>();
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}