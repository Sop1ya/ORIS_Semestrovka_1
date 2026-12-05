using Semestrovka_1.DataAccess;
using Semestrovka_1.Repositories;
namespace Semestrovka_1;

public static class App
{
    public static string Root { get; set; } = AppContext.BaseDirectory;
    public static UserRepository Users { get; private set; } = null!;
    public static CardRepository Cards { get; private set; } = null!;
    public static ArticleRepository Articles { get; private set; } = null!;
    public static void Configure(Settings settings)
    {
        var database = new DatabaseConnection(settings);
        Users = new UserRepository(database);
        Cards = new CardRepository(database);
        Articles = new ArticleRepository(database);
    }
}
