namespace Services.Models;

public class SmtpConfig
{
    public SmtpConfig()
    {
        Host = "smtp.gmail.com";
        Port = 587;
        EnableSsl = true;
        UserName = "fptunisocial@gmail.com";
        Password = "uppq nhgi blcs efdd";
    }

    public string Host { get; set; }
    public int Port { get; set; }
    public bool EnableSsl { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
}