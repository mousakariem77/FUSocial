namespace ClientService.Services;

public class ConnectionService
{
    private readonly ILogger<ConnectionService> _logger;
    private readonly Dictionary<int, List<string>> conUser = new();

    // Tiêm ILogger qua constructor
    public ConnectionService(ILogger<ConnectionService> logger)
    {
        _logger = logger;
    }

    public string GetConnectionForUser(int userId)
    {
        _logger.LogInformation($"Getting connection for user {userId}");

        if (conUser.ContainsKey(userId) && conUser[userId].Any())
        {
            var connection = conUser[userId].First();
            _logger.LogInformation($"Found connection {connection} for user {userId}");
            return connection;
        }

        _logger.LogInformation($"No connection found for user {userId}");
        return null;
    }

    public void AddConnection(int userId, string connectionId)
    {
        if (!conUser.ContainsKey(userId))
            conUser[userId] = new List<string>();
        else _logger.LogInformation($"Cập nhật kết nối người dùng {userId} với kết nối {connectionId}");

        conUser[userId].Add(connectionId);
        PrintAllConnections();
    }

    public bool Remove(int userId, string connectionId)
    {
        if (conUser.ContainsKey(userId))
        {
            var result = conUser[userId].Remove(connectionId);
            if (conUser[userId].Count == 0) conUser.Remove(userId);
            return result;
        }

        return false;
    }

    public List<string> GetConnections(int userId)
    {
        return conUser.ContainsKey(userId) ? conUser[userId] : new List<string>();
    }

    public void PrintAllConnections()
    {
        foreach (var userConnection in conUser)
        {
            var userId = userConnection.Key;
            var connections = userConnection.Value;

            _logger.LogInformation($"User {userId} has the following connections:");
            foreach (var connectionId in connections) _logger.LogInformation($" - ConnectionId: {connectionId}");
        }
    }
}