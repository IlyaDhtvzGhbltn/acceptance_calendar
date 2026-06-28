namespace AcceptanceSystem.Web.Models;

public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public ApiErrorResponse? Error { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse<T> Ok(T data) => new()
    {
        Success = true,
        Data = data
    };

    public static ApiResponse<T> Fail(string code, string message) => new()
    {
        Success = false,
        Error = new ApiErrorResponse(code, message)
    };

    public static ApiResponse<T> Fail(string code, string message, IDictionary<string, string[]>? details) => new()
    {
        Success = false,
        Error = new ApiErrorResponse(code, message, details)
    };
}

public record ApiErrorResponse(
    string Code,
    string Message,
    IDictionary<string, string[]>? Details = null);
