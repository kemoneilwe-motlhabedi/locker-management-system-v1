namespace AmandlaLockerSystem.Models.ViewModels;

public record RegisterParentRequest(
 string ParentId,
    string Email,
    string Password,
    string Name,
    string Surname,
    string MobileNo,
    string Address  // Added address
);