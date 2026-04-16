using System.ComponentModel.DataAnnotations;

namespace AmandlaLockerSystem.Models;

public class Payment
{
    [Key]
    public int PaymentID { get; set; }
    public string? ParentID { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    public string? ProofOfPayment { get; set; }
    public string Status { get; set; } = "pending";

    // Navigation properties
    public virtual Parent? Parent { get; set; }
}