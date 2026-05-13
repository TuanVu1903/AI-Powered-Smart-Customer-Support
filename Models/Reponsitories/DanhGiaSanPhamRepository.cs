using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class DanhGiaSanPhamRepository : BaseRepository
    {
        public DanhGiaSanPhamRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<DanhGiaSanPham> GetAll()
        {
            return connection.Query<DanhGiaSanPham>("SELECT * FROM DanhGiaSanPham");
        }
        public IEnumerable<DanhGiaSanPham> GetAllByIdHangHoa(long idHangHoa)
        {
            return connection.Query<DanhGiaSanPham>("SELECT * FROM DanhGiaSanPham WHERE idHangHoa = @ID", new{ID = idHangHoa});
        }

        public DanhGiaSanPham GetById(long id)
        {
            return connection.QuerySingleOrDefault<DanhGiaSanPham>("SELECT * FROM DanhGiaSanPham WHERE id = @Id", new { Id = id });
        }
        public DanhGiaSanPham GetByKHSP(string? idkh, long idsp)
        {
            return connection.QuerySingleOrDefault<DanhGiaSanPham>("SELECT * FROM DanhGiaSanPham WHERE idKhachHang = @Id AND idHangHoa = @ID2", new { Id = idkh, ID2 = idsp });
        }

        public void Add(DanhGiaSanPham review)
        {
            connection.Execute("INSERT INTO DanhGiaSanPham (idHangHoa, idKhachHang, DanhGia, SoSao) VALUES (@idHangHoa, @idKhachHang, @DanhGia, @SoSao)", review);
        }

        public void Update(DanhGiaSanPham review)
        {
            connection.Execute("UPDATE DanhGiaSanPham SET idHangHoa = @idHangHoa, idKhachHang = @idKhachHang, DanhGia = @DanhGia, SoSao = @SoSao WHERE id = @Id", review);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM DanhGiaSanPham WHERE id = @Id", new { Id = id });
        }
    }
}
