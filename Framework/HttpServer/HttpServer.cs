using System.Net;
using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Handlers;

namespace Semestrovka_1;

public sealed class HttpServer : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly Handler handler;
    private readonly string prefix;
    private readonly string requestBasePath;

    public HttpServer(string host, string port, string path, Dictionary<string, string> pages, string? root = null)
    {
        prefix = $"http://{host}:{port}/{path.Trim('/')}/";
        listener.Prefixes.Add(prefix);
        requestBasePath = path.Trim('/');
        root ??= AppContext.BaseDirectory;
        handler = new ControllerHandler(path);
        handler.SetSuccessor(new StaticFileHandler(Path.Combine(root, "Static"), path, pages));
    }

    public async Task Start()
    {
        listener.Start();
        Console.WriteLine($"Сайт запущен: {prefix.Replace("*", "localhost").Replace("+", "localhost")}");
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync(); }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { break; }
            await Process(context);
        }
    }

    private async Task Process(HttpListenerContext context)
    {
        try
        {
            if (context.Request.ContentLength64 > ControllerHandler.BodyLimit(context.Request, requestBasePath))
                throw new HttpError(413, "Слишком большой запрос.");
            await handler.HandleRequest(context);
        }
        catch (Exception ex)
        {
            while (ex is System.Reflection.TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
            int status = ex is HttpError error ? error.Status : 500;
            if (status == 500) Console.Error.WriteLine(ex);
            try
            {
                context.Response.StatusCode = status;
                await Response.Write(context, Response.ErrorPage(status, status == 500 ? "Не удалось выполнить запрос. Попробуйте ещё раз." : ex.Message));
            }
            catch (Exception writeError) when (writeError is HttpListenerException or IOException or ObjectDisposedException) { }
        }
        finally
        {
            try { context.Response.Close(); }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or IOException) { }
        }
    }

    public void Stop() => listener.Stop();
    public void Dispose() => listener.Close();
}
