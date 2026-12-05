using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Attributes;
using Semestrovka_1.Framework.Controllers;

namespace Semestrovka_1.Controllers;

[HttpController("cards")]
public class CardsController : ControllerBase
{
    [Get("index")]
    public string Index()
    {
        string query = Query("q");
        if (query.Length > 100) throw new HttpError(400, "Слишком длинный поисковый запрос.");
        return Page("Каталог карт", "Cards/Cards.html", new { Base, Query = query, Cards = App.Cards.Search(query, "", "") });
    }

    [Get("details")]
    public string Details()
    {
        int id = Id(Query("id"));
        var card = App.Cards.Find(id);
        if (card == null) throw new HttpError(404, "Карта не найдена.");
        return Page(card.Name, "Cards/Details.html", new { Base, Card = card });
    }

    [Get("search")]
    public string Search()
    {
        ResponseType = "application/json; charset=utf-8";
        string query = Query("q");
        if (query.Length > 100) throw new HttpError(400, "Слишком длинный поисковый запрос.");
        return Response.Json(App.Cards.Search(query, Query("color"), Query("type")));
    }
}
