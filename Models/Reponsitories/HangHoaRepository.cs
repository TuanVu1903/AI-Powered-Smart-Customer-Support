using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    public class HangHoaRepository : BaseRepository
    {
        public HangHoaRepository(IDbConnection connection) : base(connection) { }

        // 1. Lấy danh sách hàng hóa với phân trang và tìm kiếm
        public IEnumerable<HangHoa> GetAllVoiPhanTrang(int page, int pageSize, string search = "")
        {
            var offset = (page - 1) * pageSize;
            // Simplified query for better performance - remove COLLATE
            var sql = @"
                SELECT *
                FROM HangHoa
                WHERE 
                    (@Search = '' OR 
                     TenHangHoa LIKE @Search OR
                     TenHangHoa_vi LIKE @Search OR
                     MaHangHoa LIKE @Search)
                ORDER BY Id DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return connection.Query<HangHoa>(sql, new { 
                Search = string.IsNullOrEmpty(search) ? "" : $"%{search}%", 
                Offset = offset, 
                PageSize = pageSize 
            });
        }


        // 2. Tổng số hàng hóa phù hợp với tìm kiếm
        public int GetTotalCount(string search = "")
        {
            // Simplified count query for performance
            var sql = @"
                SELECT COUNT(*)
                FROM HangHoa
                WHERE 
                    (@Search = '' OR 
                     TenHangHoa LIKE @Search OR
                     TenHangHoa_vi LIKE @Search OR
                     MaHangHoa LIKE @Search)";
            return connection.ExecuteScalar<int>(sql, new { 
                Search = string.IsNullOrEmpty(search) ? "" : $"%{search}%" 
            });
        }

        // 3. Lấy hàng hóa theo ID
        public HangHoa GetById(long id)
        {
            var sql = "SELECT * FROM HangHoa WHERE Id = @Id";
            return connection.QuerySingleOrDefault<HangHoa>(sql, new { Id = id });
        }

        // Lấy hàng hóa theo mã sản phẩm (Product Code)
        public HangHoa GetByProductCode(string productCode)
        {
            var sql = "SELECT * FROM HangHoa WHERE MaHangHoa = @ProductCode";
            return connection.QuerySingleOrDefault<HangHoa>(sql, new { ProductCode = productCode });
        }

        public HangHoa GetByIdK(long id)

        {
            var sql = "SELECT * FROM HangHoa WHERE URLHinhAnhChinh = @Id";
            return connection.QuerySingleOrDefault<HangHoa>(sql, new { Id = id+".jpg" });
        }
        public HangHoa GetByIdSearch(long id)
        {
            var sql = "SELECT * FROM HangHoa WHERE Id = @Id";
            return connection.QuerySingleOrDefault<HangHoa>(sql, new { Id = id });
        }
        // 4. Thêm mới hàng hóa
       public int Add(HangHoa hangHoa)
{
    var sql = @"
        INSERT INTO HangHoa 
        (MaHangHoa, idNhomHang, TenHangHoa, DonViTinh, GiaBan, URLHinhAnhChinh, MoTa, Active)
        VALUES 
        (@MaHangHoa, @idNhomHang, @TenHangHoa, @DonViTinh, @GiaBan, @UrlhinhAnhChinh, @MoTa, @Active)";
    return connection.Execute(sql, hangHoa);
}



        // 5. Cập nhật hàng hóa
        public int Update(HangHoa hangHoa)
        {
            var sql = @"
                UPDATE HangHoa 
                SET 
                    MaHangHoa = @MaHangHoa,
                    IdNhomHang = @IdNhomHang,
                    TenHangHoa = @TenHangHoa,
                    DonViTinh = @DonViTinh,
                    GiaBan = @GiaBan,
                    UrlhinhAnhChinh = @UrlhinhAnhChinh,
                    MoTa = @MoTa,
                    Active = @Active
                WHERE Id = @Id";
            return connection.Execute(sql, hangHoa);
        }

        // 6. Xóa hàng hóa
        public int Delete(long id)
        {
            var sql = "DELETE FROM HangHoa WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }
        public IEnumerable<HangHoa> LayHet()
        {
            return connection.Query<HangHoa>("SELECT * FROM HangHoa");
        }
        public IEnumerable<HangHoa> GetAll()
        {
            return connection.Query<HangHoa>("SELECT TOP 200 * FROM HangHoa WHERE Active = 1").ToList();
        }
        
        public IEnumerable<HangHoa> GetAllForSearch()
        {
            return connection.Query<HangHoa>("SELECT TOP 4 * FROM HangHoa WHERE Active = 1").ToList();
        }   
        public List<HangHoa> SearchByKey(string key)
        {
            string query = @"
                SELECT * 
                FROM HangHoa
                WHERE 
                    (TenHangHoa_vi IS NOT NULL AND TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE @Key)
                    OR TenHangHoa COLLATE Vietnamese_CI_AI LIKE @Key
                    OR MoTa COLLATE Vietnamese_CI_AI LIKE @Key
                ORDER BY 
                    CASE WHEN TenHangHoa_vi IS NOT NULL AND TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE @Key THEN 0 ELSE 1 END,
                    Id";
            var results = connection.Query<HangHoa>(query, new { Key = "%" + key + "%" }).ToList();
            return results;
        }

        public IEnumerable<HangHoa> GetRandomProductsForFlashSale(int count = 8)
        {
            string query = @"
                SELECT TOP (@Count) * 
                FROM HangHoa 
                WHERE Active = 1 AND GiaBan IS NOT NULL AND GiaBan > 0
                ORDER BY NEWID()";
            return connection.Query<HangHoa>(query, new { Count = count });
        }

    }
}
