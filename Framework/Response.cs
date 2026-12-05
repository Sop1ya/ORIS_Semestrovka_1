using System.Net;
using System.Text;
using System.Text.Json;

namespace Semestrovka_1.Framework;

public class HttpError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public static class Response
{
    public static string BasePath { get; set; } = "/connection";

    public static async Task Write(HttpListenerContext context, string text, string contentType = "text/html; charset=utf-8")
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        context.Response.ContentType = contentType;
        context.Response.ContentLength64 = bytes.Length;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (context.Request.HttpMethod != "HEAD") await context.Response.OutputStream.WriteAsync(bytes);
    }

    public static string Json(object value) => JsonSerializer.Serialize(value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    public static string Layout(string title, string body) => "<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"UTF-8\">"
        + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>" + WebUtility.HtmlEncode(title)
        + $" — UNO Wiki</title><link rel=\"stylesheet\" href=\"{BasePath}/css/site.css\"></head><body>"
        + $"<header><a class=\"logo\" href=\"{BasePath}/\">UNO <span>Wiki</span></a><nav>"
        + $"<a href=\"{BasePath}/cards/index\">Карты</a><a href=\"{BasePath}/articles/index\">Правила</a>"
        + $"<a href=\"{BasePath}/account/index\">Аккаунт</a>"
        + $"</nav></header><main>{body}</main>"
        + $"<footer>UNO Wiki</footer><script src=\"{BasePath}/js/site.js\" defer></script></body></html>";

    public static string ErrorPage(int status, string message) => Layout($"Ошибка {status}",
        $"<h1>Ошибка {status}</h1><p role=\"alert\">{WebUtility.HtmlEncode(message)}</p><a href=\"{BasePath}/\">На главную</a>");
}
