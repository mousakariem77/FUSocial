using System.Security.Claims;

namespace ClientService.Utils.Helpers;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public static string GetFullName(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Name)?.Value;
    }

    public static string GetRole(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Role)?.Value;
    }

    public static string GetUserType(this ClaimsPrincipal user)
    {
        return user.FindFirst("student")?.Value;
    }

    public static string GetAvatar(this ClaimsPrincipal user)
    {
        return user.FindFirst("img")?.Value;
    }
}