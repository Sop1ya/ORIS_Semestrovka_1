using Npgsql;
using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Attributes;
using Semestrovka_1.Framework.Controllers;
using Semestrovka_1.Models;

namespace Semestrovka_1.Controllers;

[HttpController("admin")]
public class AdminController : ControllerBase
{
    private static readonly string[] Colors = { "Красный", "Синий", "Зелёный", "Жёлтый", "Особая" };

    [Get("index")]
    public string Index()
    {
        RequireAdmin();
        return Page("Административная панель", "Admin/AdminPage.html",
            new { Base, Csrf = Session.Csrf, Cards = App.Cards.All(), Classic = App.Articles.Rules("classic"), Home = App.Articles.Rules("home") });
    }

    [Get("card")]
    public string Card()
    {
        RequireAdmin();
        Card card;
        string id = Query("id");
        if (id == "")
        {
            card = new Card { Color = "Красный", ImagePath = "images/cards/red_0.png" };
        }
        else
        {
            var found = App.Cards.Find(Id(id));
            if (found == null) throw new HttpError(404, "Карта не найдена.");
            card = found;
        }
        return CardForm(card, "");
    }

    private string CardForm(Card card, string message) => Page("Редактор карты", "Admin/Card.html",
        new { 
            Base, 
            Csrf = Session.Csrf, 
            Card = card, 
            Message = message,
            Colors = Colors.Select(color => new { 
                Name = color, 
                Selected = color == card.Color }).ToList() });

    [Post("save-card")]
    public string SaveCard()
    {
        RequireAdmin();
        if (!int.TryParse(Field("id"), out int id) || id < 0) throw new HttpError(400, "Некорректный идентификатор.");
        if (id > 0 && App.Cards.Find(id) == null) throw new HttpError(404, "Карта не найдена.");
        bool validNumber = int.TryParse(Field("value"), out int value) && value >= 0 && value <= 9;
        var card = new Card
        {
            Id = id, Name = Field("name"), Color = Field("color"), Value = value,
            IsAction = Field("isAction") == "true", Description = Field("description"), ImagePath = Field("imagePath")
        };
        bool validImage = System.Text.RegularExpressions.Regex.IsMatch(card.ImagePath, @"^images/cards/[a-z0-9_]+\.png$")
            && File.Exists(Path.Combine(App.Root, "Static", card.ImagePath));
        if (!validNumber || !Validation.Text(card.Name, 2, 80) || !Colors.Contains(card.Color)
            || !Validation.Text(card.Description, 3, 500) || !validImage)
        {
            Context.Response.StatusCode = 400;
            return CardForm(card, "Проверьте название, цвет, значение 0–9, описание и путь существующего PNG из images/cards.");
        }
        try
        {
            if (id == 0) App.Cards.Add(card); else App.Cards.Update(card);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            Context.Response.StatusCode = 400;
            return CardForm(card, "Карта с таким названием и цветом уже существует.");
        }
        return Redirect("/admin/index");
    }

    [Get("article")]
    public string Article()
    {
        RequireAdmin();
        string kind = Query("kind");
        if (kind != "classic" && kind != "home") throw new HttpError(400, "Неизвестный раздел правил.");
        var article = App.Articles.Rules(kind);
        if (article == null) throw new HttpError(404, "Правила пока не добавлены.");
        return ArticleForm(article, "");
    }
    private string ArticleForm(Article article, string message) => Page("Редактор правил", "Admin/Rouls.html",
        new { Base, Csrf = Session.Csrf, Rouls = article, Message = message, RichText.MaxTextLength });

    [Post("save-article")]
    public string SaveArticle()
    {
        RequireAdmin();
        string kind = Field("kind");
        if (kind != "classic" && kind != "home") throw new HttpError(400, "Неизвестный раздел правил.");
        var article = App.Articles.Rules(kind);
        if (article == null) throw new HttpError(404, "Правила пока не добавлены.");
        article.Title = Field("title");
        try { article.Content = RichText.Normalize(Field("content")); }
        catch (System.Text.Json.JsonException)
        {
            Context.Response.StatusCode = 400;
            return ArticleForm(article, $"Проверьте текст и форматирование. Лимит текста — {RichText.MaxTextLength} символов.");
        }

        if (!Validation.Text(article.Title, 3, 120))
        {
            Context.Response.StatusCode = 400;
            return ArticleForm(article, "Заголовок должен содержать от 3 до 120 символов.");
        }
        App.Articles.Update(article);
        return Redirect("/admin/index");
    }

    [Post("delete")]
    public string Delete()
    {
        RequireAdmin();
        int id = Id(Field("id"));
        string kind = Field("kind");
        bool deleted;
        if (kind == "card")
        {
            deleted = App.Cards.Delete(id);
        }
        else
        {
            throw new HttpError(400, "Неизвестный тип записи.");
        }
        if (!deleted) throw new HttpError(404, "Запись уже удалена.");
        return Redirect("/admin/index");
    }
}
