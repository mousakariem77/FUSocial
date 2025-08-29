namespace Services.IService;

public interface ISmtpService
{
    Task SendMailAsync(string toEmail, string subject, string content);

    Task SendMailManyUserAsync(List<string> toEmails, string subject, string content);

    Task SendMailWithOptionsAsync(List<string> ccEmails, string subject, string content);
}