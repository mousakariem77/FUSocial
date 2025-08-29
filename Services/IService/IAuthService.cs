using Models;

namespace Services.IService;

public interface IAuthService
{
    Task<User> UserLogin(string username, string password);

    Task<Admin> AdminLogin(string username, string password);

    Task UserLogout(long userId);

    Task AdminLogout(long adminId);

    Task<User> Register(User user);

    Task UpdatePassword(int id, string password);

    Task RecoverPasswordService(string email);

    Task RecoverPasswordAdminService(string email);

    Task<User> GetUserByEmailService(string email);

    Task SoftDeleteUserAsync(int userId);
}