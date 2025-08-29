using Exceptions;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class AuthService : IAuthService
{
    private readonly IAdminRepository _adminRepository;
    private readonly ILogger<AuthService> _logger;
    private readonly IPasswordService _passwordService;
    private readonly ISmtpService _smtpService;
    private readonly IUserRepository _userRepository;

    public AuthService(IUserRepository userRepository, IAdminRepository adminRepository, ILogger<AuthService> logger,
        ISmtpService smtpService, IPasswordService passwordService)
    {
        _smtpService = smtpService;
        _logger = logger;
        _userRepository = userRepository;
        _adminRepository = adminRepository;
        _passwordService = passwordService;
    }

    public async Task<User> UserLogin(string username, string password)
    {
        try
        {
            var user = await _userRepository.GetUserByUsernameAsync(username);

            if (user == null)
            {
                _logger.LogWarning("User login failed: User with username {Username} not found.", username);
                return null;
            }


            if (_passwordService.VerifyPassword(user.Password, password) && user.Username == username)
            {
                await _userRepository.LoginTimeUpdateAsync(user.UserId);
                return user;
            }

            _logger.LogWarning("User login failed: Incorrect password for username {Username}.", username);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while logging in user with username {Username}.", username);
            throw new Exception("Login failed", e);
        }
    }

    public async Task UserLogout(long userId)
    {
        try
        {
            await _userRepository.LogoutTimeUpdateAsync(userId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while logging out admin with ID {adminId}.", userId);
        }
    }

    public async Task AdminLogout(long adminId)
    {
        try
        {
            await _adminRepository.LogoutTimeUpdateAsync(adminId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while logging out admin with ID {adminId}.", adminId);
        }
    }


    public async Task<Admin> AdminLogin(string username, string password)
    {
        try
        {
            var admin = await _adminRepository.GetAdminByUsernameAsync(username);

            if (admin == null)
            {
                _logger.LogWarning("Admin login failed: Admin with username {Username} not found.", username);
                return null;
            }

            if (_passwordService.VerifyPassword(admin.Password, password) && admin.Username == username)
            {
                await _adminRepository.LoginTimeUpdateAsync(admin.AdminId);
                return admin;
            }

            _logger.LogWarning("Admin login failed: Incorrect password for username {Username}.", username);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while logging in admin with username {Username}.", username);
            throw new Exception("Login failed", e);
        }
    }

    public async Task<User> Register(User user)
    {
        try
        {
            // Kiểm tra email
            var existingUser = await _userRepository.GetUserByEmailAsync(user.Email);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration failed: User with email {Email} already exists.", user.Email);
                throw new DuplicateEmailException(user.Email);
            }

            // Kiểm tra username
            existingUser = await _userRepository.GetUserByUsernameAsync(user.Username);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration failed: User with username {Username} already exists.", user.Username);
                throw new DuplicateUsernameException(user.Username);
            }

            // Tạo user mới
            user.Password = _passwordService.HashPassword(user.Password);
            var newUser = await _userRepository.CreateUserAsync(user);
            if (newUser == null)
            {
                _logger.LogError("Registration failed: Error creating user with username {Username}.", user.Username);
                throw new Exception("Register failed");
            }

            // Gửi email chào mừng
            await SendWelcomeEmail(newUser);

            return newUser;
        }
        catch (ArgumentNullException e)
        {
            _logger.LogError(e, "Argument null exception during registration.");
            throw;
        }
        catch (ObjectAlreadyExistsException e)
        {
            _logger.LogError(e, "Object already exists exception during registration.");
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while registering the user with username {Username}.",
                user.Username);
            throw;
        }
    }

    public async Task UpdatePassword(int id, string password)
    {
        try
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
            {
                _logger.LogWarning("User with ID {UserId} not found while updating password.", id);
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            // Mã hóa mật khẩu mới
            password = _passwordService.HashPassword(password);
            await _userRepository.ChangePassAsync(id, password);
            _logger.LogInformation("Password for user with ID {UserId} has been updated successfully.", id);

            // Gửi email thông báo thay đổi mật khẩu
            await SendPasswordChangeNotificationEmail(user);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "User with ID {UserId} not found while updating password.", id);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while updating the password for user with ID {UserId}.", id);
            throw;
        }
    }

    public async Task RecoverPasswordService(string email)
    {
        try
        {
            var user = await _userRepository.GetUserByEmailAsync(email);
            if (user == null)
            {
                _logger.LogWarning("Password recovery failed: User with email {Email} not found.", email);
                throw new KeyNotFoundException();
            }

            var newPassword = _passwordService.GeneratePassword();
            var hashpassword = _passwordService.HashPassword(newPassword);

            await _userRepository.ChangePassAsync(Convert.ToInt32(user.UserId), hashpassword);

            // Gửi email khôi phục mật khẩu
            await SendPasswordRecoveryEmail(user, newPassword);

            _logger.LogInformation("Password recovery email sent to {Email}.", email);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "Email {Email} not found during password recovery.", email);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while recovering password for email {Email}.", email);
            throw;
        }
    }

    public async Task RecoverPasswordAdminService(string email)
    {
        try
        {
            var admin = await _adminRepository.GetAdminByEmailAsync(email);
            if (admin == null)
            {
                _logger.LogWarning("Password recovery failed: admin with email {Email} not found.", email);
                throw new KeyNotFoundException();
            }

            var newPassword = _passwordService.GeneratePassword();
            var hashpassword = _passwordService.HashPassword(newPassword);

            await _adminRepository.ChangePassAsync(Convert.ToInt32(admin.AdminId), hashpassword);

            await SendPasswordRecoveryEmailAdmin(admin, newPassword);

            _logger.LogInformation("Password recovery email sent to {Email}.", email);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "Email {Email} not found during password recovery.", email);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while recovering password for email {Email}.", email);
            throw;
        }
    }

    public async Task<User> GetUserByEmailService(string email)
    {
        try
        {
            var user = await _userRepository.GetUserByEmailAsync(email);
            if (user == null)
            {
                _logger.LogWarning("User with email {Email} not found.", email);
                throw new KeyNotFoundException();
            }

            return user;
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "User with email {Email} not found.", email);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while retrieving user with email {Email}.", email);
            throw;
        }
    }

    public async Task SoftDeleteUserAsync(int userId)
    {
        try
        {
            await _userRepository.SoftDeleteUserAsync(userId);
            _logger.LogInformation("User with ID {UserId} has been soft deleted.", userId);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "User with ID {UserId} not found for soft delete.", userId);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while soft deleting user with ID {UserId}.", userId);
            throw;
        }
    }

    private async Task SendWelcomeEmail(User newUser)
    {
        try
        {
            var subject = "Welcome / Chào mừng đến với hệ thống";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #FF9800; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .user-info {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #FF9800; }}
                    .welcome-msg {{ background: #e8f5e8; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #4CAF50; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .highlight {{ color: #FF9800; font-weight: bold; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🎉 Welcome</h1>
                        <h2>🎉 Chào mừng bạn</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {newUser.FullName ?? newUser.Username},</h3>
                        <p>Welcome to our platform! Your account has been <span class=""highlight"">successfully created</span>.</p>
                        
                        <h3>Xin chào {newUser.FullName ?? newUser.Username},</h3>
                        <p>Chào mừng bạn đến với nền tảng của chúng tôi! Tài khoản của bạn đã được <span class=""highlight"">tạo thành công</span>.</p>
                        
                        <div class=""user-info"">
                            <h4>👤 Account Details / Thông tin tài khoản:</h4>
                            <p><strong>Username / Tên đăng nhập:</strong> {newUser.Username}</p>
                            <p><strong>Email:</strong> {newUser.Email}</p>
                            <p><strong>Registration Date / Ngày đăng ký:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                        </div>
                        
                        <div class=""welcome-msg"">
                            <p><strong>🚀 Ready to get started?</strong><br>
                            You can now log in and explore all the features available on our platform!</p>
                            
                            <p><strong>🚀 Sẵn sàng bắt đầu?</strong><br>
                            Bạn có thể đăng nhập và khám phá tất cả các tính năng trên nền tảng của chúng tôi!</p>
                        </div>
                        
                        <p>Thank you for joining us!<br>
                        Cảm ơn bạn đã tham gia cùng chúng tôi!</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Support Team / Đội ngũ Hỗ trợ<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(newUser.Email, subject, body);
            _logger.LogInformation("Đã gửi email chào mừng đến {Email}.", newUser.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi email chào mừng đến {Email}.", newUser.Email);
            // Không throw exception để không ảnh hưởng đến việc đăng ký
        }
    }

    private async Task SendPasswordChangeNotificationEmail(User user)
    {
        try
        {
            var subject = "Password Changed / Mật khẩu đã được thay đổi";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #9C27B0; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .info-box {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #9C27B0; }}
                    .warning-box {{ background: #fff3cd; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #ffc107; }}
                    .success-box {{ background: #d4edda; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #28a745; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .highlight {{ color: #9C27B0; font-weight: bold; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🔒 Password Changed</h1>
                        <h2>🔒 Mật khẩu đã thay đổi</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {user.FullName ?? user.Username},</h3>
                        <p>Your account password has been <span class=""highlight"">successfully changed</span>.</p>
                        
                        <h3>Xin chào {user.FullName ?? user.Username},</h3>
                        <p>Mật khẩu tài khoản của bạn đã được <span class=""highlight"">thay đổi thành công</span>.</p>
                        
                        <div class=""success-box"">
                            <p><strong>✅ Password Updated / Mật khẩu đã cập nhật</strong></p>
                            <p>Your account is now secured with the new password.<br>
                            Tài khoản của bạn hiện đã được bảo mật với mật khẩu mới.</p>
                        </div>
                        
                        <div class=""info-box"">
                            <h4>📋 Change Details / Chi tiết thay đổi:</h4>
                            <p><strong>Username / Tên đăng nhập:</strong> {user.Username}</p>
                            <p><strong>Change Time / Thời gian thay đổi:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                        </div>
                        
                        <div class=""warning-box"">
                            <p><strong>⚠️ Security Notice / Lưu ý bảo mật:</strong></p>
                            <p>If you did not make this change, please contact us immediately!<br>
                            Nếu bạn không thực hiện thay đổi này, hãy liên hệ ngay với chúng tôi!</p>
                        </div>
                        
                        <p>Thank you for keeping your account secure.<br>
                        Cảm ơn bạn đã giữ tài khoản an toàn.</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Support Team / Đội ngũ Hỗ trợ<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(user.Email, subject, body);
            _logger.LogInformation("Đã gửi email thông báo thay đổi mật khẩu đến {Email}.", user.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi email thông báo thay đổi mật khẩu đến {Email}.", user.Email);
            // Không throw exception để không ảnh hưởng đến việc thay đổi mật khẩu
        }
    }

    private async Task SendPasswordRecoveryEmailAdmin(Admin admin, string newPassword)
    {
        try
        {
            var subject = "Password Recovery / Khôi phục mật khẩu";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #2196F3; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .password-box {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #2196F3; text-align: center; }}
                    .password {{ font-size: 24px; font-weight: bold; color: #2196F3; background: #f0f8ff; padding: 10px; border-radius: 5px; font-family: monospace; }}
                    .warning {{ background: #fff3cd; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #ffc107; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🔑 Password Recovery</h1>
                        <h2>🔑 Khôi phục mật khẩu</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {admin.FullName ?? admin.Username},</h3>
                        <p>We have successfully reset your password as requested.</p>
                        
                        <h3>Xin chào {admin.FullName ?? admin.Username},</h3>
                        <p>Chúng tôi đã khôi phục mật khẩu của bạn theo yêu cầu.</p>
                        
                        <div class=""password-box"">
                            <h4>🔑 Your New Password / Mật khẩu mới:</h4>
                            <div class=""password"">{newPassword}</div>
                        </div>
                        
                        <div class=""warning"">
                            <p><strong>⚠️ Important / Quan trọng:</strong></p>
                            <p>Please change this password immediately after logging in.<br>
                            Vui lòng đổi mật khẩu ngay sau khi đăng nhập.</p>
                        </div>
                        
                        <p><strong>Username / Tên đăng nhập:</strong> {admin.Username}<br>
                        <strong>Recovery Time / Thời gian:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                        
                        <p>If you did not request this, please contact us immediately.<br>
                        Nếu bạn không yêu cầu, hãy liên hệ ngay với chúng tôi.</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Support Team / Đội ngũ Hỗ trợ<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(admin.Email, subject, body);
            _logger.LogInformation("Đã gửi email khôi phục mật khẩu đến {Email}.", admin.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi email khôi phục mật khẩu đến {Email}.", admin.Email);
        }
    }

    private async Task SendPasswordRecoveryEmail(User user, string newPassword)
    {
        try
        {
            var subject = "Password Recovery / Khôi phục mật khẩu";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #2196F3; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .password-box {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #2196F3; text-align: center; }}
                    .password {{ font-size: 24px; font-weight: bold; color: #2196F3; background: #f0f8ff; padding: 10px; border-radius: 5px; font-family: monospace; }}
                    .warning {{ background: #fff3cd; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #ffc107; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🔑 Password Recovery</h1>
                        <h2>🔑 Khôi phục mật khẩu</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {user.FullName ?? user.Username},</h3>
                        <p>We have successfully reset your password as requested.</p>
                        
                        <h3>Xin chào {user.FullName ?? user.Username},</h3>
                        <p>Chúng tôi đã khôi phục mật khẩu của bạn theo yêu cầu.</p>
                        
                        <div class=""password-box"">
                            <h4>🔑 Your New Password / Mật khẩu mới:</h4>
                            <div class=""password"">{newPassword}</div>
                        </div>
                        
                        <div class=""warning"">
                            <p><strong>⚠️ Important / Quan trọng:</strong></p>
                            <p>Please change this password immediately after logging in.<br>
                            Vui lòng đổi mật khẩu ngay sau khi đăng nhập.</p>
                        </div>
                        
                        <p><strong>Username / Tên đăng nhập:</strong> {user.Username}<br>
                        <strong>Recovery Time / Thời gian:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                        
                        <p>If you did not request this, please contact us immediately.<br>
                        Nếu bạn không yêu cầu, hãy liên hệ ngay với chúng tôi.</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Support Team / Đội ngũ Hỗ trợ<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(user.Email, subject, body);
            _logger.LogInformation("Đã gửi email khôi phục mật khẩu đến {Email}.", user.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi email khôi phục mật khẩu đến {Email}.", user.Email);
            // Không throw exception để không ảnh hưởng đến việc khôi phục mật khẩu
        }
    }
}