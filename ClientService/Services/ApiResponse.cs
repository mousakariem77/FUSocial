using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ClientService.Models;
using ClientService.Utils.ExceptionCustom;

namespace ClientService.Services;

public class ApiResponse
{
    private readonly string _baseUrl;
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<ApiResponse> _logger;

    public ApiResponse(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        ILogger<ApiResponse> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:9999/";
    }

    private void AddAuthHeader()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null) return;


        var token = httpContext.Session.GetString("AuthToken");

        if (string.IsNullOrEmpty(token)) token = httpContext.Request.Cookies["AuthToken"];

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
                _httpContextAccessor.HttpContext.Response.Redirect("/Error/Authorize");
            }
        }
        else if (response.StatusCode == HttpStatusCode.Forbidden) // 403
        {
            _logger.LogWarning("Forbidden request to {Endpoint}. Redirecting to access denied page.", endpoint);
            _httpContextAccessor.HttpContext?.Response.Redirect("/Error/AccessDenied");
        }
        else if (response.StatusCode == HttpStatusCode.NotFound) // 404
        {
            _logger.LogWarning("Forbidden request to {Endpoint}. Redirecting to access denied page.", endpoint);
            _httpContextAccessor.HttpContext?.Response.Redirect("/Error/NotFound");
        }
        else if (response.StatusCode == HttpStatusCode.Locked) // 423
        {
            _logger.LogWarning("Forbidden request to {Endpoint}. Redirecting to access denied page.", endpoint);
            _httpContextAccessor.HttpContext?.Response.Redirect("/Error/Locked");
        }
        else
        {
            var content = await response.Content.ReadAsStringAsync();
            _logger.LogError("API error on {Endpoint}: {StatusCode}, Details: {Content}",
                endpoint, response.StatusCode, content);
        }
    }

    public async Task<ResponseDTO<TResponse>> PutFileAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // If data is already a HttpContent (like MultipartFormDataContent), use it directly
            var requestContent = data is HttpContent httpContent ? httpContent : content;

            var response = await _httpClient.PutAsync(_baseUrl + endpoint, requestContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);
                return new ResponseDTO<TResponse>
                {
                    IsSuccess = false,
                    Message = $"Request failed with status code {response.StatusCode}"
                };
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return result!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint}", endpoint);
            return new ResponseDTO<TResponse>
            {
                IsSuccess = false,
                Message = $"Exception occurred: {ex.Message}"
            };
        }
    }

    public async Task<ResponseDTO<TResponse>> GetTAsync<TResponse>(string endpoint)
    {
        try
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(_baseUrl + endpoint);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);
                return default!;
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return result!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> LoginAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.Locked)
            {
                _logger.LogWarning("Account is locked for endpoint {Endpoint}.", endpoint);
                throw new AccountLockedException("Account is locked");
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                return new ResponseDTO<TResponse>
                {
                    Result = default,
                    Message = "Username or password is incorrect!",
                    IsSuccess = false
                };
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> LoginMail<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();

            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (response.StatusCode == HttpStatusCode.Locked)
            {
                _logger.LogWarning("Account is locked for endpoint {Endpoint}.", endpoint);
                throw new AccountLockedException("Account is locked");
            }


            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PostTAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();

            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PostTAsyncNoHandle<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();

            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<T>> PostAsync<T>(string endpoint)
    {
        try
        {
            AddAuthHeader();

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, null).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<T>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<T>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PostMultipartAsync<TResponse>(string endpoint,
        MultipartFormDataContent content)
    {
        try
        {
            AddAuthHeader();

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PutMultipartAsync<TResponse>(string endpoint,
        MultipartFormDataContent content)
    {
        try
        {
            AddAuthHeader();

            var response = await _httpClient.PutAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
            throw;
        }
    }


    //public async Task<ResponseDTO<TResponse>> PutTAsync<TRequest, TResponse>(string endpoint, TRequest data)
    //{
    //    try
    //    {
    //        AddAuthHeader();

    //        var json = JsonSerializer.Serialize(data);
    //        var content = new StringContent(json, Encoding.UTF8, "application/json");

    //        var response = await _httpClient.PutAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

    //        var options = new JsonSerializerOptions
    //        {
    //            PropertyNameCaseInsensitive = true
    //        };

    //        if (!response.IsSuccessStatusCode)
    //        {
    //            _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
    //                response.StatusCode);
    //            await HandleErrorResponse(response, endpoint);

    //            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    //            var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
    //            return result!;
    //        }

    //        var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    //        var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
    //        return successResult!;
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "Exception occurred when calling POST {Endpoint}", endpoint);
    //        throw;
    //    }
    //}

    public async Task<ResponseDTO<TResponse>> PutTAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        try
        {
            AddAuthHeader();

            HttpContent content;

            if (data is MultipartFormDataContent multipartContent)
            {
                content = multipartContent; // Không serialize
            }
            else
            {
                var json = JsonSerializer.Serialize(data);
                content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            var response = await _httpClient.PutAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PutAsync<TResponse>(string endpoint)
    {
        try
        {
            AddAuthHeader();

            var response = await _httpClient.PutAsync(_baseUrl + endpoint, null).ConfigureAwait(false);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling PUT {Endpoint}", endpoint);
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> DeleteTAsync<TResponse>(string endpoint)
    {
        try
        {
            AddAuthHeader();

            var response = await _httpClient.DeleteAsync(_baseUrl + endpoint).ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);

                var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
                return result!;
            }

            var successResponseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var successResult = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(successResponseString, options);
            return successResult!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling DELETE {Endpoint}", endpoint); // 🔧 Sửa ở đây
            throw;
        }
    }

    public async Task<ResponseDTO<TResponse>> PostTWithFileAsync<TRequest, TResponse>(string endpoint, TRequest data,
        IFormFile file)
    {
        try
        {
            AddAuthHeader();

            using var content = new MultipartFormDataContent();

            // Thêm từng property của data vào form fields
            var properties = typeof(TRequest).GetProperties();
            foreach (var prop in properties)
            {
                var value = prop.GetValue(data);
                if (value != null)
                    content.Add(new StringContent(value.ToString()!), prop.Name); // FilePath cũng nằm trong đây
            }


            // Thêm file nếu có
            if (file != null && file.Length > 0)
            {
                var streamContent = new StreamContent(file.OpenReadStream());
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                content.Add(streamContent, "file", file.FileName);
            }

            var response = await _httpClient.PostAsync(_baseUrl + endpoint, content).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);
                return default!;
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling POST with file to {Endpoint}", endpoint);
            throw;
        }
    }


    public async Task<List<T>> GetListAsync<T>(string endpoint)
    {
        try
        {
            AddAuthHeader(); // Nếu cần dùng auth token
            var response = await _httpClient.GetAsync(_baseUrl + endpoint);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                return new List<T>();
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            // Trường hợp dữ liệu là một mảng JSON trực tiếp
            if (responseString.TrimStart().StartsWith("["))
                return JsonSerializer.Deserialize<List<T>>(responseString, options) ?? new List<T>();

            // Trường hợp dữ liệu là một object chứa "result"
            using var jsonDoc = JsonDocument.Parse(responseString);
            var root = jsonDoc.RootElement;

            if (root.TryGetProperty("result", out var resultElement))
            {
                // Nếu result là một mảng
                if (resultElement.ValueKind == JsonValueKind.Array)
                    return JsonSerializer.Deserialize<List<T>>(resultElement.GetRawText(), options) ?? new List<T>();

                // Nếu result là một object (và có thể deserialize trực tiếp thành List<T>)
                if (resultElement.ValueKind == JsonValueKind.Object)
                    return JsonSerializer.Deserialize<List<T>>(resultElement.GetRawText(), options) ?? new List<T>();
            }

            return new List<T>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling GET {Endpoint}", endpoint);
            throw;
        }
    }


    public async Task<ApiResponse<List<T>>> SearchApiAsync<T>(string endpoint, string query)
    {
        try
        {
            AddAuthHeader();
            var fullUrl = $"{_baseUrl}{endpoint}?keyword={Uri.EscapeDataString(query)}";
            _logger.LogInformation("Sending search request to: {Url}", fullUrl);

            var response = await _httpClient.GetAsync(fullUrl);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Search request to {Endpoint} failed with status code {StatusCode}",
                    endpoint, response.StatusCode);
                await HandleErrorResponse(response, endpoint);
                return new ApiResponse<List<T>>
                {
                    Success = false,
                    Data = new List<T>(),
                    Message = $"Request failed with status code {response.StatusCode}"
                };
            }

            var responseString = await response.Content.ReadAsStringAsync();
            _logger.LogDebug("Received raw response: {Response}", responseString);

            try
            {
                // Deserialize the raw response using JsonDocument to handle the structure of the response
                using var doc = JsonDocument.Parse(responseString);

                // Kiểm tra xem response có thành công không
                var isSuccess = doc.RootElement.GetProperty("isSuccess").GetBoolean();
                if (!isSuccess)
                    return new ApiResponse<List<T>>
                    {
                        Success = false,
                        Data = new List<T>(),
                        Message = "Search failed"
                    };

                // Trích xuất mảng $values từ "result" trong phản hồi
                var resultElement = doc.RootElement.GetProperty("result");
                var valuesJson = resultElement.GetRawText();


                // Deserialize mảng $values thành List<T>
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var resultList = JsonSerializer.Deserialize<List<T>>(valuesJson, options);

                return new ApiResponse<List<T>>
                {
                    Success = true,
                    Data = resultList ?? new List<T>(),
                    Message = "Search successful"
                };
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Exception occurred when deserializing response");
                return new ApiResponse<List<T>>
                {
                    Success = false,
                    Data = new List<T>(),
                    Message = $"JSON parsing error: {ex.Message}"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when searching {Endpoint} with query {Query}", endpoint, query);
            return new ApiResponse<List<T>>
            {
                Success = false,
                Data = new List<T>(),
                Message = $"Exception occurred: {ex.Message}"
            };
        }
    }

    public async Task<ResponseDTO<TResponse>> DeleteAsync<TResponse>(string endpoint)
    {
        try
        {
            AddAuthHeader();
            // Lấy token từ cookie và thêm vào header Authorization nếu có
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["AuthToken"];
            if (!string.IsNullOrEmpty(token))
            {
                // Clear old headers to avoid duplication/conflicts
                _httpClient.DefaultRequestHeaders.Authorization = null;
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            // Gửi yêu cầu DELETE
            var response = await _httpClient.DeleteAsync(_baseUrl + endpoint);


            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Request to {Endpoint} failed with status code {StatusCode}", endpoint,
                    response.StatusCode);
                await HandleErrorResponse(response, endpoint);
                return new ResponseDTO<TResponse>
                {
                    IsSuccess = false,
                    Message = $"Request failed with status code {response.StatusCode}"
                };
            }

            var responseString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<ResponseDTO<TResponse>>(responseString, options);
            return result!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred when calling DELETE {Endpoint}", endpoint);
            return new ResponseDTO<TResponse>
            {
                IsSuccess = false,
                Message = $"Exception occurred: {ex.Message}"
            };
        }
    }
}