extern alias dashboard;

using dashboard::Sentinel.Dashboard;
using Sentinel.IntegrationTests.Fixtures;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Sentinel.IntegrationTests.Dashboard;

public sealed class OwnerAccountTests
{
    private const string Email = "owner@example.com";
    private const string Password = "correct horse battery";

    [Fact]
    public void Create_StoresHashAndRandomKey()
    {
        using var first = OwnerFile.Missing();
        using var second = OwnerFile.Missing();
        OwnerAccount.Create(first.Path, Email, Password);
        OwnerAccount.Create(second.Path, Email, Password);

        var owner = OwnerAccount.Load(first.Path)!;

        Assert.DoesNotContain(Password, File.ReadAllText(first.Path));
        Assert.Matches("^[0-9A-F]{64}$", owner.ApiKey);
        Assert.NotEqual(owner.ApiKey, OwnerAccount.Load(second.Path)!.ApiKey);
        Assert.True(owner.Matches(" OWNER@example.com ", Password));
        Assert.False(owner.Matches(Email, Password + "1"));
    }

    [Fact]
    public void Create_EmailWithByteOrderMark_CanSignIn()
    {
        using var file = OwnerFile.Missing();
        OwnerAccount.Create(file.Path, "\uFEFF" + Email, Password);

        Assert.True(OwnerAccount.Load(file.Path)!.Matches(Email, Password));
    }

    [Fact]
    public void Create_ExistingFile_IsNotOverwritten()
    {
        using var file = OwnerFile.Missing();
        OwnerAccount.Create(file.Path, Email, Password);
        var before = File.ReadAllText(file.Path);

        Assert.Throws<IOException>(() => OwnerAccount.Create(file.Path, "other@example.com", Password));

        Assert.Equal(before, File.ReadAllText(file.Path));
    }

    [Theory]
    [InlineData("not-an-email", Password)]
    [InlineData("Owner <owner@example.com>", Password)]
    [InlineData(Email, "short")]
    [InlineData(Email, "              ")]
    public void Create_InvalidInput_DoesNotCreateFile(string email, string password)
    {
        using var file = OwnerFile.Missing();

        Assert.Throws<ArgumentException>(() => OwnerAccount.Create(file.Path, email, password));

        Assert.False(File.Exists(file.Path));
    }

    [Fact]
    public void Create_FileIsAvailableOnlyToCurrentUser()
    {
        using var file = OwnerFile.Missing();
        OwnerAccount.Create(file.Path, Email, Password);

        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file.Path));
            return;
        }
        var security = new FileInfo(file.Path).GetAccessControl();
        var rule = Assert.Single(security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>());
        Assert.True(security.AreAccessRulesProtected);
        Assert.Equal(WindowsIdentity.GetCurrent().User, rule.IdentityReference);
    }

    [Fact]
    public void Load_MissingFile_ReturnsNull()
    {
        using var file = OwnerFile.Missing();

        Assert.Null(OwnerAccount.Load(file.Path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Email":"owner@example.com","PasswordHash":"не base64","ApiKey":"short"}""")]
    public void Load_DamagedFile_Throws(string content)
    {
        using var file = OwnerFile.WithContent(content);

        Assert.Throws<InvalidDataException>(() => OwnerAccount.Load(file.Path));
    }
}
