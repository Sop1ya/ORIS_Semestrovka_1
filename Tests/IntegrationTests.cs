using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Semestrovka_1.DataAccess;
using Semestrovka_1.Framework;
using Semestrovka_1.Framework.ORM;
using Semestrovka_1.Models;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]
namespace Semestrovka_1.Tests;

public class SiteFixture : IDisposable
{
    public Settings Settings { get; }
    private readonly HttpServer server;
    private readonly Task task;
    private readonly string url;

    public SiteFixture()
    {
        string settingsFile = Path.Combine(AppContext.BaseDirectory, "settings.json");
        if (!File.Exists(settingsFile)) settingsFile = Path.Combine(AppContext.BaseDirectory, "settings.example.json");
        Settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(settingsFile))!;
        Settings.Database.Name = "uno_wiki_tests";
        Settings.Database.Host = Environment.GetEnvironmentVariable("DB_HOST") ?? Settings.Database.Host;
        Settings.Database.Port = Environment.GetEnvironmentVariable("DB_PORT") ?? Settings.Database.Port;
        Settings.Database.Password = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? Settings.Database.Password;
        Settings.Database.Username = Environment.GetEnvironmentVariable("DB_USER") ?? Settings.Database.Username;
        App.Root = AppContext.BaseDirectory;
        DatabaseInitializer.Initialize(Settings, App.Root);
        App.Configure(Settings);
        using var portFinder = new TcpListener(IPAddress.Loopback, 0);
        portFinder.Start();
        int port = ((IPEndPoint)portFinder.LocalEndpoint).Port;
        portFinder.Stop();
        url = $"http://127.0.0.1:{port}/connection/";
        server = new HttpServer("127.0.0.1", port.ToString(), "connection", new(), App.Root);
        task = server.Start();
    }

    public HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() })
        { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(10) };

    public void Dispose()
    {
        server.Stop();
        task.GetAwaiter().GetResult();
        server.Dispose();
    }
}

public class IntegrationTests(SiteFixture site) : IClassFixture<SiteFixture>
{
    private static async Task<string> Token(HttpClient client, string page)
    {
        var response = await client.GetAsync(page);
        response.EnsureSuccessStatusCode();
        string html = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(Regex.Match(html, "name=\"csrf\" value=\"([^\"]+)\"").Groups[1].Value);
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string action, string token, params (string Key, string Value)[] fields)
    {
        var data = fields.ToDictionary(x => x.Key, x => x.Value);
        data["csrf"] = token;
        return client.PostAsync(action, new FormUrlEncodedContent(data));
    }

    [Fact]
    public void OrmCrudAndParametersWorkWithRealPostgres()
    {
        var orm = new MiniOrm<Article>(new DatabaseConnection(site.Settings));
        var entry = new Article { Title = "ORM test", Category = "Test", AuthorId = App.Users.FindByLogin("admin")!.Id, Content = "'; DROP TABLE cards; --" };
        try
        {
            int id = orm.Insert(entry);
            var loaded = orm.Find(id)!;
            Assert.Equal(entry.Content, loaded.Content);
            Assert.Equal(entry.AuthorId, loaded.AuthorId);
            entry.Content = "Updated article text";
            Assert.True(orm.Update(entry));
            Assert.Equal(entry.Content, orm.Find(id)!.Content);
            Assert.NotEmpty(App.Cards.All());
            Assert.Throws<ArgumentException>(() => orm.FindBy("id; DROP TABLE cards", 1));
        }
        finally { if (entry.Id > 0) orm.Delete(entry.Id); }
        Assert.Null(orm.Find(entry.Id));
        Assert.False(orm.Delete(entry.Id));
    }

    [Fact]
    public async Task InvalidRequestsAndRenderingExceptionDoNotStopServer()
    {
        using var client = site.Client();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("missing-file.png")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("cards/details?id=oops")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("cards/details?id=2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("admin/index")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PutAsync("cards/index", new StringContent(""))).StatusCode);
        string oldRoot = App.Root;
        try
        {
            App.Root = Path.Combine(oldRoot, "nonexistent-templates");
            Assert.Equal(HttpStatusCode.InternalServerError, (await client.GetAsync("cards/index")).StatusCode);
        }
        finally { App.Root = oldRoot; }
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("cards/index")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("")).StatusCode);
    }

    [Fact]
    public async Task AjaxReturnsFilteredDatabaseCardsAndDetailsRender()
    {
        using var client = site.Client();
        var cards = await client.GetStringAsync("cards/search?color=" + Uri.EscapeDataString("Красный") + "&type=action");
        var result = JsonSerializer.Deserialize<JsonElement[]>(cards)!;
        Assert.Equal(3, result.Length);
        Assert.All(result, card => Assert.True(card.GetProperty("isAction").GetBoolean()));
        int id = result[0].GetProperty("id").GetInt32();
        string html = await client.GetStringAsync("cards/details?id=" + id);
        Assert.Contains("detail-image", html);
        Assert.DoesNotContain("${", html);
        var image = await client.GetAsync(result[0].GetProperty("imagePath").GetString());
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task RegistrationValidationSessionAndPermissionsWork()
    {
        using var client = site.Client();
        string login = "test_" + Guid.NewGuid().ToString("N")[..12];
        try
        {
            string csrf = await Token(client, "account/register");
            var bad = await Post(client, "account/register", csrf, ("login", "!"), ("password", "123"));
            Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
            var mismatch = await Post(client, "account/register", csrf, ("login", login), ("password", "Password123"), ("confirmPassword", "Password456"));
            Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
            Assert.Contains("Пароли не совпадают.", await mismatch.Content.ReadAsStringAsync());
            var registered = await Post(client, "account/register", csrf, ("login", login), ("password", "Password123"), ("confirmPassword", "Password123"));
            Assert.Equal(HttpStatusCode.Found, registered.StatusCode);
            string profile = await client.GetStringAsync("account/index");
            Assert.Contains(login, profile);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("admin/index")).StatusCode);
            var noToken = await client.PostAsync("account/logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.Equal(HttpStatusCode.Forbidden, noToken.StatusCode);
            string newToken = await Token(client, "account/index");
            Assert.NotEqual(csrf, newToken);
            Assert.Equal(HttpStatusCode.Found, (await Post(client, "account/logout", newToken)).StatusCode);
            csrf = await Token(client, "account/login");
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Post(client, "account/login", csrf, ("login", login), ("password", "Wrong1234"))).StatusCode);
            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "account/login", csrf, ("login", login), ("password", "Password123"))).StatusCode);
        }
        finally
        {
            var user = App.Users.FindByLogin(login);
            if (user != null) App.Users.Delete(user.Id);
        }
    }

    [Fact]
    public async Task AdminCanManageCardsAndEditRules()
    {
        using var client = site.Client();
        string csrf = await Token(client, "account/login");
        Assert.Equal(HttpStatusCode.Found,
            (await Post(client, "account/login", csrf, ("login", "admin"), ("password", "Admin123!"))).StatusCode);
        csrf = await Token(client, "admin/card");
        string name = "Test " + Guid.NewGuid().ToString("N")[..10];
        int cardId = 0;
        var rules = App.Articles.Rules()!;
        string originalTitle = rules.Title, originalContent = rules.Content;
        try
        {
            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "admin/save-card", csrf, ("id", "0"), ("name", name),
                ("color", "Красный"), ("value", "3"), ("imagePath", "images/cards/red_3.png"), ("description", "Test card description"))).StatusCode);
            cardId = App.Cards.All().Single(c => c.Name == name).Id;
            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "admin/save-card", csrf, ("id", cardId.ToString()), ("name", name),
                ("color", "Красный"), ("value", "5"), ("imagePath", "images/cards/red_5.png"), ("description", "Updated description"))).StatusCode);
            Assert.Equal(5, App.Cards.Find(cardId)!.Value);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Post(client, "admin/save-card", csrf, ("id", cardId.ToString()), ("name", name),
                ("color", "Красный"), ("value", "bad"), ("imagePath", "../settings.json"), ("description", "Test description"))).StatusCode);

            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "admin/save-article", csrf, ("kind", "classic"), ("title", name),
                ("content", "[{\"Tag\":\"p\",\"Text\":\"<script>alert('x')</script>\"}]"))).StatusCode);
            string articleHtml = await client.GetStringAsync("articles/index");
            Assert.Contains(name, articleHtml);
            Assert.DoesNotContain("&lt;script&gt;", articleHtml);
            Assert.Contains("rules-columns", articleHtml);
            Assert.Contains("Домашние правила", articleHtml);
            using (var document = JsonDocument.Parse(App.Articles.Rules()!.Content))
                Assert.Equal("<script>alert('x')</script>", document.RootElement[0].GetProperty("Text").GetString());
            Assert.DoesNotContain("<script>alert", articleHtml);
            Assert.DoesNotContain("Все материалы", articleHtml);
            Assert.DoesNotContain("articles/details", articleHtml);
            Assert.Equal(HttpStatusCode.Found,
                (await client.GetAsync("articles/details?id=" + rules.Id)).StatusCode);
            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "admin/save-article", csrf, ("kind", "classic"), ("title", name),
                ("content", "[{\"Tag\":\"b\",\"Text\":\"Updated article content\",\"Color\":\"#ff0000\",\"Size\":\"5\"}]"))).StatusCode);
            Assert.Contains("Updated article content", App.Articles.Rules()!.Content);
            string longText = new string('я', RichText.MaxTextLength);
            string richContent = JsonSerializer.Serialize(new[] { new { Tag = "p", Text = longText } },
                new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.Cyrillic, System.Text.Unicode.UnicodeRanges.BasicLatin) });
            Assert.Equal(HttpStatusCode.Found,
                (await Post(client, "admin/save-article", csrf, ("kind", "classic"), ("title", name),
                ("content", richContent))).StatusCode);
            using (var document = JsonDocument.Parse(App.Articles.Rules()!.Content))
                Assert.Equal(longText, document.RootElement[0].GetProperty("Text").GetString());
            string oversizedContent = richContent.Replace(longText, longText + "я");
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Post(client, "admin/save-article", csrf, ("kind", "classic"), ("title", name),
                ("content", oversizedContent))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Post(client, "admin/delete", csrf, ("kind", "article"), ("id", rules.Id.ToString()))).StatusCode);
            string admin = await client.GetStringAsync("admin/index");
            Assert.Contains("kind=classic", admin);
            Assert.Contains("kind=home", admin);
            Assert.DoesNotContain("${", admin);
            foreach (var (kind, id) in new[] { ("card", cardId) })
                Assert.Equal(HttpStatusCode.Found, (await Post(client, "admin/delete", csrf, ("kind", kind), ("id", id.ToString()))).StatusCode);
            Assert.Null(App.Cards.Find(cardId));
        }
        finally
        {
            if (cardId > 0) App.Cards.Delete(cardId);
            rules.Title = originalTitle;
            rules.Content = originalContent;
            App.Articles.Update(rules);
        }
    }
}
