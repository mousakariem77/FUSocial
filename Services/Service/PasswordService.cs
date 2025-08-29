using System.Security.Cryptography;
using Services.IService;

namespace Services.Service;

public class PasswordService : IPasswordService
{
    private static readonly string LowercaseLetters = "abcdefghijklmnopqrstuvwxyz";
    private static readonly string UppercaseLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private static readonly string Digits = "0123456789";
    private static readonly int length = 6;

    /****
     * Mã hóa mật khẩu sử dụng BCrypt
     * BCrypt tự động tạo salt và có thể điều chỉnh độ khó
     * WorkFactor 12 là khuyến nghị cho năm 2024
     ****/
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, 12);
    }

    /****
     * Kiểm tra mật khẩu có đúng với hash đã lưu không
     * BCrypt.Verify tự động xử lý salt và so sánh an toàn
     * Trả về true nếu mật khẩu đúng, false nếu sai
     ****/
    public bool VerifyPassword(string hashedPassword, string providedPassword)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword);
        }
        catch
        {
            return false;
        }
    }

    /****
     * Tạo mật khẩu ngẫu nhiên 5 ký tự
     * Sử dụng RandomNumberGenerator để đảm bảo an toàn
     * Bao gồm chữ hoa, chữ thường và số
     ****/
    public string GeneratePassword()
    {
        var allCharacters = LowercaseLetters + UppercaseLetters + Digits;

        using var rng = RandomNumberGenerator.Create();
        var password = new char[length];

        for (var i = 0; i < length; i++)
        {
            var randomBytes = new byte[4];
            rng.GetBytes(randomBytes);
            var randomValue = BitConverter.ToUInt32(randomBytes, 0);
            var index = (int)(randomValue % allCharacters.Length);
            password[i] = allCharacters[index];
        }

        return new string(password);
    }
}