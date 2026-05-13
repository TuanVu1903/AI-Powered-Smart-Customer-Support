using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository quản lý Voucher
    /// </summary>
    public class VoucherRepository : BaseRepository
    {
        public VoucherRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Lấy tất cả voucher với phân trang và tìm kiếm
        /// </summary>
        public IEnumerable<Voucher> GetAllVoiPhanTrang(int page, int pageSize, string search = "")
        {
            var offset = (page - 1) * pageSize;
            var sql = @"
                SELECT *
                FROM Voucher
                WHERE 
                    MaVoucher COLLATE Vietnamese_CI_AI LIKE @Search OR
                    TenVoucher COLLATE Vietnamese_CI_AI LIKE @Search OR
                    MoTa COLLATE Vietnamese_CI_AI LIKE @Search
                ORDER BY CreatedDate DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return connection.Query<Voucher>(sql, new { Search = $"%{search}%", Offset = offset, PageSize = pageSize });
        }

        /// <summary>
        /// Đếm tổng số voucher theo điều kiện tìm kiếm
        /// </summary>
        public int GetTotalCount(string search = "")
        {
            var sql = @"
                SELECT COUNT(*)
                FROM Voucher
                WHERE 
                    MaVoucher COLLATE Vietnamese_CI_AI LIKE @Search OR
                    TenVoucher COLLATE Vietnamese_CI_AI LIKE @Search OR
                    MoTa COLLATE Vietnamese_CI_AI LIKE @Search";
            return connection.ExecuteScalar<int>(sql, new { Search = $"%{search}%" });
        }

        /// <summary>
        /// Lấy voucher theo ID
        /// </summary>
        public Voucher? GetById(long id)
        {
            var sql = "SELECT * FROM Voucher WHERE Id = @Id";
            return connection.QuerySingleOrDefault<Voucher>(sql, new { Id = id });
        }

        /// <summary>
        /// Lấy voucher theo mã voucher
        /// </summary>
        public Voucher? GetByMaVoucher(string maVoucher)
        {
            var sql = "SELECT * FROM Voucher WHERE MaVoucher = @MaVoucher COLLATE Vietnamese_CI_AI";
            return connection.QuerySingleOrDefault<Voucher>(sql, new { MaVoucher = maVoucher });
        }

        /// <summary>
        /// Lấy tất cả voucher đang hoạt động
        /// </summary>
        public IEnumerable<Voucher> GetAllActive()
        {
            var sql = @"
                SELECT * 
                FROM Voucher 
                WHERE Active = 1 
                  AND NgayBatDau <= GETDATE() 
                  AND NgayKetThuc >= GETDATE()
                ORDER BY CreatedDate DESC";
            return connection.Query<Voucher>(sql);
        }

        /// <summary>
        /// Lấy voucher có thể sử dụng cho khách hàng
        /// </summary>
        public IEnumerable<Voucher> GetAvailableForCustomer(string idKhachHang)
        {
            var sql = @"
                SELECT v.* 
                FROM Voucher v
                WHERE v.Active = 1 
                  AND v.NgayBatDau <= GETDATE() 
                  AND v.NgayKetThuc >= GETDATE()
                  AND (v.SoLuongToiDa IS NULL OR v.SoLuongDaSuDung < v.SoLuongToiDa)
                  AND (
                    v.SoLanSuDungToiDaMotKhachHang IS NULL 
                    OR (
                        SELECT COUNT(*) 
                        FROM VoucherUsage vu 
                        WHERE vu.IdVoucher = v.Id AND vu.IdKhachHang = @IdKhachHang
                    ) < v.SoLanSuDungToiDaMotKhachHang
                  )
                ORDER BY v.CreatedDate DESC";
            return connection.Query<Voucher>(sql, new { IdKhachHang = idKhachHang });
        }

        /// <summary>
        /// Thêm voucher mới
        /// </summary>
        public int Add(Voucher voucher)
        {
            var sql = @"
                INSERT INTO Voucher 
                (MaVoucher, TenVoucher, MoTa, LoaiGiamGia, GiaTriGiam, GiamToiDa, 
                 GiaTriDonHangToiThieu, NgayBatDau, NgayKetThuc, SoLuongToiDa, 
                 SoLanSuDungToiDaMotKhachHang, Active, CreatedDate)
                VALUES 
                (@MaVoucher, @TenVoucher, @MoTa, @LoaiGiamGia, @GiaTriGiam, @GiamToiDa, 
                 @GiaTriDonHangToiThieu, @NgayBatDau, @NgayKetThuc, @SoLuongToiDa, 
                 @SoLanSuDungToiDaMotKhachHang, @Active, @CreatedDate);
                SELECT CAST(SCOPE_IDENTITY() as bigint)";
            return connection.ExecuteScalar<int>(sql, voucher);
        }

        /// <summary>
        /// Cập nhật voucher
        /// </summary>
        public int Update(Voucher voucher)
        {
            var sql = @"
                UPDATE Voucher 
                SET 
                    MaVoucher = @MaVoucher,
                    TenVoucher = @TenVoucher,
                    MoTa = @MoTa,
                    LoaiGiamGia = @LoaiGiamGia,
                    GiaTriGiam = @GiaTriGiam,
                    GiamToiDa = @GiamToiDa,
                    GiaTriDonHangToiThieu = @GiaTriDonHangToiThieu,
                    NgayBatDau = @NgayBatDau,
                    NgayKetThuc = @NgayKetThuc,
                    SoLuongToiDa = @SoLuongToiDa,
                    SoLanSuDungToiDaMotKhachHang = @SoLanSuDungToiDaMotKhachHang,
                    Active = @Active,
                    UpdatedDate = GETDATE()
                WHERE Id = @Id";
            return connection.Execute(sql, voucher);
        }

        /// <summary>
        /// Xóa voucher
        /// </summary>
        public int Delete(long id)
        {
            var sql = "DELETE FROM Voucher WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// Vô hiệu hóa voucher (soft delete)
        /// </summary>
        public int Deactivate(long id)
        {
            var sql = @"
                UPDATE Voucher 
                SET Active = 0, UpdatedDate = GETDATE() 
                WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// Kiểm tra mã voucher có tồn tại không
        /// </summary>
        public bool IsVoucherCodeExists(string maVoucher, long? excludeId = null)
        {
            var sql = excludeId.HasValue
                ? "SELECT COUNT(*) FROM Voucher WHERE MaVoucher = @MaVoucher COLLATE Vietnamese_CI_AI AND Id != @ExcludeId"
                : "SELECT COUNT(*) FROM Voucher WHERE MaVoucher = @MaVoucher COLLATE Vietnamese_CI_AI";
            
            var count = connection.ExecuteScalar<int>(sql, new { MaVoucher = maVoucher, ExcludeId = excludeId });
            return count > 0;
        }

        /// <summary>
        /// Cập nhật số lượng đã sử dụng
        /// </summary>
        public int IncrementUsageCount(long id)
        {
            var sql = @"
                UPDATE Voucher 
                SET SoLuongDaSuDung = SoLuongDaSuDung + 1, 
                    UpdatedDate = GETDATE() 
                WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }
    }
}

