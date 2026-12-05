using Semestrovka_1.DataAccess;
using Semestrovka_1.Models;

namespace Semestrovka_1.Repositories;

public class CardRepository : Repository<Card>
{
    public CardRepository(DatabaseConnection database) : base(database)
    {
    }

    public List<Card> Search(string query, string color, string type)
    {
        var result = new List<Card>();
        foreach (Card card in All())
        {
            if (!card.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            if (color != "" && card.Color != color) continue;
            if (type == "action" && !card.IsAction) continue;
            if (type == "number" && card.IsAction) continue;
            if (type != "" && type != "action" && type != "number") continue;
            result.Add(card);
        }
        return result;
    }
}
