using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.User;
using RideSharing.Application.Interfaces;

namespace RideSharing.API.Controllers;

/// <summary>User profile, wallet management</summary>
[Authorize]
[Tags("Users")]
public class UsersController : BaseController
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    /// <summary>Get my profile</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile()
    {
        var profile = await _userService.GetProfileAsync(CurrentUserId);
        return Success(profile);
    }

    /// <summary>Update my profile</summary>
    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var profile = await _userService.UpdateProfileAsync(CurrentUserId, dto);
        return Success(profile, "Profile updated successfully.");
    }

    /// <summary>Upload profile photo</summary>
    [HttpPost("me/photo")]
    public async Task<IActionResult> UploadPhoto(IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        if (file.Length > 5 * 1024 * 1024) return BadRequest("File size must be less than 5MB.");

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
        if (!allowedTypes.Contains(file.ContentType.ToLower()))
            return BadRequest("Only JPEG, PNG and WebP images are allowed.");

        using var stream = file.OpenReadStream();
        var url = await _userService.UploadProfilePhotoAsync(CurrentUserId, stream, file.FileName);
        return Success(new { url }, "Profile photo uploaded.");
    }

    /// <summary>Get wallet balance and recent transactions</summary>
    [HttpGet("me/wallet")]
    public async Task<IActionResult> GetWallet()
    {
        var wallet = await _userService.GetWalletAsync(CurrentUserId);
        return Success(wallet);
    }

    /// <summary>Top up wallet</summary>
    [HttpPost("me/wallet/topup")]
    public async Task<IActionResult> TopUpWallet([FromBody] TopUpWalletDto dto)
    {
        await _userService.TopUpWalletAsync(CurrentUserId, dto);
        var wallet = await _userService.GetWalletAsync(CurrentUserId);
        return Success(wallet, $"${dto.Amount:F2} added to your wallet.");
    }
}
