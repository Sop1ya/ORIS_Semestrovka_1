using System.Net;

namespace Semestrovka_1.Framework.Handlers;

internal class StaticFileHandler(string staticPath, string serverPath, Dictionary<string, string> pages) : Handler
{
    public static string? ResolvePath(string root, string relative)
    {
        string directory = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string file = Path.GetFullPath(Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar)));
        return file.StartsWith(directory, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ? file : null;
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        if (context.Request.HttpMethod != "GET" && context.Request.HttpMethod != "HEAD") throw new HttpError(405, "Метод не поддерживается.");
        string path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath);
        string prefix = "/" + serverPath.Trim('/');
        if (path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)) path = path[(prefix.Length + 1)..];
        else path = path.Trim('/');
        if (pages.TryGetValue(path, out var page)) path = page;
        if (string.IsNullOrEmpty(path)) path = "MainPage.html";
        string? file = ResolvePath(staticPath, path);
        if (file == null) throw new HttpError(403, "Недопустимый путь.");
        if (!File.Exists(file)) throw new HttpError(404, "Страница не найдена.");
        byte[] bytes;
        if (Path.GetExtension(file).Equals(".html", StringComparison.OrdinalIgnoreCase))
        {
            string html = await File.ReadAllTextAsync(file);
            html = html.Replace("/connection/", prefix + "/");
            bytes = System.Text.Encoding.UTF8.GetBytes(html);
        }
        else
        {
            bytes = await File.ReadAllBytesAsync(file);
        }
        context.Response.ContentType = ContentTypes.Types.GetValueOrDefault(Path.GetExtension(file).ToLowerInvariant(), "application/octet-stream");
        context.Response.ContentLength64 = bytes.Length;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (context.Request.HttpMethod != "HEAD") await context.Response.OutputStream.WriteAsync(bytes);
    }
}
