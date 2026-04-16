namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;

public class Admin
{
    [Key]
    public int AdminID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}