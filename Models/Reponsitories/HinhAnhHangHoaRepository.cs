using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class HinhAnhHangHoaRepository : BaseRepository
    {
        public HinhAnhHangHoaRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<HinhAnhHangHoa> GetAll()
        {
            return connection.Query<HinhAnhHangHoa>("SELECT * FROM HinhAnhHangHoa");
        }

        public HinhAnhHangHoa GetById(long id)
        {
            return connection.QuerySingleOrDefault<HinhAnhHangHoa>("SELECT * FROM HinhAnhHangHoa WHERE id = @Id", new { Id = id });
        }

        public void Add(HinhAnhHangHoa image)
        {
            connection.Execute("INSERT INTO HinhAnhHangHoa (URLHinhAnh, idHangHoa) VALUES (@URLHinhAnh, @idHangHoa)", image);
        }

        public void Update(HinhAnhHangHoa image)
        {
            connection.Execute("UPDATE HinhAnhHangHoa SET URLHinhAnh = @URLHinhAnh, idHangHoa = @idHangHoa WHERE id = @Id", image);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM HinhAnhHangHoa WHERE id = @Id", new { Id = id });
        }
    }
}
