namespace AmandlaLockerSystem.Models;

public class ParentStudent
{
    public string ParentID { get; set; } = string.Empty;
    public string StudentNo { get; set; } = string.Empty;

    // Navigation properties
    public virtual Parent? Parent { get; set; }
    public virtual Student? Student { get; set; }
}