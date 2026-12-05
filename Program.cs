using System.Text.Json;
using Semestrovka_1;
using Semestrovka_1.DataAccess;
using Semestrovka_1.Framework;

try
{
    string root = AppContext.BaseDirectory;
    string settingsFile = Path.Combine(root, "settings.json");
    if (!File.Exists(settingsFile)) settingsFile = Path.Combine(root, "settings.example.json");
    var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(settingsFile)) ?? throw new InvalidOperationException("Не удалось прочитать settings.json.");
    settings.Database.Host = Environment.GetEnvironmentVariable("DB_HOST") ?? settings.Database.Host;
    settings.Database.Port = Environment.GetEnvironmentVariable("DB_PORT") ?? settings.Database.Port;
    settings.Database.Name = Environment.GetEnvironmentVariable("DB_NAME") ?? settings.Database.Name;
    settings.Database.Username = Environment.GetEnvironmentVariable("DB_USER") ?? settings.Database.Username;
    settings.Database.Password = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? settings.Database.Password;
    settings.Server.Host = Environment.GetEnvironmentVariable("SERVER_HOST") ?? settings.Server.Host;
    App.Root = root;
    Response.BasePath = "/" + settings.Server.Path.Trim('/');
    DatabaseInitializer.Initialize(settings, root);
    App.Configure(settings);
    if (args.Contains("--init-db")) return;
    using var server = new HttpServer(settings.Server.Host, settings.Server.Port, settings.Server.Path, settings.Pages, root);
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; server.Stop(); };
    await server.Start();
}
catch (Exception ex)
{
    Console.Error.WriteLine("Не удалось запустить приложение: " + ex.Message);
    Environment.ExitCode = 1;
}
