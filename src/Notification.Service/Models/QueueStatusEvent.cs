namespace Notification.Service.Models;

public record QueueStatusEvent(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);