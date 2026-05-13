using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class NhanVienRepository : BaseRepository
    {
        public NhanVienRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<NhanVien> GetAll()
        {
            return connection.Query<NhanVien>("SELECT * FROM NhanVien");
        }

        public NhanVien GetById(long id)
        {
            return connection.QuerySingleOrDefault<NhanVien>("SELECT * FROM NhanVien WHERE id = @Id", new { Id = id });
        }

        public void Add(NhanVien employee)
        {
            connection.Execute("INSERT INTO NhanVien (MaNV, TenNhanVien, NgaySinh, GioiTinh) VALUES (@MaNV, @TenNhanVien, @NgaySinh, @GioiTinh)", employee);
        }

        public void Update(NhanVien employee)
        {
            connection.Execute("UPDATE NhanVien SET MaNV = @MaNV, TenNhanVien = @TenNhanVien, NgaySinh = @NgaySinh, GioiTinh = @GioiTinh WHERE id = @Id", employee);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM NhanVien WHERE id = @Id", new { Id = id });
        }
    }
}
