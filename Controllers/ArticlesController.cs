using Semestrovka_1.Framework;
using Semestrovka_1.Framework.Attributes;
using Semestrovka_1.Framework.Controllers;
namespace Semestrovka_1.Controllers;

[HttpController("articles")]
public class ArticlesController : ControllerBase
{
    [Get("index")]
    public string Index()
    {
        var classic = App.Articles.Rules("classic");
        var home = App.Articles.Rules("home");
        if (classic == null || home == null) throw new HttpError(404, "Правила пока не добавлены.");
        return Page("Правила UNO", "Articles/Index.html", new { Base, Classic = classic, Home = home });
    }

    [Get("details")]
    public string Details() => Redirect("/articles/index");
}