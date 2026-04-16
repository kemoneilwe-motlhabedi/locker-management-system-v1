namespace AmandlaLockerSystem.Models;
using System.ComponentModel.DataAnnotations;
public class Grade
{
    [Key]
    public string GradeNo { get; set; } = string.Empty;
}