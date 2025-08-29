using System.Net.Sockets;
using System.Security;
using System.Security.Claims;
using APIService.DTO;
using Exceptions;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace APIService.Middleware;

public class ExceptionMiddleware
{
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Ghi lại lỗi với thông tin context
            LogErrorWithContext(context, ex);

            // Xử lý lỗi và trả về phản hồi
            await HandleExceptionAsync(context, ex);
        }
    }

    private void LogErrorWithContext(HttpContext context, Exception exception)
    {
        var requestPath = context.Request.Path;
        var user = context.User?.FindFirst(ClaimTypes.Name)?.Value ??
                   context.User?.Identity?.Name ??
                   "Anonymous";

        var headers = string.Join(", ", context.Request.Headers.Select(h => $"[{h.Key}, {h.Value}]"));
        var queryParams = context.Request.QueryString;

        _logger.LogError(exception,
            "An error occurred while processing the request.\n" +
            "Request Path: {RequestPath}\n" +
            "User: {User}\n" +
            "Query Params: {QueryParams}\n",
            requestPath,
            user,
            queryParams);
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogWarning("Cannot handle exception, response has already started");
            return;
        }

        context.Response.ContentType = "application/json";

        int statusCode;
        string message;

        switch (exception)
        {
            case InvalidOperationException:
            case DuplicateUsernameException:
            case DuplicateEmailException:
            case DuplicateStudentIdException:
            case ObjectAlreadyExistsException:
                statusCode = StatusCodes.Status409Conflict;
                message = exception.Message;
                _logger.LogWarning(exception, "Business error occurred: {Message}", message);
                break;

            case KeyNotFoundException:
            case FileNotFoundException:
            case DirectoryNotFoundException:
                statusCode = StatusCodes.Status404NotFound;
                message = exception.Message;
                _logger.LogWarning(exception, "Resource not found: {Message}", message);
                break;

            case ArgumentNullException:
            case ArgumentException:
            case FormatException:
            case JsonException:
            case PathTooLongException:
                statusCode = StatusCodes.Status400BadRequest;
                message = "Invalid client request!";
                _logger.LogWarning(exception, "Invalid client request: {Message}", exception.Message);
                break;

            case UnauthorizedAccessException:
                statusCode = StatusCodes.Status401Unauthorized;
                message = "Unauthorized access. Please check your credentials.";
                _logger.LogWarning(exception, "Unauthorized access attempt: {Message}", exception.Message);
                break;

            case SecurityException:
                statusCode = StatusCodes.Status403Forbidden;
                message = "Access forbidden. You don't have permission to perform this action.";
                _logger.LogWarning(exception, "Security violation: {Message}", exception.Message);
                break;

            case TaskCanceledException:
            case OperationCanceledException:
            case TimeoutException:
                statusCode = StatusCodes.Status408RequestTimeout;
                message = "Request timeout. Please try again later.";
                _logger.LogWarning(exception, "Request timeout occurred: {Message}", exception.Message);
                break;

            case NotImplementedException:
            case NotSupportedException:
                statusCode = StatusCodes.Status501NotImplemented;
                message = "Feature not implemented or supported.";
                _logger.LogWarning(exception, "Not implemented feature accessed: {Message}", exception.Message);
                break;

            case HttpRequestException:
                statusCode = StatusCodes.Status502BadGateway;
                message = "External service unavailable. Please try again later.";
                _logger.LogError(exception, "External service error: {Message}", exception.Message);
                break;

            // Thêm xử lý cho DbUpdateException (Foreign Key lỗi)
            case DbUpdateException dbEx when dbEx.InnerException?.Message?.Contains("FOREIGN KEY constraint") == true:
                statusCode = StatusCodes.Status400BadRequest;
                message = "Referenced data does not exist. Please check your input data.";
                _logger.LogWarning(exception, "Foreign key constraint violation: {Message}",
                    dbEx.InnerException?.Message);
                break;

            case DbUpdateException dbEx when dbEx.InnerException?.Message?.Contains("duplicate key") == true:
                statusCode = StatusCodes.Status409Conflict;
                message = "Duplicate data found.";
                _logger.LogWarning(exception, "Duplicate key violation: {Message}", dbEx.InnerException?.Message);
                break;

            case DbUpdateException dbEx when dbEx.InnerException?.Message?.Contains("timeout") == true:
                statusCode = StatusCodes.Status408RequestTimeout;
                message = "Database operation timeout. Please try again later.";
                _logger.LogWarning(exception, "Database timeout: {Message}", dbEx.InnerException?.Message);
                break;

            case DbUpdateException dbEx when dbEx.InnerException?.Message?.Contains("deadlock") == true:
                statusCode = StatusCodes.Status409Conflict;
                message = "Database deadlock detected. Please retry the operation.";
                _logger.LogWarning(exception, "Database deadlock: {Message}", dbEx.InnerException?.Message);
                break;

            case DbUpdateException dbEx:
                statusCode = StatusCodes.Status500InternalServerError;
                message = "Database operation failed.";
                _logger.LogError(exception, "Database error occurred: {Message}", dbEx.Message);
                break;

            // System-level exceptions
            case OutOfMemoryException:
                statusCode = StatusCodes.Status500InternalServerError;
                message = "Server is temporarily unable to handle the request due to insufficient memory.";
                _logger.LogCritical(exception, "Out of memory exception occurred");
                break;

            case StackOverflowException:
                statusCode = StatusCodes.Status500InternalServerError;
                message = "Server encountered a critical error.";
                _logger.LogCritical(exception, "Stack overflow exception occurred");
                break;

            case IOException:
                statusCode = StatusCodes.Status500InternalServerError;
                message = "I/O operation failed. Please try again later.";
                _logger.LogError(exception, "I/O error occurred: {Message}", exception.Message);
                break;

            // Network and connection exceptions
            case SocketException:
                statusCode = StatusCodes.Status502BadGateway;
                message = "Network connection failed. Please try again later.";
                _logger.LogError(exception, "Socket error occurred: {Message}", exception.Message);
                break;

            // Validation exceptions (if you have custom validation)
            case ValidationException:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                message = exception.Message;
                _logger.LogWarning(exception, "Validation error: {Message}", exception.Message);
                break;

            // Business rule exceptions
            case BusinessRuleException:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                message = exception.Message;
                _logger.LogWarning(exception, "Business rule violation: {Message}", exception.Message);
                break;

            // Rate limiting exception
            case RateLimitExceededException:
                statusCode = StatusCodes.Status429TooManyRequests;
                message = "Rate limit exceeded. Please try again later.";
                _logger.LogWarning(exception, "Rate limit exceeded: {Message}", exception.Message);
                break;

            default:
                statusCode = StatusCodes.Status500InternalServerError;
                message = exception.Message ?? "An unexpected error occurred.";
                _logger.LogError(exception, "System error occurred: {Message}", exception.Message);
                break;
        }

        context.Response.StatusCode = statusCode;
        var response = new ResponseDTO<object>
        {
            IsSuccess = false,
            Message = message,
            Result = null
        };

        var jsonResponse = JsonConvert.SerializeObject(response);
        await context.Response.WriteAsync(jsonResponse);
    }
}