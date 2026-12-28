using Microsoft.AspNetCore.Identity;
using System.Net.Mail;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace Sentinel.Dashboard;

public sealed record OwnerAccount(string Email, string PasswordHash, string ApiKey)
{
    public const string FileSetting = "SENTINEL_OWNER_FILE";

    private static string Resolve(string? file) => !string.IsNullOrWhiteSpace(file) ? Path.GetFullPath(file)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sentinel", "owner.json");

    public static OwnerAccount? Load(string? file)
    {
        var path = Resolve(file);
        if (!File.Exists(path)) return null;
        OwnerAccount? owner = null;
        try { owner = JsonSerializer.Deserialize<OwnerAccount>(File.ReadAllText(path)); }
        catch (JsonException) { }
        return owner is { Email.Length: > 0, PasswordHash.Length: > 0, ApiKey.Length: 64 } &&
            Convert.TryFromBase64String(owner.PasswordHash, new byte[owner.PasswordHash.Length], out _)
            ? owner : throw new InvalidDataException("Файл владельца Sentinel повреждён. Удалите его и повторите --setup-owner.");
    }

    public bool Matches(string email, string password)
    {
        if (password.Length is < 1 or > 256) return false;
        var result = new PasswordHasher<string>().VerifyHashedPassword(Email, PasswordHash, password);
        return result != PasswordVerificationResult.Failed &&
            string.Equals(Email, email.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static int Setup()
    {
        try
        {
            Console.Write("Почта владельца: ");
            var email = Console.ReadLine()?.Trim() ?? "";
            var password = ReadPassword("Пароль (12–256 символов): ");
            if (password != ReadPassword("Повторите пароль: ")) throw new ArgumentException("Пароли не совпадают.");
            Create(Environment.GetEnvironmentVariable(FileSetting), email, password);
            Console.WriteLine("Владелец создан. Перезапустите API и Dashboard.");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    public static void Create(string? file, string email, string password)
    {
        // PowerShell при вводе через конвейер ставит в начало невидимый BOM
        email = email.Trim('\uFEFF').Trim();
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Введите корректную почту.");
        if (password.Length is < 12 or > 256 || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Длина пароля — от 12 до 256 символов.");
        var path = Resolve(file);
        if (File.Exists(path))
            throw new IOException($"Владелец уже создан: {path}. Для сброса удалите файл и повторите команду.");

        var owner = new OwnerAccount(email, new PasswordHasher<string>().HashPassword(email, password),
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var output = CreatePrivate(path);
        JsonSerializer.Serialize(output, owner);
    }

    private static FileStream CreatePrivate(string path)
    {
        if (!OperatingSystem.IsWindows())
            return new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
            });

        // без наследования: в общей папке файл не должен достаться другим пользователям
        var security = new FileSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!,
            FileSystemRights.FullControl, AccessControlType.Allow));
        return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.None, 4096, FileOptions.None, security);
    }

    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var buffer = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return buffer.ToString(); }
            if (key.Key == ConsoleKey.Backspace && buffer.Length > 0) buffer.Length--;
            if (!char.IsControl(key.KeyChar)) buffer.Append(key.KeyChar);
        }
    }
}
