using System.Net;
using System.Net.Mail;
using Services.IService;
using Services.Models;

namespace Services.Service;

public class SmtpService : ISmtpService
{
    public async Task SendMailAsync(string toEmail, string subject, string content)
    {
        var smtpConfig = new SmtpConfig();

        using var smtpClient = new SmtpClient
        {
            Host = smtpConfig.Host,
            Port = smtpConfig.Port,
            EnableSsl = smtpConfig.EnableSsl,
            Credentials = new NetworkCredential(smtpConfig.UserName, smtpConfig.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(smtpConfig.UserName),
            Subject = subject,
            Body = content,
            IsBodyHtml = true
        };

        message.To.Add(toEmail);

        await smtpClient.SendMailAsync(message);
    }

    public async Task SendMailManyUserAsync(List<string> toEmails, string subject, string content)
    {
        var smtpConfig = new SmtpConfig();

        using var smtpClient = new SmtpClient
        {
            Host = smtpConfig.Host,
            Port = smtpConfig.Port,
            EnableSsl = smtpConfig.EnableSsl,
            Credentials = new NetworkCredential(smtpConfig.UserName, smtpConfig.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(smtpConfig.UserName),
            Subject = subject,
            Body = content,
            IsBodyHtml = true
        };

        foreach (var email in toEmails)
            if (!string.IsNullOrWhiteSpace(email))
                message.To.Add(email);

        if (message.To.Count > 0) await smtpClient.SendMailAsync(message);
    }

    public async Task SendMailWithOptionsAsync(List<string> ccEmails, string subject, string content)
    {
        var smtpConfig = new SmtpConfig();

        using var smtpClient = new SmtpClient
        {
            Host = smtpConfig.Host,
            Port = smtpConfig.Port,
            EnableSsl = smtpConfig.EnableSsl,
            Credentials = new NetworkCredential(smtpConfig.UserName, smtpConfig.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(smtpConfig.UserName),
            Subject = subject,
            Body = content,
            IsBodyHtml = true
        };

        foreach (var email in ccEmails)
            if (!string.IsNullOrWhiteSpace(email))
                message.CC.Add(email);

        if (message.CC.Count > 0) await smtpClient.SendMailAsync(message);
    }
}