using Semestrovka_1.Framework.ORM;
namespace Semestrovka_1.Models;

[Table("cards")]
public class Card : Entity
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public int Value { get; set; }
    public bool IsAction { get; set; }
    public string ImagePath { get; set; } = "";
    public string Description { get; set; } = "";
}
