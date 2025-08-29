// using FUSocial.Services;
// using Library.Models;
// using Library.Repository.Interface;
// using Microsoft.AspNetCore.SignalR;
//
// namespace FUSocial.Hub;
//
// public class NotificationHub : Microsoft.AspNetCore.SignalR.Hub
// {
//     private readonly ConnectionService _connectionService;
//     private readonly ILogger<NotificationHub> _logger;
//     private readonly INotificationRepository _notificationRepository;
//     private readonly IPostRepository _postRepository;
//     private readonly IUserRepository _userRepository;
//
//     public NotificationHub(ILogger<NotificationHub> logger, IUserRepository userRepository,
//         INotificationRepository notificationRepository, ConnectionService connectionService,
//         IPostRepository postRepository)
//     {
//         _logger = logger;
//         _notificationRepository = notificationRepository;
//         _connectionService = connectionService;
//         _postRepository = postRepository;
//         _userRepository = userRepository;
//     }
//
//     public override Task OnConnectedAsync()
//     {
//         var userId = Context.UserIdentifier;
//
//         var connectionId = Context.ConnectionId;
//         _connectionService.AddConnection(Convert.ToInt32(userId), connectionId);
//         _connectionService.PrintAllConnections();
//         Console.WriteLine($"connectionId của NotiHub: {connectionId} UserId: {userId}");
//         return base.OnConnectedAsync();
//     }
//
//     public async Task SendNotificationToPostOwner(int PostId)
//     {
//         _logger.LogInformation($"id bài viết: {PostId}, Thông báo");
//
//         try
//         {
//             var senderId = Context.UserIdentifier;
//             if (string.IsNullOrEmpty(senderId))
//                 throw new HubException("Người gửi không thể xác định. Vui lòng đăng nhập lại!");
//             _logger.LogInformation($"Đang gửi thông báo từ {senderId} đến chủ bài viết {PostId}");
//
//             var postowner = await _postRepository.GetPostByIdAsync(PostId);
//
//             var userlike = await _userRepository.GetUserByIdAsync(Convert.ToInt32(senderId));
//
//             var notification = await _notificationRepository.AddNotificationAsync(new Notification
//             {
//                 UserId = postowner.UserId,
//                 CreatedAt = DateTime.Now,
//                 Message = userlike.FullName + " đã thích bài viết của bạn",
//                 Type = "Like",
//                 IsRead = false,
//                 ReferenceId = long.Parse(senderId)
//             });
//             var connectionsPostOwner = _connectionService.GetConnections(Convert.ToInt32(postowner.UserId));
//
//             _logger.LogInformation($"Kết nối của chủ bài viết: {string.Join(", ", connectionsPostOwner)}");
//
//             if (connectionsPostOwner.Any())
//             {
//                 _logger.LogInformation("Đã tìm thấy kết nối cho chủ bài viết.");
//                 await Clients.Clients(connectionsPostOwner).SendAsync("ReceiveNotification", notification);
//             }
//             else
//             {
//                 _logger.LogWarning("Không tìm thấy kết nối cho chủ bài viết.");
//             }
//         }
//         catch (HubException hubEx)
//         {
//             _logger.LogError(hubEx, "Lỗi Hub: {Message}", hubEx.Message);
//             throw;
//         }
//         catch (Exception ex)
//         {
//             _logger.LogError(ex, "Lỗi không mong đợi trong SendNotificationToPostOwner");
//
//             throw new HubException("Có lỗi xảy ra khi gửi thông báo. Vui lòng thử lại sau.");
//         }
//     }
//
//
//     public async Task SendNotification(int userId, object notification)
//     {
//         var connectionUser = _connectionService.GetConnections(userId);
//         // await Clients.Clients(connectionUser).SendAsync("ReceiveNoti", notification);
//         await Clients.All.SendAsync("ReceiveNoti", notification);
//     }
//
//     public async Task DeleteNotification(int id)
//     {
//         await _notificationRepository.DeleteNotificationAsync(id);
//         await Clients.All.SendAsync("NotificationDeleted", id);
//     }
// }

