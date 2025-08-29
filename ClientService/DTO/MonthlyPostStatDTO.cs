namespace ClientService.DTO;

public class MonthlyPostStatDTO
{
    public string Month { get; set; } = string.Empty;
    public int PostCount { get; set; }
    public int Year { get; set; }
}