namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class Locker
{
    [Key]
    public int LockerID { get; set; }
    public string? Location { get; set; }
    public string? Size { get; set; }
    public string? Status { get; set; }

    // Navigation properties
    public virtual ICollection<Student> Students { get; set; } = new List<Student>();
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}