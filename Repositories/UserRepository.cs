using Semestrovka_1.DataAccess;
using Semestrovka_1.Models;

namespace Semestrovka_1.Repositories;

public class UserRepository : Repository<User>
{
    public UserRepository(DatabaseConnection database) : base(database)
    {
    }

    public User? FindByLogin(string login) => Orm.FindBy(nameof(User.Login), login.ToLowerInvariant());
}
