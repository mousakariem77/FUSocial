using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClientService.DTO;

public class PostViewModel
{
    public long PostId { get; set; }
    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;

    public long? GroupId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CustomContent { get; set; } = string.Empty;
    public string MediaUrl { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public string AccessModifier { get; set; } = string.Empty;

    public string? Status { get; set; }
    public bool? IsDeleted { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public int ShareCount { get; set; }

    public long? SharedPostId { get; set; }
    public SharedPostInfo? OriginalPost { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsOwner { get; set; }
    public bool IsLikedByCurrentUser { get; set; }

    // Sử dụng Converter tùy chỉnh cho thuộc tính comments
    [JsonConverter(typeof(CommentsConverter))]
    public List<CommentBasicInfo> Comments { get; set; } = new();

    public EventDTO? Event { get; set; } = new();

    public DocumentDTO? Document { get; set; } = new();

    // JsonConverter tùy chỉnh cho Comments
    public class CommentsConverter : JsonConverter<List<CommentBasicInfo>>
    {
        public override List<CommentBasicInfo> Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return new List<CommentBasicInfo>();

            // Xử lý trường hợp token là StartArray
            if (reader.TokenType == JsonTokenType.StartArray)
                // Đọc trực tiếp mảng comments
                return JsonSerializer.Deserialize<List<CommentBasicInfo>>(ref reader, options)
                       ?? new List<CommentBasicInfo>();

            // Xử lý trường hợp token là StartObject (như code hiện tại)
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                // Lưu lại trạng thái hiện tại của reader
                var readerAtStart = reader;

                // Tìm thuộc tính "$values"
                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.PropertyName &&
                        reader.GetString() == "$values" &&
                        reader.Read() &&
                        reader.TokenType == JsonTokenType.StartArray)
                    {
                        // Đọc mảng $values trực tiếp
                        var comments = JsonSerializer.Deserialize<List<CommentBasicInfo>>(ref reader, options);

                        // Đọc đến hết đối tượng
                        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                        {
                        }

                        return comments ?? new List<CommentBasicInfo>();
                    }

                    // Bỏ qua các thuộc tính khác
                    if (reader.TokenType == JsonTokenType.PropertyName && reader.Read())
                        JsonElement.ParseValue(ref reader);

                    if (reader.TokenType == JsonTokenType.EndObject)
                        break;
                }

                return new List<CommentBasicInfo>();
            }

            // Nếu token không phải StartArray hoặc StartObject thì throw exception
            throw new JsonException($"Unexpected token: {reader.TokenType}");
        }

        public override void Write(Utf8JsonWriter writer, List<CommentBasicInfo> value, JsonSerializerOptions options)
        {
            // Chỉ cần để gọi serialize thông thường
            JsonSerializer.Serialize(writer, value, options);
        }
    }
}