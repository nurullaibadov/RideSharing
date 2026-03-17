using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace RideSharing.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
    protected Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected string CurrentUserRole =>
        User.FindFirstValue(ClaimTypes.Role)!;

    protected IActionResult Success<T>(T data, string? message = null) =>
        Ok(new ApiResponse<T> { Success = true, Data = data, Message = message });

    protected IActionResult Created<T>(T data, string? message = null) =>
        StatusCode(201, new ApiResponse<T> { Success = true, Data = data, Message = message });

    protected IActionResult Fail(string message, int statusCode = 400) =>
        StatusCode(statusCode, new ApiResponse<object> { Success = false, Message = message });
}

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public List<string>? Errors { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
