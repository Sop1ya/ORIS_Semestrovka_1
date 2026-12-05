using Semestrovka_1.Framework.ORM;
namespace Semestrovka_1.Models;

[Table("users")]
public class User : Entity
{
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
