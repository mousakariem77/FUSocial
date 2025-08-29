using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ClientService.Services;

public class TokenHelper
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TokenHelper> _logger;

    public TokenHelper(IHttpContextAccessor httpContextAccessor, ILogger<TokenHelper> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public string? getNameNoToken()
    {
        var token = _httpContextAccessor.HttpContext?.Request.Cookies["AuthToken"];
        if (string.IsNullOrEmpty(token)) return null;

        var userId = GetName(token);
        return userId;
    }

    // Các phương thức hiện có
    public int? GetIdFromToken(string token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        try
        {
            var jwtToken = tokenHandler.ReadJwtToken(token);
            var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out var userId)) return userId;
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string GetName(string token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        try
        {
            var jwtToken = tokenHandler.ReadJwtToken(token);
            return jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
        }
        catch
        {
            return null;
        }
    }

    public string GetRole(string token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        try
        {
            var jwtToken = tokenHandler.ReadJwtToken(token);
            return jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
        }
        catch
        {
            return null;
        }
    }

    public bool SetUserIdentifierFromCookie(string cookieName = "AuthToken")
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return false;

            // Lấy token từ cookie
            var token = httpContext.Request.Cookies[cookieName];
            if (string.IsNullOrEmpty(token)) return false;

            // Lấy ID từ token
            var userId = GetIdFromToken(token);
            if (!userId.HasValue) return false;

            // Thiết lập UserIdentifier vào HttpContext.Items
            httpContext.Items["UserIdentifier"] = userId.Value;

            // Thêm thông tin username và role nếu cần
            httpContext.Items["Username"] = GetName(token);
            httpContext.Items["UserRole"] = GetRole(token);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public string GetUserIdentifier()
    {
        try
        {
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["AuthToken"];
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("No auth token found in cookies");
                return "0";
            }

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);

            var userIdClaim = jwtToken.Claims.FirstOrDefault(c =>
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");

            if (userIdClaim == null)
            {
                _logger.LogWarning("No user ID claim found in token");
                return "0";
            }

            _logger.LogInformation($"Found user ID in token: {userIdClaim.Value}");
            return userIdClaim.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user ID from token");
            return "0";
        }
    }

    public int? GetUserIdentifierHuy()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null) return null;

        if (httpContext.Items.TryGetValue("UserIdentifier", out var userIdObj) && userIdObj != null)
            return (int)userIdObj;

        return null;
    }
}