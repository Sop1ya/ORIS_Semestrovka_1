using Semestrovka_1.Framework.ORM;
namespace Semestrovka_1.Models;

[Table("articles")]
public class Article : Entity
{
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Category { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int AuthorId { get; set; }
}
