using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class PhanQuyenRepository : BaseRepository
    {
        public PhanQuyenRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<PhanQuyen> GetAll()
        {
            return connection.Query<PhanQuyen>("SELECT * FROM PhanQuyen");
        }

        public PhanQuyen GetByIdTaiKhoan(long idCN, long idTK)
        {
            return connection.QuerySingleOrDefault<PhanQuyen>("SELECT * FROM PhanQuyen WHERE idChucNang = @Id AND idTaiKhoanQuanLy = @ID2", new { Id = idCN, Id2 = idTK });
        }

        public void Add(PhanQuyen permission)
        {
            connection.Execute("INSERT INTO PhanQuyen (idChucNang, idVaiTro, Xem, Them, Xoa, Sua, Xuat) VALUES (@idChucNang, @idVaiTro, @Xem, @Them, @Xoa, @Sua, @Xuat)", permission);
        }

        public void Update(PhanQuyen permission)
        {
            connection.Execute("UPDATE PhanQuyen SET idChucNang = @idChucNang, idVaiTro = @idVaiTro, Xem = @Xem, Them = @Them, Xoa = @Xoa, Sua = @Sua, Xuat = @Xuat WHERE id = @Id", permission);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM PhanQuyen WHERE id = @Id", new { Id = id });
        }
    }
}
