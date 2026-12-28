using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Sentinel.Api.Security;

// ключ доступен только серверной части Dashboard и локальному оператору
public static class OwnerKey
{
    public const string FileSetting = "SENTINEL_OWNER_FILE";

    public static string? Load(string? file)
    {
        var path = !string.IsNullOrWhiteSpace(file) ? file
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sentinel", "owner.json");
        if (!File.Exists(path)) return null;
        string? key = null;
        try { key = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))?.GetValueOrDefault("ApiKey"); }
        catch (JsonException) { }
        return key is { Length: 64 } ? key : throw new InvalidDataException("Файл владельца Sentinel повреждён.");
    }

    // без файла владельца API закрыт полностью, а не открыт для всех
    public static IApplicationBuilder UseOwnerKey(this IApplicationBuilder app, string? key)
    {
        var expected = key is null ? null : Encoding.UTF8.GetBytes("Bearer " + key);
        return app.Use(async (http, next) =>
        {
            if (http.Request.Path.StartsWithSegments("/api"))
            {
                if (expected is null)
                {
                    http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return;
                }
                if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(http.Request.Headers.Authorization.ToString()), expected))
                {
                    http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    http.Response.Headers.WWWAuthenticate = "Bearer";
                    return;
                }
            }
            await next();
        });
    }
}
