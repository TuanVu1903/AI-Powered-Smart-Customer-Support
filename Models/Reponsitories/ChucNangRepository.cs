using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class ChucNangRepository : BaseRepository
    {
        public ChucNangRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<ChucNang> GetAll()
        {
            return connection.Query<ChucNang>("SELECT * FROM ChucNang");
        }

        public ChucNang GetById(long id)
        {
            return connection.QuerySingleOrDefault<ChucNang>("SELECT * FROM ChucNang WHERE id = @Id", new { Id = id });
        }

        public void Add(ChucNang function)
        {
            connection.Execute("INSERT INTO ChucNang (TenChucNang) VALUES (@TenChucNang)", function);
        }

        public void Update(ChucNang function)
        {
            connection.Execute("UPDATE ChucNang SET TenChucNang = @TenChucNang WHERE id = @Id", function);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM ChucNang WHERE id = @Id", new { Id = id });
        }
    }
}
