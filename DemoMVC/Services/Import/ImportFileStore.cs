namespace DemoMVC.Services.Import;

/// <summary>
/// Lưu tạm file Excel giữa bước xem trước và bước xác nhận ghi.
/// File nằm trong App_Data/imports và tự bị dọn sau 1 giờ.
/// </summary>
public class ImportFileStore
{
    public const long MaxFileSize = 5 * 1024 * 1024;
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);

    private readonly string _directory;

    public ImportFileStore(IWebHostEnvironment environment)
    {
        _directory = Path.Combine(environment.ContentRootPath, "App_Data", "imports");
        Directory.CreateDirectory(_directory);
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        CleanupExpired();
        var token = Guid.NewGuid().ToString("N");
        await using var stream = File.Create(GetPath(token));
        await file.CopyToAsync(stream);
        return token;
    }

    public Stream? Open(string? token)
    {
        if (!IsValidToken(token))
        {
            return null;
        }

        var path = GetPath(token!);
        if (!File.Exists(path) || DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > MaxAge)
        {
            return null;
        }

        return File.OpenRead(path);
    }

    public void Delete(string? token)
    {
        if (IsValidToken(token))
        {
            File.Delete(GetPath(token!));
        }
    }

    private void CleanupExpired()
    {
        foreach (var path in Directory.EnumerateFiles(_directory, "*.xlsx"))
        {
            try
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > MaxAge)
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // File đang được dùng bởi request khác; lần dọn sau sẽ xóa.
            }
        }
    }

    private static bool IsValidToken(string? token) =>
        Guid.TryParseExact(token, "N", out _);

    private string GetPath(string token) => Path.Combine(_directory, token + ".xlsx");
}
