using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ReviewService.Hubs
{// the OnConnectedAsync() methods runs only when a client is connected to the hub
    [Authorize(Roles = "Admin")]
    public class ReviewHub : Hub// A Hub is a class provided by SignalR that allows the backend and frontend to communicate with each other in real time.
    {// we can make group of users and group of admins and manage the notification to which group to send
        public override async Task OnConnectedAsync()// It automatically executes whenever a client successfully connects to the Hub.
        {// The [Authorize(Roles = "Admin")] attribute ensures that only users with the "Admin" role can access this Hub. If a user without the "Admin" role tries to connect, they will be denied access.
        // we don't need to call OnConnectedAsync() manually from React.
        // SignalR allows us to organize connected clients into groups.
            await Groups.AddToGroupAsync(Context.ConnectionId, "admins");// Every SignalR connection gets a unique connection ID.
            await base.OnConnectedAsync();// calling the OnConnectedAsync() method, it is the base method
        }
    }
}