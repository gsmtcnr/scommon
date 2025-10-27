using Microsoft.AspNetCore.SignalR;

namespace InterviewAI.Hubs;

public class InterviewHub : Hub
{
    private readonly ILogger<InterviewHub> _logger;

    public InterviewHub(ILogger<InterviewHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinInterview(string interviewId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, interviewId);
        _logger.LogInformation("Client {ConnectionId} joined interview {InterviewId}", Context.ConnectionId, interviewId);
    }

    public async Task LeaveInterview(string interviewId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, interviewId);
        _logger.LogInformation("Client {ConnectionId} left interview {InterviewId}", Context.ConnectionId, interviewId);
    }

    public async Task SendMessage(string interviewId, string sender, string message)
    {
        await Clients.Group(interviewId).SendAsync("ReceiveMessage", sender, message, DateTime.UtcNow);
        _logger.LogInformation("Message sent to interview {InterviewId} from {Sender}", interviewId, sender);
    }

    public async Task NotifyInterviewStatus(string interviewId, string status)
    {
        await Clients.Group(interviewId).SendAsync("InterviewStatusChanged", status);
        _logger.LogInformation("Interview {InterviewId} status changed to {Status}", interviewId, status);
    }
}
