using Message = ClientService.Models.Message;
using User = ClientService.Models.User;

namespace ClientService.DTO;

public class ChatDTO
{
    public long MessageId { get; set; }
    public long senderId { get; set; }

    public long? receiverId { get; set; }
    public string content { get; set; }
    public long? groupId { get; set; }
    public bool? isGroupMessage { get; set; }
    public long? ReplyToMessageId { get; set; }

    public List<GroupMemberDTO> groupMembers { get; set; }
    public bool isGroup { get; set; }
    public List<User> users { get; set; }
    public List<GroupDTO> groups { get; set; }


    public List<Message> messages { get; set; }

    public User user { get; set; }
}