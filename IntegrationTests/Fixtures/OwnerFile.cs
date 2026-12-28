using System.Security.Cryptography;
using System.Text.Json;

namespace Sentinel.IntegrationTests.Fixtures;

// временный файл владельца: тесты не читают настоящий owner.json разработчика
public sealed class OwnerFile : IDisposable
{
    private readonly string _directory =
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sentinel-tests-" + Guid.NewGuid().ToString("N"));

    public string Path => System.IO.Path.Combine(_directory, "owner.json");

    public string Key { get; private init; } = "";

    public static OwnerFile Missing() => new();

    public static OwnerFile WithContent(string content)
    {
        var file = new OwnerFile();
        file.Write(content);
        return file;
    }

    public static OwnerFile WithKey()
    {
        var file = new OwnerFile { Key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) };
        file.Write(JsonSerializer.Serialize(new { ApiKey = file.Key }));
        return file;
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private void Write(string content)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path, content);
    }
}
