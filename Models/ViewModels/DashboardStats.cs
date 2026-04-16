namespace AmandlaLockerSystem.Models.ViewModels;

public record DashboardStats(
    int TotalLockers,
    int AssignedLockers,
    int AvailableLockers,
    int MaintenanceLockers,
    int WaitingListCount,
    int PendingConfirmations
);