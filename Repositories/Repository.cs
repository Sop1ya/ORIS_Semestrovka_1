using Semestrovka_1.DataAccess;
using Semestrovka_1.Framework.ORM;
using Semestrovka_1.Models;

namespace Semestrovka_1.Repositories;

public class Repository<T> where T : Entity, new()
{
    protected readonly MiniOrm<T> Orm;

    public Repository(DatabaseConnection database)
    {
        Orm = new MiniOrm<T>(database);
    }
    public List<T> All() => Orm.All();
    public T? Find(int id) => Orm.Find(id);
    public int Add(T item) => Orm.Insert(item);
    public bool Update(T item) => Orm.Update(item);
    public bool Delete(int id) => Orm.Delete(id);
}
