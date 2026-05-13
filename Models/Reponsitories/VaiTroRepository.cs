using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class VaiTroRepository : BaseRepository
    {
        public VaiTroRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<VaiTro> GetAll()
        {
            return connection.Query<VaiTro>("SELECT * FROM VaiTro");
        }

        public VaiTro GetById(long id)
        {
            return connection.QuerySingleOrDefault<VaiTro>("SELECT * FROM VaiTro WHERE id = @Id", new { Id = id });
        }

        public void Add(VaiTro role)
        {
            connection.Execute("INSERT INTO VaiTro (TenVaiTro, MoTa) VALUES (@TenVaiTro, @MoTa)", role);
        }

        public void Update(VaiTro role)
        {
            connection.Execute("UPDATE VaiTro SET TenVaiTro = @TenVaiTro, MoTa = @MoTa WHERE id = @Id", role);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM VaiTro WHERE id = @Id", new { Id = id });
        }
    }
}
