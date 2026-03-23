using chat_app.api.Entities;
using Microsoft.AspNetCore.SignalR;

namespace chat_app.api.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IDictionary<string, UserConnection> _userConnections;

        public ChatHub(IDictionary<string, UserConnection> userConnections)
        {
            _userConnections = userConnections;
        }

        public async Task JoinRoom(string userName)
        {
            var now = DateTime.UtcNow;

            _userConnections[Context.ConnectionId] = new UserConnection
            {
                Name = userName,
                JoinedAt = now
            };

            await Clients.All.SendAsync("ReceiveMessage", new
            {
                from = "System",
                text = $"User \"{userName}\" has joined the chat.",
                sentAt = now,
                isIncoming = true
            });

            await SendConnectedUsers();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_userConnections.TryGetValue(Context.ConnectionId, out var userConnection))
            {
                _userConnections.Remove(Context.ConnectionId);

                await Clients.All.SendAsync("ReceiveMessage", new
                {
                    from = "System",
                    text = $"User \"{userConnection.Name}\" has left the chat.",
                    sentAt = DateTime.UtcNow,
                    isIncoming = true
                });

                await SendConnectedUsers();
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task SendMessage(string message)
        {
            if (_userConnections.TryGetValue(Context.ConnectionId, out var userConnection))
            {
                var now = DateTime.UtcNow;

                // Send to sender
                await Clients.Caller.SendAsync("ReceiveMessage", new
                {
                    from = userConnection.Name,
                    text = message,
                    sentAt = now,
                    isIncoming = false
                });

                // Send to others
                await Clients.AllExcept(Context.ConnectionId).SendAsync("ReceiveMessage", new
                {
                    from = userConnection.Name,
                    text = message,
                    sentAt = now,
                    isIncoming = true
                });
            }
        }

        public async Task SendConnectedUsers()
        {
            var users = _userConnections.Select(u => new
            {
                name = u.Value.Name,
                joinedAt = u.Value.JoinedAt
            })
            .OrderByDescending(u => u.joinedAt);

            await Clients.All.SendAsync("ReceiveConnectedUsers", users);
        }
    }
}