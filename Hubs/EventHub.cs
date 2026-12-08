
using Microsoft.AspNetCore.SignalR;
using EventSignup.Data;
using Microsoft.EntityFrameworkCore;

namespace EventSignup.Hubs
{
    public class EventHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public EventHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task JoinEventGroup(int eventId)
        {
            var eventExists = await _context.Events
                .AnyAsync(e => e.Id == eventId);

            if (!eventExists)
            {
                return;
            }

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                $"event-{eventId}");
        }

        public async Task LeaveEventGroup(int eventId)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                $"event-{eventId}");
        }
    }
}
