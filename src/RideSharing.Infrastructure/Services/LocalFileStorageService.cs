using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RideSharing.Application.Interfaces;

namespace RideSharing.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly IHostEnvironment _env;
    private readonly IConfiguration _config;

    public LocalFileStorageService(IHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    public async Task<string> UploadAsync(Stream stream, string fileName, string folder)
    {
        var contentRoot = _env.ContentRootPath;
        var uploadsPath = Path.Combine(contentRoot, "wwwroot", "uploads", folder);
        Directory.CreateDirectory(uploadsPath);

        var ext = Path.GetExtension(fileName);
        var uniqueName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsPath, uniqueName);

        using var fileStream = new FileStream(filePath, FileMode.Create);
        await stream.CopyToAsync(fileStream);

        return $"/uploads/{folder}/{uniqueName}";
    }

    public Task<bool> DeleteAsync(string filePath)
    {
        try
        {
            var fullPath = Path.Combine(_env.ContentRootPath, "wwwroot", filePath.TrimStart('/'));
            if (File.Exists(fullPath)) File.Delete(fullPath);
            return Task.FromResult(true);
        }
        catch { return Task.FromResult(false); }
    }

    public string GetPublicUrl(string filePath)
    {
        var baseUrl = _config["App:BaseUrl"] ?? "http://localhost:5000";
        return $"{baseUrl}{filePath}";
    }
}
