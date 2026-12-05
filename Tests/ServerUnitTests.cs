using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Handlers;
using Xunit;

namespace Semestrovka_1.Tests;

public class ServerUnitTests
{
    [Fact]
    public void FormDecoderHandlesEscapingAndRejectsDuplicateFields()
    {
        var form = ControllerHandler.ParseForm("name=%D0%98%D0%B2%D0%B0%D0%BD+UNO&text=a%3Db%26c");
        Assert.Equal("Иван UNO", form["name"]);
        Assert.Equal("a=b&c", form["text"]);
        Assert.Equal(400, Assert.Throws<HttpError>(() => ControllerHandler.ParseForm("id=1&id=2")).Status);
    }

    [Fact]
    public void StaticPathCannotEscapeStaticDirectory()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "Static");
        Assert.Null(StaticFileHandler.ResolvePath(root, "../settings.json"));
        Assert.Null(StaticFileHandler.ResolvePath(root, "../Static-other/password.txt"));
        Assert.NotNull(StaticFileHandler.ResolvePath(root, "images/cards/red_0.png"));
    }

    [Fact]
    public void PasswordHashHasSaltAndChecksPassword()
    {
        string a = Passwords.Hash("Password123");
        Assert.NotEqual(a, Passwords.Hash("Password123"));
        Assert.True(Passwords.Verify("Password123", a));
        Assert.False(Passwords.Verify("wrong", a));
        Assert.False(Passwords.Verify("Password123", "broken"));
    }

    [Theory]
    [InlineData("abc_123", true)]
    [InlineData("ab", false)]
    [InlineData("<script>", false)]
    public void LoginValidation(string login, bool valid) => Assert.Equal(valid, Validation.Login(login));

    [Theory]
    [InlineData("person@example.com", true)]
    [InlineData("wrong@", false)]
    [InlineData("a b@example.com", false)]
    public void EmailValidation(string email, bool valid) => Assert.Equal(valid, Validation.Email(email));
}
