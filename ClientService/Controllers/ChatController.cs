using ClientService.DTO;
using ClientService.Models;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class ChatController : Controller
{
    private readonly ApiService _apiService;
    private readonly ILogger<ChatController> _logger;
    private readonly TokenHelper _tokenHelper;


    public ChatController(ApiService apiService, TokenHelper tokenHelper, ILogger<ChatController> logger)
    {
        _apiService = apiService;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    public int GetUserId()
    {
        var currentUserId = _tokenHelper.GetUserIdentifier();
        _logger.LogInformation($"Raw user ID from token: {currentUserId}");

        // Check cookie directly
        var token = HttpContext.Request.Cookies["AuthToken"];
        _logger.LogInformation($"Auth token exists: {!string.IsNullOrEmpty(token)}");

        if (currentUserId == "0") _logger.LogWarning("User ID is 0 - possible authentication issue");
        // Consider redirecting to login
        // return RedirectToAction("Login", "Account");
        return Convert.ToInt32(currentUserId);
    }

    public async Task<List<User>> GetUserWhoMessages()
    {
        try
        {
            var users = await _apiService.GetAsync<List<User>>("api/Chat/GetUsersWhoMessagedWithMe");
            return users ?? new List<User>();
        }
        catch (Exception e)
        {
            return new List<User>();
        }
    }


    public async Task<List<Message>> GetMessages(long recieverId)
    {
        try
        {
            if (recieverId == 0)
            {
                Console.WriteLine("No receiver selected, returning empty message list");
                return new List<Message>();
            }

            var messageList = await _apiService.GetAsync<List<Message>>($"api/Chat/{recieverId}");
            if (messageList != null) return messageList;

            Console.WriteLine("No messages found");
            return new List<Message>();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }

        return new List<Message>();
    }


    public async Task<User> GetUser(long userId)
    {
        try
        {
            var user = await _apiService.GetAsync<ResponseDTO<User>>($"api/User/profile/{userId}");
            _logger.LogInformation("GetUser called with userId: " + user.Result);
            if (user.IsSuccess) return user.Result;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }

        return new User();
    }

    public async Task<IActionResult> Index(long recieverID)
    {
        var chatDto = new ChatDTO();
        chatDto.users = await GetUserWhoMessages();
        chatDto.messages = await GetMessages(recieverID);
        chatDto.receiverId = Convert.ToInt32(recieverID);
        chatDto.senderId = GetUserId();
        if (chatDto.senderId == 0)
        {
            _logger.LogWarning("Sender ID is 0 - possible authentication issue");
            return RedirectToAction("Authorize", "Error");
        }

        if (recieverID == 0)
        {
            _logger.LogInformation("No receiver selected, showing chat with myself");
            chatDto.user = null;
        }
        else
        {
            chatDto.user = await GetUser(recieverID);
        }

        _logger.LogInformation("Chat Index method called with nguoi gui : " + chatDto.senderId);
        if (recieverID > 0) chatDto.user = await GetUser(recieverID);
        return View(chatDto);
    }
}