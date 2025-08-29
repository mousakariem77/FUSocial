using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.SignalR;

namespace ClientService.Services;

public class CustomUserIdProvider : IUserIdProvider
{
    private readonly ILogger<CustomUserIdProvider> _logger;

    public CustomUserIdProvider(ILogger<CustomUserIdProvider> logger)
    {
        _logger = logger;
    }

    public string? GetUserId(HubConnectionContext connection)
    {
        try
        {
            var httpContext = connection.GetHttpContext();
            var token = httpContext?.Request.Cookies["AuthToken"];

            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("No auth token found in cookies");
                return null;
            }

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);

            var userIdClaim = jwtToken.Claims.FirstOrDefault(c =>
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");

            if (userIdClaim == null)
            {
                _logger.LogWarning("UserId claim not found in token");
                return null;
            }

            _logger.LogInformation($"Found userId: {userIdClaim.Value}");
            return userIdClaim.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user ID from token");
            return null;
        }
    }
}