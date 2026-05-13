using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class KhachHangRepository : BaseRepository
    {
        public KhachHangRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<KhachHang> GetAll()
        {
            return connection.Query<KhachHang>("SELECT * FROM KhachHang");
        }

        public KhachHang GetById(string id)
        {
            return connection.QuerySingleOrDefault<KhachHang>("SELECT * FROM KhachHang WHERE id = @Id", new { Id = id });
        }

        public void Add(KhachHang khachHang)
        {
            connection.Execute("INSERT INTO KhachHang (TenKhachHang, NgaySinh, NamSinh, GioiTinh, DiaChi, SDT, Active) VALUES (@TenKhachHang, @NgaySinh, @NamSinh, @GioiTinh, @DiaChi, @SDT, @Active)", khachHang);
        }

        public void Update(KhachHang khachHang)
        {
            connection.Execute("UPDATE KhachHang SET TenKhachHang = @TenKhachHang, NgaySinh = @NgaySinh, NamSinh = @NamSinh, GioiTinh = @GioiTinh, DiaChi = @DiaChi, SDT = @SDT, Active = @Active WHERE id = @Id", khachHang);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM KhachHang WHERE id = @Id", new { Id = id });
        }
    }
}
