namespace AmandlaLockerSystem.Models.ViewModels;

public record AddLockerRequest(
    string Location,
    string Size,
    string Status
);