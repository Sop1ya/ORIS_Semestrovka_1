using Semestrovka_1.DataAccess;
using Semestrovka_1.Models;
namespace Semestrovka_1.Repositories;
public class ArticleRepository : Repository<Article>
{
    public ArticleRepository(DatabaseConnection database) : base(database) { }
    public Article? Rules(string kind = "classic") => All().FirstOrDefault(a => a.Category == kind);
}