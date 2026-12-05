using System.Net;
using Semestrovka_1.Framework.Templating;
using Semestrovka_1.Models;

namespace Semestrovka_1.Framework.Controllers;

public abstract class ControllerBase
{
    protected HttpListenerContext Context { get; private set; } = null!;
    private Session? session;
    public Dictionary<string, string> Form { get; set; } = new();
    public string ResponseType { get; protected set; } = "text/html; charset=utf-8";
    protected string Base => Response.BasePath;
    protected Session Session
    {
        get
        {
            if (session != null) return session;
            string? token = Context.Request.Cookies["uno_session"]?.Value; //!!!!!!!!!!!!
            session = Sessions.Find(token);
            if (session == null)
            {
                token = Sessions.Create(null);
                session = Sessions.Find(token)!;
                SetCookie(token);
            }
            return session;
        }
    }
    protected User? CurrentUser
    {
        get
        {
            if (Session.UserId == null) return null;
            return App.Users.Find(Session.UserId.Value);
        }
    }
    internal void SetContext(HttpListenerContext context) => Context = context;
    protected string Field(string name)
    {
        if (Form.ContainsKey(name))
        {
            return Form[name].Trim();
        }

        return "";
    }
    protected string Query(string id)
    {
        string value = Context.Request.QueryString[id];

        if (value == null)
        {
            return "";
        }
        return value.Trim();
    }
    protected int Id(string value)
    {
        int id;

        if (int.TryParse(value, out id))
        {
            if (id > 0)
            {
                return id;
            }
        }

        throw new HttpError(400, "Некорректный идентификатор.");
    }

    protected string View(string file, object model)
    {
        string path = Path.Combine(App.Root, "Views", file);

        HtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

        return renderer.RenderFromFile(path, model);
    }
    protected string Page(string title, string file, object model)
    {
        string content = View(file, model);

        return Response.Layout(title, content);
    }
    protected string Redirect(string path)
    {
        Context.Response.StatusCode = 302;
        Context.Response.RedirectLocation = Base + path;
        return "";
    }
    protected User RequireAdmin()
    {
        var user = CurrentUser;
        if (user == null) throw new HttpError(401, "Войдите в аккаунт администратора через раздел «Аккаунт».");
        if (user.Role != "Admin") throw new HttpError(403, "Этот раздел доступен только администратору.");
        return user;
    }
    public void ValidateCsrf()
    {
        if (!Form.TryGetValue("csrf", out var token) || token != Session.Csrf)
            throw new HttpError(403, "Форма устарела. Обновите страницу и попробуйте ещё раз.");
    }
    protected void SignIn(int userId)
    {
        Sessions.Remove(Context.Request.Cookies["uno_session"]?.Value);
        string token = Sessions.Create(userId);
        session = Sessions.Find(token);
        SetCookie(token);
    }
    protected void SignOut()
    {
        Sessions.Remove(Context.Request.Cookies["uno_session"]?.Value);
        session = null;
        Context.Response.SetCookie(new Cookie("uno_session", "", Base + "/") { HttpOnly = true, Expires = DateTime.UtcNow.AddDays(-1) });
    }
    private void SetCookie(string token)
    {
        Context.Response.Headers.Add("Set-Cookie", $"uno_session={token}; Path={Base}/; HttpOnly; SameSite=Lax; Max-Age=14400");
    }
}
