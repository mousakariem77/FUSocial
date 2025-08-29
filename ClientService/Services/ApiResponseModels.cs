using System.Text.Json.Serialization;

namespace ClientService.Models;

public class ApiResponseWrapper<T>
{
    [JsonPropertyName("$id")] public string Id { get; set; }

    public bool Success { get; set; }

    public DataWrapper<T> Data { get; set; }
}

public class DataWrapper<T>
{
    [JsonPropertyName("$id")] public string Id { get; set; }

    [JsonPropertyName("$values")] public List<T> Values { get; set; }
}