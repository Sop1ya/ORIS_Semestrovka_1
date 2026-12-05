using System.Net;
using System.Reflection;
using System.Text;
using Semestrovka_1.Framework.Attributes;
using Semestrovka_1.Framework.Controllers;

namespace Semestrovka_1.Framework.Handlers;

internal class ControllerHandler : Handler
{
    private readonly string serverPath;

    public ControllerHandler(string serverPath)
    {
        this.serverPath = serverPath;
    }

    internal static int BodyLimit(HttpListenerRequest request, string serverPath)
    {
        string path = request.Url!.AbsolutePath.Trim('/');
        return request.HttpMethod == "POST"
            && path.Equals(serverPath + "/admin/save-article", StringComparison.OrdinalIgnoreCase)
            ? 512 * 1024
            : 64 * 1024;
    }

    private readonly Type[] controllers = Assembly.GetExecutingAssembly().GetTypes()
        .Where(t => t.IsDefined(typeof(HttpControllerAttribute))).ToArray();

    public override async Task HandleRequest(HttpListenerContext context)
    {
        string path = context.Request.Url!.AbsolutePath.Trim('/');
        string prefix = serverPath.Trim('/') + "/";
        if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) path = path[prefix.Length..];
        Type? type = null;
        string controllerRoute = "";
        foreach (Type controller in controllers)
        {
            HttpControllerAttribute? attribute = controller.GetCustomAttribute<HttpControllerAttribute>();

            if (attribute == null)
            {
                continue;
            }

            string route = attribute.Route;

            bool routeMatches = false;

            if (path.Equals(route, StringComparison.OrdinalIgnoreCase))
            {
                routeMatches = true;
            }

            if (path.StartsWith(route + "/", StringComparison.OrdinalIgnoreCase))
            {
                routeMatches = true;
            }

            if (routeMatches)
            {
                type = controller;
                controllerRoute = route;
                break;
            }
        }
        if (type == null)
        {
            if (Successor != null) await Successor.HandleRequest(context);
            return;
        }
        string action = path.Substring(controllerRoute.Length).Trim('/');

        if (action == "") action = "index";


        MethodInfo? method = null;
        bool actionExists = false;

        foreach (MethodInfo candidate in type.GetMethods())
        {
            foreach (GetAttribute attribute in candidate.GetCustomAttributes<GetAttribute>())
            {
                if (attribute.Route.Equals(action, StringComparison.OrdinalIgnoreCase))
                {
                    actionExists = true;

                    if (context.Request.HttpMethod == "GET")
                    {
                        method = candidate;
                    }
                }
            }

            foreach (PostAttribute attribute in candidate.GetCustomAttributes<PostAttribute>())
            {
                if (attribute.Route.Equals(action, StringComparison.OrdinalIgnoreCase))
                {
                    actionExists = true;

                    if (context.Request.HttpMethod == "POST")
                    {
                        method = candidate;
                    }
                }
            }

            if (method != null)
            {
                break;
            }
        }


        if (!actionExists)
        {
            throw new HttpError(404, "Страница не найдена.");
        }

        if (method == null)
        {
            throw new HttpError(405, "Метод не поддерживается.");
        }

        var instance = (ControllerBase)Activator.CreateInstance(type)!;
        instance.SetContext(context);
        if (context.Request.HttpMethod == "POST")
        {

            string contentType = context.Request.ContentType;

            if (contentType == null)
            {
                contentType = "";
            }

            string[] contentTypeParts = contentType.Split(';');
            contentType = contentTypeParts[0].Trim();

            if (!contentType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
            {
                throw new HttpError(415, "Ожидаются данные HTML-формы.");
            }

            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var buffer = new char[4096];
            var body = new StringBuilder();
            int read;

            int bodyLimit = BodyLimit(context.Request, serverPath.Trim('/'));
            while ((read = await reader.ReadAsync(buffer)) > 0)
            {
                body.Append(buffer, 0, read);
                if (body.Length > bodyLimit) throw new HttpError(413, "Слишком большой запрос.");
            }
            instance.Form = ParseForm(body.ToString());
            instance.ValidateCsrf();
        }
        object? result = method.Invoke(instance, null);

        if (result is string)
        {
            string html = (string)result;

            if (context.Response.StatusCode != 302)
            {
                await Response.Write(context, html, instance.ResponseType);
            }
        }
    }

    internal static Dictionary<string, string> ParseForm(string body)
    {
        var form = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string part in body.Split('&'))
        {
            if (part.Length > 0)
            {
                string[] pair = part.Split(new char[] { '=' }, 2);

                string key = WebUtility.UrlDecode(pair[0]);
                string value = "";

                if (pair.Length == 2)
                {
                    value = WebUtility.UrlDecode(pair[1]);
                }

                if (form.ContainsKey(key))
                {
                    throw new HttpError(400, "Поле формы передано несколько раз.");
                }

                form.Add(key, value);
            }
        }

        return form;
    }
}
