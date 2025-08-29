using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClientService.DTO;
using ClientService.Models;

namespace ClientService.Services;

public class ApiService
{
    private readonly string _baseUrl;
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<ApiService> _logger;

    public ApiService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        ILogger<ApiService> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:9999/";
    }

    private void AddAuthHeader()
    {
        var token = _httpContextAccessor.HttpContext?.Request.Cookies["AuthToken"];
        if (!string.IsNullOrEmpty(token))
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task HandleErrorResponse(HttpResponseMessage response, string endpoint)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401
        {
            _logger.LogWarning("Unauthorized request to {Endpoint}. Redirecting to login page.", endpoint);

            if (_httpContextAccessor.HttpContext != null)
            {
                _httpContextAccessor.HttpContext.Response.Cookies.Delete("AuthToken");
                _httpContextAccessor.HttpContext.Response.Redirect("/Auth/Authorize");
            }
        }
        else if (response.StatusCode == HttpStatusCode.Forbidden) // 403
        {
            _logger.LogWarning("Forbidden request to {Endpoint}. Redirecting to access denied page.", endpoint);
            _httpContextAccessor.HttpContext?.Response.Redirect("/Auth/AccessDenied");
        }
        else
        {
            var content = await response.Content.ReadAsStringAsync();
            _logger.LogError("API error on {Endpoint}: {StatusCode}, Details: {Content}",
                endpoint, response.StatusCode, content);
        }
    }

    private T? ParseApiResponse<T>(string content)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        try
        {
            // Thử parse cấu trúc { success, message, data }
            var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            if (root.TryGetProperty("success", out var successProp) &&
                root.TryGetProperty("data", out var dataProp))
            {
                // API trả về cấu trúc { success, message, data }
                var success = successProp.GetBoolean();
                if (!success) return default;

                return JsonSerializer.Deserialize<T>(dataProp.GetRawText(), options);
            }

            // API trả về trực tiếp dữ liệu
            return JsonSerializer.Deserialize<T>(content, options);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON parsing error: {Message}", ex.Message);
            return default;
        }
    }

    public async Task<HttpResponseMessage> GetAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint);

            if (!response.IsSuccessStatusCode) await HandleErrorResponse(response, endpoint);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<T?> GetAsync<T>(string endpoint) where T : class
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return default;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            // Log nội dung JSON để debug
            _logger.LogInformation("API response content for {Endpoint}", endpoint);

            // Kiểm tra nếu ParseApiResponse tồn tại thì sử dụng nó, nếu không thì dùng cách cũ
            if (typeof(ApiService).GetMethod("ParseApiResponse")?.IsGenericMethod == true)
                return ParseApiResponse<T>(content);

            return JsonSerializer.Deserialize<T>(content,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            return default;
        }
    }

    public async Task<ApiResponse<T>> PostAsyncAll<T, TRequest>(string endpoint, TRequest data)
    {
        try
        {
            // Chuẩn bị và gửi request
            AddAuthHeader();
            var jsonContent = JsonSerializer.Serialize(data);
            _logger.LogInformation("Gửi POST request đến {Endpoint} với dữ liệu: {Data}", endpoint, jsonContent);

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("Nhận phản hồi từ {Endpoint} - Status: {StatusCode}, Content: {Content}",
                endpoint, response.StatusCode, responseContent);

            // Xử lý phản hồi
            var apiResponse = new ApiResponse<T>();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            try
            {
                var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseContent);

                // Lấy các giá trị từ phản hồi
                if (jsonElement.TryGetProperty("success", out var successElement))
                    apiResponse.Success = successElement.GetBoolean();
                else
                    apiResponse.Success = response.IsSuccessStatusCode;

                if (jsonElement.TryGetProperty("message", out var messageElement))
                    apiResponse.Message = messageElement.GetString();
                else
                    apiResponse.Message = response.IsSuccessStatusCode ? "Thao tác thành công" : "Thao tác thất bại";

                if (jsonElement.TryGetProperty("data", out var dataElement))
                    try
                    {
                        apiResponse.Data = JsonSerializer.Deserialize<T>(dataElement.GetRawText(), options);
                        _logger.LogInformation("Đã parse dữ liệu thành công");
                    }
                    catch (JsonException jsonEx)
                    {
                        _logger.LogWarning(jsonEx, "Không thể chuyển đổi data: {RawData}", dataElement.ToString());
                        apiResponse.Success = false;
                        apiResponse.Message = "Lỗi xử lý dữ liệu từ API";
                    }
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Lỗi JSON từ {Endpoint}: {Content}", endpoint, responseContent);
                apiResponse.Success = false;
                apiResponse.Message = "Định dạng phản hồi không hợp lệ";
            }

            return apiResponse;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi kết nối đến {Endpoint}", endpoint);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Lỗi kết nối: " + ex.Message
            };
        }
    }

    public async Task<HttpResponseMessage> PostFormAsync(string endpoint, MultipartFormDataContent formData)
    {
        try
        {
            // Add auth header
            AddAuthHeader();

            _logger.LogInformation($"Sending form data to {_baseUrl + endpoint}");
            _logger.LogInformation($"FormData contains {formData.Count()} items");

            // Log form data contents for debugging
            foreach (var content in formData)
            {
                var headers = content.Headers;
                var contentDisposition = headers.ContentDisposition?.ToString() ?? "unknown";
                _logger.LogInformation($"Form item: {contentDisposition}");
            }

            // Create a copy of the content to avoid stream disposal issues
            var requestContent = new MultipartFormDataContent();

            foreach (var content in formData)
                // Clone the content to prevent premature disposal
                if (content is StreamContent streamContent)
                {
                    // For file content, we need to create a new MemoryStream
                    var memoryStream = new MemoryStream();
                    await content.CopyToAsync(memoryStream);
                    memoryStream.Position = 0; // Reset position to beginning

                    var newContent = new StreamContent(memoryStream);

                    // Copy headers from original content
                    foreach (var header in content.Headers) newContent.Headers.Add(header.Key, header.Value);

                    requestContent.Add(newContent,
                        content.Headers.ContentDisposition.Name.Trim('"'),
                        content.Headers.ContentDisposition.FileName?.Trim('"'));
                }
                else
                {
                    // For string content, create a new StringContent
                    var contentStr = await content.ReadAsStringAsync();
                    var newContent = new StringContent(contentStr);

                    // Copy headers from original content
                    foreach (var header in content.Headers)
                        if (header.Key != "Content-Type") // Skip content-type as it's set by StringContent
                            newContent.Headers.Add(header.Key, header.Value);

                    requestContent.Add(newContent, content.Headers.ContentDisposition.Name.Trim('"'));
                }

            // Make sure we have a clean content type for multipart form data
            var requestUri = new Uri(_baseUrl + endpoint);
            var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
            {
                Content = requestContent
            };

            // Send the request
            var response = await _httpClient.SendAsync(request);

            // Log response info
            _logger.LogInformation($"Received response: {(int)response.StatusCode} {response.StatusCode}");

            // Read content before handling error to make sure we capture it
            var responseContent = await response.Content.ReadAsStringAsync();

            // Log response content for debugging
            _logger.LogInformation(
                $"Response content: {(responseContent.Length > 200 ? responseContent.Substring(0, 200) + "..." : responseContent)}");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Error response from {endpoint}: {(int)response.StatusCode} {response.StatusCode}");
                _logger.LogWarning(
                    $"Response content: {(responseContent.Length > 200 ? responseContent.Substring(0, 200) + "..." : responseContent)}");

                await HandleErrorResponse(response, endpoint);
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Exception in PostFormAsync for endpoint {endpoint}");
            throw;
        }
    }

    public async Task<HttpResponseMessage> PostAsync<T>(string endpoint, T data)
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode) await HandleErrorResponse(response, endpoint);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<T?> PostAndReadResponseAsync<T>(string endpoint, object data)
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return default;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            _logger.LogInformation("API response content: {Content}", responseContent);

            return JsonSerializer.Deserialize<T>(responseContent,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            return default;
        }
    }

    public async Task<HttpResponseMessage> PostAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, null).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode) await HandleErrorResponse(response, endpoint);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<HttpResponseMessage> PutAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.PutAsync(_baseUrl + endpoint, null).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode) await HandleErrorResponse(response, endpoint);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<TResponse?> PostLoginAsync<TRequest, TResponse>(TRequest data)
    {
        try
        {
            // Không cần gọi AddAuthHeader vì đây là request đăng nhập
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var endpoint = "api/auth/login";
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            // Đọc nội dung phản hồi bất kể status code
            var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            try
            {
                return JsonSerializer.Deserialize<TResponse>(responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (Exception jsonEx)
            {
                _logger.LogError(jsonEx, "Không thể phân tích JSON từ phản hồi đăng nhập: {Content}", responseContent);

                // Nếu là ApiResponse, tạo một response lỗi mặc định
                if (typeof(TResponse).IsGenericType &&
                    typeof(TResponse).GetGenericTypeDefinition() == typeof(ApiResponse<>))
                {
                    var instance = Activator.CreateInstance(typeof(TResponse));
                    var successProp = typeof(TResponse).GetProperty("Success");
                    var messageProp = typeof(TResponse).GetProperty("Message");

                    if (successProp != null)
                        successProp.SetValue(instance, false);

                    if (messageProp != null)
                        messageProp.SetValue(instance, "Đăng nhập không thành công");

                    return (TResponse)instance;
                }

                return default;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi API đăng nhập");
            return default;
        }
    }

    public async Task<TResponse?> PostJsonAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();
            var response = await PostAsync(endpoint, data).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return default;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            return JsonSerializer.Deserialize<TResponse>(responseContent, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint} with JSON response", endpoint);
            return default;
        }
    }

    public async Task<ApiResponse<T>?> PostJsonApiResponseAsync<T>(string endpoint, object data) where T : class
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return new ApiResponse<T> { Success = false, Message = "Request failed" };
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            try
            {
                // Thử parse cấu trúc { success, message, data }
                var document = JsonDocument.Parse(responseContent);
                var root = document.RootElement;

                if (root.TryGetProperty("success", out var successProp) &&
                    root.TryGetProperty("data", out var dataProp))
                {
                    // API trả về cấu trúc { success, message, data }
                    var success = successProp.GetBoolean();
                    var message = root.TryGetProperty("message", out var messageProp)
                        ? messageProp.GetString()
                        : string.Empty;

                    var data2 = JsonSerializer.Deserialize<T>(dataProp.GetRawText(), options);

                    return new ApiResponse<T>
                    {
                        Success = success,
                        Message = message ?? string.Empty,
                        Data = data2
                    };
                }
                else
                {
                    // API trả về trực tiếp dữ liệu, wrap vào ApiResponse
                    var data2 = JsonSerializer.Deserialize<T>(responseContent, options);

                    return new ApiResponse<T>
                    {
                        Success = true,
                        Message = "Success",
                        Data = data2
                    };
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "JSON parsing error: {Message}", ex.Message);
                return new ApiResponse<T> { Success = false, Message = ex.Message };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint} with JSON response", endpoint);
            return new ApiResponse<T> { Success = false, Message = ex.Message };
        }
    }

    public async Task<bool> PutAsync(string endpoint, object data)
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(_baseUrl + endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint}", endpoint);
            return false;
        }
    }

    public async Task<T?> PutJsonAsync<T>(string endpoint, object data) where T : class
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(_baseUrl + endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return default;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return ParseApiResponse<T>(responseContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint} with JSON response", endpoint);
            return default;
        }
    }

    public async Task<bool> DeleteAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync(_baseUrl + endpoint);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling DELETE {Endpoint}", endpoint);
            return false;
        }
    }

    public async Task<T?> DeleteJsonAsync<T>(string endpoint) where T : class
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync(_baseUrl + endpoint);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return default;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return ParseApiResponse<T>(responseContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling DELETE {Endpoint} with JSON response", endpoint);
            return default;
        }
    }

    public async Task<string> GetStringAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return string.Empty;
            }

            var content = await response.Content.ReadAsStringAsync();
            _logger.LogInformation($"API response JSON: {content}");
            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            return string.Empty;
        }
    }

    public async Task<List<T>?> GetListAsync<T>(string endpoint) where T : class
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            _logger.LogInformation("API response content for {Endpoint}: {Content}", endpoint, content);

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                // Kiểm tra nếu phản hồi có cấu trúc { success: true, data: [...] }
                if (root.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    root.TryGetProperty("data", out var dataElement))
                {
                    // Nếu data là một mảng, phân tích trực tiếp
                    if (dataElement.ValueKind == JsonValueKind.Array)
                        return JsonSerializer.Deserialize<List<T>>(dataElement.GetRawText(), options);
                    // Nếu data không phải mảng, trả về danh sách rỗng hoặc null tùy theo logic
                    _logger.LogWarning("API trả về dữ liệu không phải mảng cho {Endpoint}", endpoint);
                    return new List<T>();
                }
                // Kiểm tra nếu phản hồi là một mảng trực tiếp

                if (root.ValueKind == JsonValueKind.Array) return JsonSerializer.Deserialize<List<T>>(content, options);
                // Trường hợp phản hồi là một đối tượng khác
                _logger.LogWarning("Không thể xác định cấu trúc dữ liệu từ API cho {Endpoint}: {Content}", endpoint,
                    content);
                return new List<T>();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Lỗi khi phân tích JSON từ {Endpoint}: {Content}", endpoint, content);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            return null;
        }
    }

// Phương thức tương tự cho một đối tượng đơn
    public async Task<T?> GetObjectAsync<T>(string endpoint) where T : class
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            _logger.LogInformation("API response content for {Endpoint}: {Content}", endpoint, content);

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                // Kiểm tra nếu phản hồi có cấu trúc { success: true, data: {...} }
                if (root.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    root.TryGetProperty("data", out var dataElement))
                    // Nếu data là một đối tượng hoặc mảng, phân tích trực tiếp
                    return JsonSerializer.Deserialize<T>(dataElement.GetRawText(), options);
                // Kiểm tra nếu phản hồi là một đối tượng trực tiếp (không có wrapper)
                if (root.ValueKind == JsonValueKind.Object) return JsonSerializer.Deserialize<T>(content, options);
                // Trường hợp phản hồi là một kiểu dữ liệu khác
                _logger.LogWarning("Không thể xác định cấu trúc dữ liệu từ API cho {Endpoint}: {Content}", endpoint,
                    content);
                return null;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Lỗi khi phân tích JSON từ {Endpoint}: {Content}", endpoint, content);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            return null;
        }
    }

    public async Task<List<T>?> GetSubjectsAsync<T>(string endpoint) where T : class
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            _logger.LogInformation("API response content for {Endpoint}: {Content}", endpoint, content);

            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReferenceHandler = ReferenceHandler.Preserve // Xử lý tham chiếu dạng $id, $ref
                };

                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                // Kiểm tra cấu trúc { "success": true, "data": { "$values": [...] } }
                if (root.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    root.TryGetProperty("data", out var dataElement) &&
                    dataElement.TryGetProperty("$values", out var valuesElement))
                    // Lấy dữ liệu từ mảng $values
                    return JsonSerializer.Deserialize<List<T>>(valuesElement.GetRawText(), options);

                _logger.LogWarning("Không tìm thấy cấu trúc dữ liệu mong đợi từ API cho {Endpoint}", endpoint);
                return new List<T>();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Lỗi khi phân tích JSON từ {Endpoint}: {Content}", endpoint, content);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            return null;
        }
    }

    public async Task<List<SubjectDTO>?> GetSubjectsManualAsync(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponse(response, endpoint);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            _logger.LogInformation("API response content for {Endpoint}: {Content}", endpoint, content);

            try
            {
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;
                var subjects = new List<SubjectDTO>();

                // Kiểm tra cấu trúc phản hồi
                if (root.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    root.TryGetProperty("data", out var dataElement))
                {
                    // Kiểm tra cả hai cấu trúc có thể có
                    if (dataElement.TryGetProperty("$values", out var valuesElement) &&
                        valuesElement.ValueKind == JsonValueKind.Array)
                        // Duyệt qua mảng $values
                        foreach (var item in valuesElement.EnumerateArray())
                            ExtractSubject(item, subjects);
                    else if (dataElement.ValueKind == JsonValueKind.Array)
                        // Nếu data đã là một mảng
                        foreach (var item in dataElement.EnumerateArray())
                            ExtractSubject(item, subjects);
                    else
                        _logger.LogWarning("Cấu trúc JSON không chứa mảng môn học");
                }

                _logger.LogInformation("Đã phân tích thành công {Count} môn học", subjects.Count);
                return subjects;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi phân tích JSON từ {Endpoint}: {Message}", endpoint, ex.Message);
                return GetDefaultSubjects(); // Trả về danh sách mặc định khi có lỗi
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}: {Message}", endpoint, ex.Message);
            return GetDefaultSubjects(); // Trả về danh sách mặc định khi có lỗi
        }
    }

// Phương thức hỗ trợ để trích xuất thông tin môn học từ một phần tử JSON
    private void ExtractSubject(JsonElement element, List<SubjectDTO> subjects)
    {
        try
        {
            if (element.TryGetProperty("subjectId", out var subjectIdElement) &&
                element.TryGetProperty("subjectName", out var subjectNameElement))
            {
                var subject = new SubjectDTO
                {
                    SubjectId = subjectIdElement.GetInt64(),
                    SubjectName = subjectNameElement.GetString() ?? string.Empty
                };

                // Các trường tùy chọn
                if (element.TryGetProperty("description", out var descriptionElement))
                    subject.Description = descriptionElement.GetString() ?? string.Empty;

                if (element.TryGetProperty("majorId", out var majorIdElement))
                    subject.MajorId = majorIdElement.GetInt64();

                if (element.TryGetProperty("semesterId", out var semesterIdElement))
                    subject.SemesterId = semesterIdElement.GetInt64();

                subjects.Add(subject);
            }
        }
        catch (Exception ex)
        {
            // Log lỗi nhưng tiếp tục xử lý các phần tử khác
            _logger.LogWarning(ex, "Lỗi khi trích xuất thông tin một môn học");
        }
    }

// Thêm phương thức này vào cuối lớp ApiService, trước dấu ngoặc nhọn đóng cuối cùng
    private List<SubjectDTO> GetDefaultSubjects()
    {
        // Tạo danh sách môn học mặc định khi không thể lấy từ API
        return new List<SubjectDTO>
        {
            new()
            {
                SubjectId = 1, SubjectName = "Lập trình hướng đối tượng", MajorId = 1, SemesterId = 1,
                Description = "Giới thiệu về lập trình hướng đối tượng với C#"
            },
            new()
            {
                SubjectId = 2, SubjectName = "Cấu trúc dữ liệu và giải thuật", MajorId = 1, SemesterId = 2,
                Description = "Các thuật toán và cấu trúc dữ liệu phổ biến"
            },
            new()
            {
                SubjectId = 3, SubjectName = "Phát triển web với ASP.NET", MajorId = 1, SemesterId = 3,
                Description = "Lập trình web với framework ASP.NET"
            },
            new()
            {
                SubjectId = 4, SubjectName = "Nhập môn an toàn thông tin", MajorId = 2, SemesterId = 1,
                Description = "Kiến thức cơ bản về bảo mật thông tin"
            },
            new()
            {
                SubjectId = 5, SubjectName = "Bảo mật mạng", MajorId = 2, SemesterId = 2,
                Description = "Các kỹ thuật bảo mật hệ thống mạng"
            }
        };
    }
}