using Microsoft.AspNetCore.SignalR;

namespace Notification.Service.Hubs;

public class QueueHub : Hub
{
    public async Task WatchQueue(int doctorId, string date)
    {
        if (doctorId < 1)
        {
            throw new HubException("Bác sĩ không hợp lệ.");
        }

        if (!DateOnly.TryParseExact(
                date,
                "yyyy-MM-dd",
                out var appointmentDate))
        {
            throw new HubException("Ngày khám không hợp lệ.");
        }

        var groupName =
            $"queue:doctor:{doctorId}:date:{appointmentDate:yyyy-MM-dd}";

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName);
    }

    public async Task StopWatchingQueue(int doctorId, string date)
    {
        if (doctorId < 1)
        {
            return;
        }

        if (!DateOnly.TryParseExact(
                date,
                "yyyy-MM-dd",
                out var appointmentDate))
        {
            return;
        }

        var groupName =
            $"queue:doctor:{doctorId}:date:{appointmentDate:yyyy-MM-dd}";

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            groupName);
    }
}