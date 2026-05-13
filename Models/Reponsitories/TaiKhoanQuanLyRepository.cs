using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class TaiKhoanQuanLyRepository : BaseRepository
    {
        public TaiKhoanQuanLyRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<TaiKhoanQuanLy> GetAll()
        {
            return connection.Query<TaiKhoanQuanLy>("SELECT * FROM TaiKhoanQuanLy");
        }

        public TaiKhoanQuanLy GetById(long id)
        {
            return connection.QuerySingleOrDefault<TaiKhoanQuanLy>("SELECT * FROM TaiKhoanQuanLy WHERE id = @Id", new { Id = id });
        }

        public void Add(TaiKhoanQuanLy account)
        {
            connection.Execute("INSERT INTO TaiKhoanQuanLy (TaiKhoan, MatKhau, idVaiTro, idNhanVien) VALUES (@TaiKhoan, @MatKhau, @idVaiTro, @idNhanVien)", account);
        }

        public void Update(TaiKhoanQuanLy account)
        {
            connection.Execute("UPDATE TaiKhoanQuanLy SET TaiKhoan = @TaiKhoan, MatKhau = @MatKhau, idVaiTro = @idVaiTro, idNhanVien = @idNhanVien WHERE id = @Id", account);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM TaiKhoanQuanLy WHERE id = @Id", new { Id = id });
        }
    }
}
