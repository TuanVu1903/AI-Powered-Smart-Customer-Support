using Dapper;
using System.Collections.Generic;
using System.Data;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    public class NhomHangRepository : BaseRepository
    {
        public NhomHangRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<NhomHang> GetAll()
        {   
            var sql = "SELECT Id, TenNhomHang, MoTa, HinhAnh FROM NhomHang";
            return connection.Query<NhomHang>(sql);
        }

        public NhomHang GetById(long id)
        {
            var sql = "SELECT * FROM NhomHang WHERE Id = @Id";
            return connection.QuerySingleOrDefault<NhomHang>(sql, new { Id = id });
        }
        
        public int Add(NhomHang nhomHang)
        {
            var sql = @"
                INSERT INTO NhomHang (TenNhomHang, MoTa, HinhAnh)
                VALUES (@TenNhomHang, @MoTa, @HinhAnh)";
            return connection.Execute(sql, nhomHang);
        }
        
        public int Update(NhomHang nhomHang)
        {
            var sql = @"
                UPDATE NhomHang 
                SET TenNhomHang = @TenNhomHang,
                    MoTa = @MoTa,
                    HinhAnh = @HinhAnh
                WHERE Id = @Id";
            return connection.Execute(sql, nhomHang);
        }
        
        public int Delete(long id)
        {
            var sql = "DELETE FROM NhomHang WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }
    }
}
