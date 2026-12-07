using Microsoft.AspNetCore.SignalR;

namespace Notification.Service.Hubs;

public class QueueHub : Hub
{
    public async Task WatchQueue(int doctorId)
    {
        if (doctorId < 1 || doctorId > 3)
        {
            throw new HubException("Bác sĩ không hợp lệ.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"queue:doctor:{doctorId}");
    }

    public async Task StopWatchingQueue(int doctorId)
    {
        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            $"queue:doctor:{doctorId}");
    }
}