using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO
{
    public class EditAdminPartnerFindingPostDTO
    {
        public long PartnerFindingPostId { get; set; }
        public bool? IsDeleted { get; set; }
    }
}
