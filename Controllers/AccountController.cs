using Npgsql;
using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Attributes;
using Semestrovka_1.Framework.Controllers;
using Semestrovka_1.Models;

namespace Semestrovka_1.Controllers;

[HttpController("account")]
public class AccountController : ControllerBase
{
    [Get("index")]
    public string Index()
    {
        var user = CurrentUser;
        if (user == null)
        {
            return LoginPage();
        }
        return Page("Аккаунт", "Account/Profile.html", new { Base, User = user, Csrf = Session.Csrf });
    }

    [Get("login")]
    public string LoginPage() => LoginForm("");

    private string LoginForm(string message)
    {
        return Page("Вход", "Account/Login.html", new { Base, Csrf = Session.Csrf, Message = message, Login = Field("login") });
    }

    [Post("login")]
    public string Login()
    {
        string login = Field("login").ToLowerInvariant();
        string password = Form.GetValueOrDefault("password", "");
        if (!Validation.Login(login) || !Validation.Password(password))
        {
            Context.Response.StatusCode = 400;
            return LoginForm("Логин: 3–30 латинских букв, цифр или _. Пароль: 8–100 символов.");
        }
        var user = App.Users.FindByLogin(login);
        if (user == null || !Passwords.Verify(password, user.PasswordHash))
        {
            Context.Response.StatusCode = 400;
            return LoginForm("Неверный логин или пароль.");
        }
        SignIn(user.Id);
        return Redirect("/account/index");
    }

    [Get("register")]
    public string RegisterPage() => RegisterForm("");

    private string RegisterForm(string message) => Page("Регистрация", "Account/Register.html",
        new { Base, Csrf = Session.Csrf, Message = message, Login = Field("login") });

    [Post("register")]
    public string Register()
    {
        string login = Field("login").ToLowerInvariant();
        string password = Form.GetValueOrDefault("password", "");
        if (!Validation.Login(login) || !Validation.Password(password))
        {
            Context.Response.StatusCode = 400;
            return RegisterForm("Логин: 3–30 латинских букв, цифр или _. Пароль: 8–100 символов.");
        }
        if (password != Form.GetValueOrDefault("confirmPassword", ""))
        {
            Context.Response.StatusCode = 400;
            return RegisterForm("Пароли не совпадают.");
        }
        if (App.Users.FindByLogin(login) != null)
        {
            Context.Response.StatusCode = 400;
            return RegisterForm("Этот логин уже занят.");
        }
        var user = new User { Login = login, PasswordHash = Passwords.Hash(password) };
        try { App.Users.Add(user); }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            Context.Response.StatusCode = 400;
            return RegisterForm("Этот логин уже занят.");
        }
        SignIn(user.Id);
        return Redirect("/account/index");
    }

    [Post("logout")]
    public string Logout()
    {
        SignOut();
        return Redirect("/");
    }
}
