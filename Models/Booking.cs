namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class Booking
{
    [Key]
    public int BookingID { get; set; }
    public string? StudentID { get; set; }
    public int? LockerID { get; set; }
    public DateTime BookingDate { get; set; } = DateTime.Now;
    public string? Status { get; set; }

    // Navigation properties
    public virtual Student? Student { get; set; }
    public virtual Locker? Locker { get; set; }
}