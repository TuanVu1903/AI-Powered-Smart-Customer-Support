using Dapper;
using System.Data;

namespace WebApp.Models
{
    public class TaiKhoanKhachHangRepository : BaseRepository
    {
        public TaiKhoanKhachHangRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<TaiKhoanKhachHang> GetAll()
        {
            return connection.Query<TaiKhoanKhachHang>("SELECT * FROM TaiKhoanKhachHang");
        }

        public TaiKhoanKhachHang GetById(long id)
        {
            return connection.QuerySingleOrDefault<TaiKhoanKhachHang>("SELECT * FROM TaiKhoanKhachHang WHERE id = 1", new { Id = id });
        }

        public TaiKhoanKhachHang GetByEmail(string email)
        {
            return connection.QuerySingleOrDefault<TaiKhoanKhachHang>("SELECT * FROM TaiKhoanKhachHang WHERE TaiKhoan = @Email", new { Email = email });
        }

        public dynamic Login(string username, string password)
        {
            TaiKhoanKhachHang user = connection.QuerySingleOrDefault<TaiKhoanKhachHang>("SELECT * FROM TaiKhoanKhachHang WHERE TaiKhoan = @Id", new { Id = username });
            if (user == null)
            {
                return new
                {
                    statusCode = 404,
                };
            }
            else
            {
                if(user.MatKhau == password)
                {
                    return new
                    {
                        statusCode = 200,
                        Id = user.Id,
                        KH = user.IdKhachHang
                    };
                }
                else
                {
                    return new
                    {
                        statusCode = 500
                    };
                }
            }
        }

        public void Add(TaiKhoanKhachHang account)
        {
            connection.Execute("INSERT INTO TaiKhoanKhachHang (TaiKhoan, MatKhau, idKhachHang, Active) VALUES (@TaiKhoan, @MatKhau, @idKhachHang, @Active)", account);
        }

        public void Update(TaiKhoanKhachHang account)
        {
            connection.Execute("UPDATE TaiKhoanKhachHang SET TaiKhoan = @TaiKhoan, MatKhau = @MatKhau, Avatar = @Avatar WHERE Id = @Id", account);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM TaiKhoanKhachHang WHERE id = @Id", new { Id = id });
        }
    }
}
