using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using ClientService.DTO;
using ClientService.Models;
using ClientService.Services;
using Microsoft.AspNetCore.SignalR;

namespace ClientService.Hubs;

public class ChatHub : Hub
{
    private static readonly Dictionary<string, string> _activeAudioCalls = new();
    private static readonly ConcurrentDictionary<string, HashSet<string>> _userConnections = new();
    private static readonly object _lockObject = new();
    private readonly ApiResponse _apiResponse;
    private readonly ApiService _apiService;

    private readonly ConnectionService _connectionService;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(ILogger<ChatHub> logger, ConnectionService connectionService, ApiResponse apiResponse,
        ApiService apiService)
    {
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

        _logger.LogInformation($"Người dùng {parsedUserId} kết nối với ConnectionId: {Context.ConnectionId}");

        _connectionService.AddConnection(parsedUserId, Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception exception)
    {
        var userId = int.Parse(Context.UserIdentifier);

        var connectionId = Context.ConnectionId;

        var removed = _connectionService.Remove(userId, connectionId);

        if (removed)
        {
            CleanupStaleCalls(userId.ToString());

            _logger.LogInformation($"Người dùng {userId} đã ngắt kết nối với ConnectionId: {connectionId}");
        }
        else
        {
            _logger.LogWarning($"Người dùng {userId} không tìm thấy ConnectionId: {connectionId} để ngắt kết nối.");
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessageToUser(int nguoiNhan, string message, long? replyToMessageId = null)
    {
        _logger.LogInformation($"Nguoi Nhan: {nguoiNhan}, Message: {message}");

        try
        {
            var nguoiGui = Context.UserIdentifier;
            if (string.IsNullOrEmpty(nguoiGui))
                throw new HubException("Người gửi không thể xác định. Vui lòng đăng nhập lại!");

            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogWarning("Tin nhắn là null hoặc chỉ chứa khoảng trắng!");
                return;
            }

            _logger.LogInformation($"Đang gửi tin nhắn từ {nguoiGui} đến {nguoiNhan}");

            var messageRequest = new ChatDTO
            {
                senderId = long.Parse(nguoiGui),
                receiverId = nguoiNhan,
                content = message,
                ReplyToMessageId = replyToMessageId
            };
            _logger.LogInformation($"Người gửi: {nguoiGui}, Người nhận: {nguoiNhan}, Nội dung: {message}");

            var response = await _apiService.PostAsync("api/Chat/AddMessages", messageRequest);
            var connectionsNguoiGui = _connectionService.GetConnections(Convert.ToInt32(nguoiGui));
            var connectionsNguoiNhan = _connectionService.GetConnections(nguoiNhan);

            _logger.LogInformation(
                $"Kết nối người gửi: {string.Join(", ", connectionsNguoiGui)}, Kết nối người nhận: {string.Join(", ", connectionsNguoiNhan)}");

            var allConnections = new List<string>();

            // Nếu có kết nối cho người gửi, thêm vào danh sách
            if (connectionsNguoiGui.Any())
            {
                _logger.LogInformation("Đã tìm thấy kết nối cho người gửi.");
                allConnections.AddRange(connectionsNguoiGui);
            }
            else
            {
                _logger.LogWarning("Không tìm thấy kết nối cho người gửi.");
            }

            // Nếu có kết nối cho người nhận, thêm vào danh sách
            if (connectionsNguoiNhan.Any())
            {
                _logger.LogInformation("Đã tìm thấy kết nối cho người nhận.");
                allConnections.AddRange(connectionsNguoiNhan);
            }
            else
            {
                _logger.LogWarning("Không tìm thấy kết nối cho người nhận.");
            }

            // Kiểm tra nếu có kết nối hợp lệ để gửi tin nhắn
            // Kiểm tra nếu có kết nối hợp lệ để gửi tin nhắnLikeMessage
            if (allConnections.Any())
            {
                var json = await response.Content.ReadAsStringAsync();
                var messageObj = JsonSerializer.Deserialize<ChatDTO>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
// Gửi object message về client
                await Clients.Clients(allConnections).SendAsync("ReceiveMessage", nguoiGui, messageObj);
            }
            //  await Clients.Clients(allConnections).SendAsync("ReceiveMessage", nguoiGui, message); 
            //   await Clients.Clients(allConnections).SendAsync("ReceiveMessage", response);
            else
            {
                _logger.LogWarning("Không có kết nối nào hợp lệ để gửi tin nhắn.");
            }
        }
        catch (HubException hubEx)
        {
            _logger.LogError(hubEx, "Lỗi Hub: {Message}", hubEx.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi không mong đợi trong SendMessageToUser");

            throw new HubException("Có lỗi xảy ra khi gửi tin nhắn. Vui lòng thử lại sau.");
        }
    }

    public async Task EditMessage(long messageId, string newContent, long receiverId)
    {
        _logger.LogInformation($"Editing message {messageId} for receiver {receiverId} with new content: {newContent}");
        await Clients.User(receiverId.ToString()).SendAsync("MessageEdited", messageId, newContent);
        await Clients.Caller.SendAsync("MessageEdited", messageId, newContent);
    }

    private bool IsUserInCall(string userId)
    {
        lock (_lockObject)
        {
            // Kiểm tra xem user có là người gọi không
            if (_activeAudioCalls.ContainsKey(userId))
                return true;

            // Kiểm tra xem user có là người nhận không
            if (_activeAudioCalls.Values.Contains(userId))
                return true;

            return false;
        }
    }

    public async Task InitiateAudioCall(int receiverId)
    {
        try
        {
            var callerId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(callerId))
            {
                _logger.LogWarning("Caller ID is null or empty");
                throw new HubException("Not identified caller!");
            }

            _logger.LogInformation($"Initiating call from {callerId} to {receiverId}");
            if (IsUserInCall(receiverId.ToString()))
            {
                _logger.LogWarning($"Receiver {receiverId} is already in a call");
                throw new HubException("User busy!");
            }

            // Kiểm tra người gọi có đang trong cuộc gọi không 
            if (IsUserInCall(callerId))
            {
                _logger.LogWarning($"Caller {callerId} is already in a call");
                throw new HubException("You are already in a call!");
            }

            // Clean up any stale calls
            CleanupStaleCalls(callerId);
            CleanupStaleCalls(receiverId.ToString());

            lock (_lockObject)
            {
                // Check if caller is already in a call
                if (_activeAudioCalls.ContainsKey(callerId))
                {
                    _logger.LogWarning($"Caller {callerId} is already in a call");
                    throw new HubException("You are already in a call!");
                }

                var receiverInCall =
                    _activeAudioCalls.ContainsKey(receiverId.ToString()) // receiver là người gọi cuộc khác
                    || _activeAudioCalls.Values.Contains(receiverId.ToString()); // receiver đang được gọi

                if (receiverInCall)
                {
                    _logger.LogWarning($"Receiver {receiverId} is already in a call");
                    throw new HubException("User is busy!");
                }

                // Save call state - IMPORTANT: Store receiverId as string for consistency
                _activeAudioCalls[callerId] = receiverId.ToString();
                _logger.LogInformation($"Call state saved: {callerId} -> {receiverId}");
            }

            // Check if receiver is online
            var receiverConnections = _connectionService.GetConnections(receiverId);
            if (!receiverConnections.Any())
            {
                // Clean up the call we just saved since receiver is offline
                lock (_lockObject)
                {
                    _activeAudioCalls.Remove(callerId);
                }

                throw new HubException("User is offline or not available for call");
            }

            var messageRequest = new ChatDTO
            {
                senderId = long.Parse(callerId),
                receiverId = receiverId,
                content = "📞 The call ended"
            };
            var response = await _apiService.PostAsync("api/Chat/AddMessages", messageRequest);

            // Get caller info for display
            // string callerName = $"User {callerId}"; // You might want to get actual name from database
            var userSendInvite = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{callerId}");
            var callerName = userSendInvite.Result.FullName;
            // Send call notification to all receiver connections
            foreach (var connection in receiverConnections)
            {
                await Clients.Client(connection).SendAsync("IncomingAudioCall", callerId, callerName);
                _logger.LogInformation($"Call notification sent to connection: {connection}");
            }

            _logger.LogInformation($"Call initiation completed: {callerId} -> {receiverId}");
        }
        catch (HubException)
        {
            // Re-throw HubExceptions as-is
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Unexpected error initiating audio call to {receiverId}");
            throw new HubException("Unable to initiate call!");
        }
    }

    public async Task LikeMessage(long messageId)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
            throw new HubException("Not identified user!");

        // Gọi API backend để like message
        var likeRequest = new { MessageId = messageId };
        var response = await _apiService.PutAsync("api/Chat/LikeMessage", likeRequest);

        // Lấy danh sách kết nối của người gửi và người nhận (nếu muốn realtime cho cả 2)
        // Hoặc chỉ cần gửi cho tất cả client
        await Clients.All.SendAsync("MessageLiked", messageId, true);
    }

    // Gọi API backend để unlike message
    // Cần truyền messageId để xác định message nào được unlike
    // Cũng có thể gửi thông báo cho tất cả client để cập nhật trạng thái like
    // Nếu cần gửi thông báo cho người gửi và người nhận, có thể lấy danh sách
    // kết nối của họ từ ConnectionService và gửi thông báo đến các kết nối đó
    // Nếu không cần gửi thông báo, chỉ cần gọi API backend để unlike message là đủ
    // Ví dụ:
    // Gọi API backend để unlike message
    // Cần truyền messageId để xác định message nào được unlike
    // Cũng có thể gửi thông báo cho tất cả client để cập nhật trạng thái like
    public async Task UnlikeMessage(long messageId)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
            throw new HubException("Not identified user!");

        var unlikeRequest = new { MessageId = messageId };
        var response = await _apiService.PutAsync("api/Chat/UnlikeMessage", unlikeRequest);

        await Clients.All.SendAsync("MessageLiked", messageId, false);
    }

    private void CleanupStaleCalls(string userId)
    {
        lock (_lockObject)
        {
            if (_activeAudioCalls.ContainsKey(userId))
            {
                _activeAudioCalls.Remove(userId);
                _logger.LogInformation($"Cleaned up stale call for user {userId}");
            }

            // Also remove if user is a receiver in any call
            var staleCall = _activeAudioCalls.FirstOrDefault(x => x.Value == userId);
            if (!string.IsNullOrEmpty(staleCall.Key))
            {
                _activeAudioCalls.Remove(staleCall.Key);
                _logger.LogInformation($"Cleaned up stale call where user {userId} was receiver");
            }
        }
    }

    public async Task AcceptAudioCall(string callerId)
    {
        try
        {
            var receiverId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(receiverId))
            {
                _logger.LogError("Receiver ID is null or empty");
                throw new HubException("Not identified receiver!");
            }

            if (string.IsNullOrEmpty(callerId))
            {
                _logger.LogError("Caller ID is null or empty");
                throw new HubException("Not identified caller!");
            }

            _logger.LogInformation($"Attempting to accept call from {callerId} to {receiverId}");

            lock (_lockObject)
            {
                // Log current active calls for debugging
                _logger.LogInformation(
                    $"Current active calls: {string.Join(", ", _activeAudioCalls.Select(x => $"{x.Key}->{x.Value}"))}");

                if (!_activeAudioCalls.TryGetValue(callerId, out var savedReceiverId))
                {
                    _logger.LogWarning($"No active call found for caller {callerId}");
                    throw new HubException("Call does not exist!");
                }

                if (savedReceiverId != receiverId)
                {
                    _logger.LogWarning($"Receiver mismatch. Expected: {savedReceiverId}, Actual: {receiverId}");
                    throw new HubException("Call is not for you!");
                }

                _logger.LogInformation($"Call validation successful: {callerId} -> {receiverId}");
            }

            // Get caller connections
            var callerConnections = _connectionService.GetConnections(int.Parse(callerId));
            if (!callerConnections.Any())
            {
                _logger.LogWarning($"No connections found for caller {callerId}");
                // Don't throw error here, caller might have disconnected briefly
            }
            else
            {
                _logger.LogInformation($"Found {callerConnections.Count()} connections for caller {callerId}");
                await Clients.Clients(callerConnections).SendAsync("CallAccepted", receiverId);
                _logger.LogInformation($"Call accepted notification sent to caller {callerId}");
            }
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, $"Invalid caller ID format: {callerId}");
            throw new HubException("Caller ID is not valid!");
        }
        catch (HubException)
        {
            // Re-throw HubExceptions as-is
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                $"Unexpected error in AcceptAudioCall. CallerId: {callerId}, ReceiverId: {Context.UserIdentifier}");
            throw new HubException("Unexpected error occurred while accepting call!");
        }
    }

    public async Task EndCall(string otherUserId)
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId)) throw new HubException("Không xác định được người dùng!");

            lock (_lockObject)
            {
                _activeAudioCalls.Remove(userId);
                _activeAudioCalls.Remove(otherUserId);
            }

            var otherUserConnections = _connectionService.GetConnections(int.Parse(otherUserId));
            if (otherUserConnections.Any())
            {
                await Clients.Clients(otherUserConnections).SendAsync("CallEnded");
                _logger.LogInformation($"Call ended notification sent to {otherUserId}");
            }

            _logger.LogInformation($"Call ended between {userId} and {otherUserId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ending call");
            throw new HubException("Unable to end call!");
        }
    }

    public async Task SendOffer(object offer)
    {
        try
        {
            var callerId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(callerId)) throw new HubException("Not identified caller!");

            lock (_lockObject)
            {
                if (!_activeAudioCalls.TryGetValue(callerId, out var receiverId))
                    throw new HubException("Call does not exist!");

                var receiverConnections = _connectionService.GetConnections(int.Parse(receiverId));
                if (receiverConnections.Any())
                {
                    Clients.Clients(receiverConnections).SendAsync("ReceiveOffer", offer);
                    _logger.LogInformation($"Offer sent from {callerId} to {receiverId}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending offer");
            throw new HubException("Unable to send offer!");
        }
    }

    public async Task SendAnswer(object answer)
    {
        try
        {
            var receiverId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(receiverId)) throw new HubException("Not identified receiver!");

            // Find the caller
            string callerId = null;
            lock (_lockObject)
            {
                var call = _activeAudioCalls.FirstOrDefault(x => x.Value == receiverId);
                if (!string.IsNullOrEmpty(call.Key)) callerId = call.Key;
            }

            if (string.IsNullOrEmpty(callerId)) throw new HubException("Call does not exist!");

            var callerConnections = _connectionService.GetConnections(int.Parse(callerId));
            if (callerConnections.Any())
            {
                await Clients.Clients(callerConnections).SendAsync("ReceiveAnswer", answer);
                _logger.LogInformation($"Answer sent from {receiverId} to {callerId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending answer");
            throw new HubException("Không thể gửi answer!");
        }
    }

    public async Task SendIceCandidate(object candidate)
    {
        try
        {
            var senderId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(senderId)) throw new HubException("Not identified sender!");

            // Find the other party in the call
            string otherUserId = null;
            lock (_lockObject)
            {
                // Check if sender is caller
                if (_activeAudioCalls.TryGetValue(senderId, out var receiverId))
                {
                    otherUserId = receiverId;
                }
                else
                {
                    // Check if sender is receiver
                    var call = _activeAudioCalls.FirstOrDefault(x => x.Value == senderId);
                    if (!string.IsNullOrEmpty(call.Key)) otherUserId = call.Key;
                }
            }

            if (string.IsNullOrEmpty(otherUserId)) throw new HubException("Call does not exist!");

            var otherUserConnections = _connectionService.GetConnections(int.Parse(otherUserId));
            if (otherUserConnections.Any())
            {
                await Clients.Clients(otherUserConnections).SendAsync("ReceiveIceCandidate", candidate);
                _logger.LogInformation($"ICE candidate sent from {senderId} to {otherUserId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending ICE candidate");
            throw new HubException("Unable to send ICE candidate!");
        }
    }

    public async Task SendMessageToGroup(int groupId, string message)
    {
        try
        {
            var senderId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(senderId))
                throw new HubException("Not identified sender");

            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogWarning("Message is empty or whitespace");
                return;
            }

            _logger.LogInformation($"Sending message to group {groupId} from user {senderId}");

            var requestWrapper = new
            {
                SenderId = long.Parse(senderId),
                GroupId = groupId,
                Content = message,
                IsGroupMessage = true
            };

            // Gọi API với request đã được bọc
            var response = await _apiService.PostAsync("api/Chat/AddMessagesGroup", requestWrapper);

            if (response == null) throw new HubException("Unable to save message");

            // Đọc response
            var json = await response.Content.ReadAsStringAsync();
            _logger.LogInformation($"API Response: {json}");

            // Kiểm tra xem response có phải là lỗi không
            if (response.StatusCode != HttpStatusCode.OK)
            {
                _logger.LogError("API returned error: {Response}", json);
                throw new HubException($"API returned error: {response.StatusCode}");
            }

            // Deserialize response JSON
            var messageObj = JsonSerializer.Deserialize<ChatDTO>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (messageObj == null) throw new HubException("Unable to read API response");

            // Get list of group members
            var membersResponse =
                await _apiService.GetAsync<ResponseDTO<List<GroupMemberDTO>>>("api/GroupMember/list-member/" + groupId);
            var members = membersResponse?.Result;

            if (members == null)
            {
                _logger.LogWarning($"No members found for group {groupId}");
                return;
            }

            if (membersResponse == null)
            {
                _logger.LogWarning($"No members found for group {groupId}");
                return;
            }

            // Send message to all connected group members
            var tasks = new List<Task>();
            foreach (var member in membersResponse.Result)
            {
                var memberConnections = _connectionService.GetConnections(Convert.ToInt32(member.UserId));
                if (memberConnections.Any())
                    tasks.Add(Clients.Clients(memberConnections)
                        .SendAsync("ReceiveGroupMessage", int.Parse(senderId), messageObj));
            }

            await Task.WhenAll(tasks);
            _logger.LogInformation($"Message sent to all members in group {groupId}");
        }
        catch (JsonException jsonEx)
        {
            _logger.LogError(jsonEx, "Error parsing API response");
            throw new HubException("Lỗi khi xử lý phản hồi từ API");
        }
        catch (HubException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending group message");
            throw new HubException("Có lỗi xảy ra khi gửi tin nhắn nhóm");
        }
    }
}