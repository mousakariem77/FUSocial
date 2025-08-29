namespace ClientService.DTO;

public class RequestJoinPartnerDTO
{
    public int UserID { get; set; }
    public int PartnerFindingPostId { get; set; }
    public string FullName { get; set; }
    public string PhoneNumber { get; set; }
    public string Email { get; set; }
    public string Description { get; set; }
}