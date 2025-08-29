using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Models;
using Repository.IRepository;

namespace APIService.Services;

public class TokenService
{
    private readonly string _audience;
    private readonly string _issuer;
    private readonly string _secretKey;

    public TokenService(IUserRepository userRepository, IConfiguration configuration, IAdminRepository adminRepository)
    {
        _secretKey = configuration["Jwt:SecretKey"];
        _issuer = configuration["Jwt:Issuer"];
        _audience = configuration["Jwt:Audience"];
    }

    public async Task<string> CreateUserTokenAsync(User user)
    {
        if (user == null) return null;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, "User"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("img",
                user.ProfilePicture ??
                "https://containerforimage.blob.core.windows.net/img-moc/ef2f1bc4-a0c9-4b2d-ab48-1e1c8d95544f.jpg"),
            new("student", (bool)user.IsAlumni ? "alumni" : "student")
        };

        var identity = new ClaimsIdentity(claims, "AuthType");
        var principal = new ClaimsPrincipal(identity);

        return GenerateToken(claims);
    }

    public async Task<string> CreateAdminTokenAsync(Admin admin)
    {
        if (admin == null) return null;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
            new(ClaimTypes.Name, admin.FullName),
            new(ClaimTypes.Role, admin.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("img",
                admin.ProfilePicture ??
                "https://containerforimage.blob.core.windows.net/img-moc/ef2f1bc4-a0c9-4b2d-ab48-1e1c8d95544f.jpg")
        };

        var identity = new ClaimsIdentity(claims, "AuthType");
        var principal = new ClaimsPrincipal(identity);

        return GenerateToken(claims);
    }

    private string GenerateToken(IEnumerable<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            _issuer,
            _audience,
            claims,
            expires: DateTime.Now.AddHours(1),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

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
}