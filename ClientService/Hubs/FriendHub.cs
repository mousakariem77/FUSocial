using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using UserDTO = ClientService.DTO.UserDTO;

namespace ClientService.Hubs;

public class FriendHub : Hub
{
    private readonly ApiResponse _apiResponse;
    private readonly ApiService _apiService;
    private readonly ConnectionService _connectionService;
    private readonly ILogger<FriendHub> _logger;
    private IMemoryCache _memoryCache;

    public FriendHub(ILogger<FriendHub> logger, IMemoryCache memoryCache, ConnectionService connectionService,
        ApiService apiService, ApiResponse apiResponse)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _connectionService = connectionService;
        _apiService = apiService;
        _apiResponse = apiResponse;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
        {
            _logger.LogWarning("UserIdentifier is null");
            throw new HubException("User not authenticated");
        }

        var parsedUserId = int.Parse(userId);

        _logger.LogInformation($"User {parsedUserId} connected with ConnectionId: {Context.ConnectionId}");

        _connectionService.AddConnection(parsedUserId, Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public async Task SendFriendRequest(int userId)
    {
        try
        {
            var senderId = Context.UserIdentifier;
            _logger.LogInformation("SignalR SendFriendRequest: {SenderId} -> {UserId}", senderId, userId);

            if (string.IsNullOrEmpty(senderId))
                throw new HubException("Sender cannot be identified. Please log in again!");

            _logger.LogInformation($"Sending notification from {senderId} to receiver {userId}");

            // Get sender information to retrieve name
            var userSendInvite = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{senderId}");
            _logger.LogInformation("Sender info: " + userSendInvite?.Result?.FullName);

            if (userSendInvite?.Result == null)
                throw new HubException("Sender does not exist.");

            // Correct notification logic:
            // - UserId: the receiver of the notification
            // - ReferenceId: sender's ID
            // - Message: use sender's name
            var notification = new NotificationDTO
            {
                UserId = userId, // Receiver
                CreatedAt = DateTime.UtcNow,
                Message = userSendInvite.Result.FullName + " sent you a friend request",
                IsRead = false,
                Type = "Friend",
                ReferenceId = long.Parse(senderId) // Sender ID
            };

            // Save notification to database
            var notify = await _apiService.PostAndReadResponseAsync<NotificationDTO>("api/Notification", notification);
            _logger.LogInformation("Notification created: {NotificationId}", notify?.NotificationId);

            // Send friend request via API with correct sender name
            var friendRequestResult = await _apiService.PostAsync(
                $"api/Friend/send-request?senderId={senderId}&receiverId={userId}&senderName={Uri.EscapeDataString(userSendInvite.Result.FullName)}");
            _logger.LogInformation("Friend request API result: {Result}", friendRequestResult);

            // Send real-time notification to receiver
            var connectionsUser = _connectionService.GetConnections(userId);
            _logger.LogInformation($"Receiver connections: {string.Join(", ", connectionsUser)}");

            if (connectionsUser.Any())
            {
                _logger.LogInformation("Found connections for friend request receiver.");
                await Clients.Clients(connectionsUser).SendAsync("ReceiveRequest", notify, userSendInvite.Result);
            }
            else
            {
                _logger.LogWarning("No connections found for friend request receiver.");
            }
        }
        catch (HubException hubEx)
        {
            _logger.LogError(hubEx, "Hub error: {Message}", hubEx.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in SendFriendRequest");
            throw new HubException("An error occurred while sending notification. Please try again later.");
        }
    }

    public async Task AcceptFriendRequest(int userId, int notificationId)
    {
        try
        {
            var senderId = Context.UserIdentifier;

            Console.WriteLine(userId + " accepted the friend request");
            if (string.IsNullOrEmpty(senderId))
                throw new HubException("Sender cannot be identified. Please log in again!");

            _logger.LogInformation($"Sending notification from {senderId} to receiver {userId} from accept friend");

            var userSendInvite = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{userId}");
            if (userSendInvite.Result == null) throw new HubException("Sender does not exist.");

            var notification = await _apiService.GetAsync<NotificationDTO>($"api/Notification/{notificationId}");
            if (notification == null) throw new HubException("Notification not found.");

            if (notification.ReferenceId.HasValue)
                await _apiService.PutAsync($"api/Friend/accept-request?user1={userId}&user2={notification.UserId}");
            else
                throw new HubException("ReferenceId not found in notification.");

            var friendConnections = _connectionService.GetConnections(userId);

            _logger.LogInformation($"Connections of the friend request sender: {string.Join(", ", friendConnections)}");

            if (friendConnections.Any())
            {
                _logger.LogInformation("Found connections for friend request sender.");
                await Clients.Clients(friendConnections).SendAsync("ReceiveAcceptFriend", userId);
            }
            else
            {
                _logger.LogWarning("No connections found for friend request sender.");
            }
        }
        catch (HubException hubEx)
        {
            _logger.LogError(hubEx, "Hub error: {Message}", hubEx.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in AcceptFriendRequest");
            throw new HubException("An error occurred while processing the request. Please try again later.");
        }
    }

    public async Task RejectFriendRequest(int userId, int notificationId)
    {
        try
        {
            var senderId = Context.UserIdentifier;
            _logger.LogInformation(userId + " rejected the friend request");
            if (string.IsNullOrEmpty(senderId))
                throw new HubException("Sender cannot be identified. Please log in again!");

            _logger.LogInformation(
                $"Sending notification from {senderId} to receiver {userId} from reject friend request");

            var userSendInvite = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{userId}");
            if (userSendInvite.Result == null) throw new HubException("Sender does not exist.");

            var notification = await _apiService.GetAsync<NotificationDTO>($"api/Notification/{notificationId}");
            if (notification == null) throw new HubException("Notification not found.");
            if (notification.ReferenceId.HasValue)
                await _apiService.DeleteAsync($"api/Friend/delete-friend?user1={notification.UserId}&user2={userId}");
            else
                throw new HubException("ReferenceId not found in notification.");
        }
        catch (HubException hubEx)
        {
            _logger.LogError(hubEx, "Hub error: {Message}", hubEx.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in RejectFriendRequest");
            throw new HubException("An error occurred while processing the request. Please try again later.");
        }
    }

    public async Task Unfriend(int userId, int userid)
    {
        try
        {
            var senderId = Context.UserIdentifier;
            Console.WriteLine(userId + " unfriend");
            if (string.IsNullOrEmpty(senderId))
                throw new HubException("Sender cannot be identified. Please log in again!");

            _logger.LogInformation($"Sending notification from {senderId} to receiver {userId} from unfriend action");

            // Additional logic for deleting messages/friendship can be implemented here
        }
        catch (HubException hubEx)
        {
            _logger.LogError(hubEx, "Hub error: {Message}", hubEx.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in Unfriend");
            throw new HubException("An error occurred while processing the request. Please try again later.");
        }
    }
}