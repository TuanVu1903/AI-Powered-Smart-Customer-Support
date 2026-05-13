using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository quản lý lịch sử sử dụng voucher
    /// </summary>
    public class VoucherUsageRepository : BaseRepository
    {
        public VoucherUsageRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Thêm bản ghi sử dụng voucher
        /// </summary>
        public int Add(VoucherUsage voucherUsage)
        {
            var sql = @"
                INSERT INTO VoucherUsage 
                (IdVoucher, IdKhachHang, MaGioHang, GiaTriDonHang, GiaTriGiam, NgaySuDung)
                VALUES 
                (@IdVoucher, @IdKhachHang, @MaGioHang, @GiaTriDonHang, @GiaTriGiam, @NgaySuDung)";
            return connection.Execute(sql, voucherUsage);
        }

        /// <summary>
        /// Lấy lịch sử sử dụng voucher của khách hàng
        /// </summary>
        public IEnumerable<VoucherUsage> GetByCustomer(string idKhachHang)
        {
            var sql = @"
                SELECT * 
                FROM VoucherUsage 
                WHERE IdKhachHang = @IdKhachHang 
                ORDER BY NgaySuDung DESC";
            return connection.Query<VoucherUsage>(sql, new { IdKhachHang = idKhachHang });
        }

        /// <summary>
        /// Lấy lịch sử sử dụng theo voucher
        /// </summary>
        public IEnumerable<VoucherUsage> GetByVoucher(long idVoucher)
        {
            var sql = @"
                SELECT * 
                FROM VoucherUsage 
                WHERE IdVoucher = @IdVoucher 
                ORDER BY NgaySuDung DESC";
            return connection.Query<VoucherUsage>(sql, new { IdVoucher = idVoucher });
        }

        /// <summary>
        /// Đếm số lần khách hàng đã sử dụng voucher
        /// </summary>
        public int CountUsageByCustomer(long idVoucher, string idKhachHang)
        {
            var sql = @"
                SELECT COUNT(*) 
                FROM VoucherUsage 
                WHERE IdVoucher = @IdVoucher AND IdKhachHang = @IdKhachHang";
            return connection.ExecuteScalar<int>(sql, new { IdVoucher = idVoucher, IdKhachHang = idKhachHang });
        }

        /// <summary>
        /// Lấy lịch sử theo mã giỏ hàng
        /// </summary>
        public VoucherUsage? GetByMaGioHang(string maGioHang)
        {
            var sql = @"
                SELECT * 
                FROM VoucherUsage 
                WHERE MaGioHang = @MaGioHang";
            return connection.QuerySingleOrDefault<VoucherUsage>(sql, new { MaGioHang = maGioHang });
        }

        /// <summary>
        /// Lấy thống kê sử dụng voucher với phân trang
        /// </summary>
        public IEnumerable<dynamic> GetUsageStatistics(int page, int pageSize)
        {
            var offset = (page - 1) * pageSize;
            var sql = @"
                SELECT 
                    vu.Id,
                    vu.IdVoucher,
                    v.MaVoucher,
                    v.TenVoucher,
                    vu.IdKhachHang,
                    vu.MaGioHang,
                    vu.GiaTriDonHang,
                    vu.GiaTriGiam,
                    vu.NgaySuDung
                FROM VoucherUsage vu
                INNER JOIN Voucher v ON vu.IdVoucher = v.Id
                ORDER BY vu.NgaySuDung DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return connection.Query(sql, new { Offset = offset, PageSize = pageSize });
        }

        /// <summary>
        /// Tổng số bản ghi sử dụng
        /// </summary>
        public int GetTotalCount()
        {
            var sql = "SELECT COUNT(*) FROM VoucherUsage";
            return connection.ExecuteScalar<int>(sql);
        }

        /// <summary>
        /// Tính tổng giá trị đã giảm cho voucher
        /// </summary>
        public decimal GetTotalDiscountByVoucher(long idVoucher)
        {
            var sql = @"
                SELECT ISNULL(SUM(GiaTriGiam), 0) 
                FROM VoucherUsage 
                WHERE IdVoucher = @IdVoucher";
            return connection.ExecuteScalar<decimal>(sql, new { IdVoucher = idVoucher });
        }
    }
}

