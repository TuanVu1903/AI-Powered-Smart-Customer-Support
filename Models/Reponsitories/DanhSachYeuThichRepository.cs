using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository cho bảng DanhSachYeuThich - xử lý tất cả thao tác database liên quan đến wishlist
    /// </summary>
    public class DanhSachYeuThichRepository : BaseRepository
    {
        public DanhSachYeuThichRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Thêm sản phẩm vào danh sách yêu thích
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="idHangHoa">ID hàng hóa</param>
        /// <param name="ghiChu">Ghi chú (tùy chọn)</param>
        /// <returns>Kết quả thao tác</returns>
        public WishlistResponse ThemVaoDanhSachYeuThich(string idKhachHang, long idHangHoa, string? ghiChu = null)
        {
            try
            {
                var result = connection.QuerySingle<dynamic>(
                    "sp_ThemVaoDanhSachYeuThich",
                    new { IdKhachHang = idKhachHang, IdHangHoa = idHangHoa, GhiChu = ghiChu },
                    commandType: CommandType.StoredProcedure
                );

                return new WishlistResponse
                {
                    Success = result.Result != "ERROR",
                    Message = result.Message,
                    Result = result.Result
                };
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Lỗi khi thêm vào danh sách yêu thích: {ex.Message}",
                    Result = "ERROR"
                };
            }
        }

        /// <summary>
        /// Xóa sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="idHangHoa">ID hàng hóa</param>
        /// <returns>Kết quả thao tác</returns>
        public WishlistResponse XoaKhoiDanhSachYeuThich(string idKhachHang, long idHangHoa)
        {
            try
            {
                var result = connection.QuerySingle<dynamic>(
                    "sp_XoaKhoiDanhSachYeuThich",
                    new { IdKhachHang = idKhachHang, IdHangHoa = idHangHoa },
                    commandType: CommandType.StoredProcedure
                );

                return new WishlistResponse
                {
                    Success = result.Result == "SUCCESS",
                    Message = result.Message,
                    Result = result.Result
                };
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Lỗi khi xóa khỏi danh sách yêu thích: {ex.Message}",
                    Result = "ERROR"
                };
            }
        }

        /// <summary>
        /// Lấy danh sách yêu thích của khách hàng với phân trang
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="page">Trang hiện tại</param>
        /// <param name="pageSize">Số sản phẩm mỗi trang</param>
        /// <param name="search">Từ khóa tìm kiếm</param>
        /// <returns>Danh sách sản phẩm yêu thích với thông tin phân trang</returns>
        public WishlistPaginationResult LayDanhSachYeuThich(string idKhachHang, int page = 1, int pageSize = 12, string search = "")
        {
            try
            {
                using var multi = connection.QueryMultiple(
                    "sp_LayDanhSachYeuThich",
                    new { IdKhachHang = idKhachHang, Page = page, PageSize = pageSize, Search = search },
                    commandType: CommandType.StoredProcedure
                );

                var items = multi.Read<DanhSachYeuThichDto>().ToList();
                var totalCount = multi.ReadSingle<int>();

                return new WishlistPaginationResult
                {
                    Items = items,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                // Log error (nếu có logging system)
                return new WishlistPaginationResult
                {
                    Items = new List<DanhSachYeuThichDto>(),
                    TotalCount = 0,
                    Page = page,
                    PageSize = pageSize
                };
            }
        }

        /// <summary>
        /// Kiểm tra sản phẩm có trong danh sách yêu thích không
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="idHangHoa">ID hàng hóa</param>
        /// <returns>True nếu sản phẩm đang trong wishlist</returns>
        public bool KiemTraSanPhamYeuThich(string idKhachHang, long idHangHoa)
        {
            try
            {
                var sql = "SELECT dbo.fn_KiemTraSanPhamYeuThich(@IdKhachHang, @IdHangHoa)";
                return connection.QuerySingle<bool>(sql, new { IdKhachHang = idKhachHang, IdHangHoa = idHangHoa });
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy số lượng sản phẩm trong danh sách yêu thích của khách hàng
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Số lượng sản phẩm yêu thích</returns>
        public int LaySoLuongSanPhamYeuThich(string idKhachHang)
        {
            try
            {
                var sql = @"
                    SELECT COUNT(*) 
                    FROM DanhSachYeuThich dsy
                    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
                    WHERE dsy.IdKhachHang = @IdKhachHang 
                        AND dsy.Active = 1 
                        AND h.Active = 1";
                
                return connection.QuerySingle<int>(sql, new { IdKhachHang = idKhachHang });
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Lấy danh sách ID sản phẩm yêu thích của khách hàng (dùng cho việc đánh dấu trên giao diện)
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Danh sách ID sản phẩm yêu thích</returns>
        public IEnumerable<long> LayDanhSachIdSanPhamYeuThich(string idKhachHang)
        {
            try
            {
                var sql = @"
                    SELECT dsy.IdHangHoa 
                    FROM DanhSachYeuThich dsy
                    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
                    WHERE dsy.IdKhachHang = @IdKhachHang 
                        AND dsy.Active = 1 
                        AND h.Active = 1";
                
                return connection.Query<long>(sql, new { IdKhachHang = idKhachHang });
            }
            catch
            {
                return new List<long>();
            }
        }

        /// <summary>
        /// Lấy sản phẩm yêu thích mới nhất của khách hàng
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="soLuong">Số lượng sản phẩm cần lấy</param>
        /// <returns>Danh sách sản phẩm yêu thích mới nhất</returns>
        public IEnumerable<DanhSachYeuThichDto> LayDanhSachYeuThichMoiNhat(string idKhachHang, int soLuong = 5)
        {
            try
            {
                var sql = @"
                    SELECT TOP (@SoLuong)
                        dsy.Id,
                        dsy.IdKhachHang,
                        dsy.IdHangHoa,
                        dsy.NgayThem,
                        dsy.GhiChu,
                        h.MaHangHoa,
                        h.TenHangHoa,
                        h.TenHangHoa_vi,
                        h.GiaBan,
                        h.UrlhinhAnhChinh,
                        h.MoTa,
                        nh.TenNhomHang
                    FROM DanhSachYeuThich dsy
                    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
                    LEFT JOIN NhomHang nh ON h.IdNhomHang = nh.Id
                    WHERE dsy.IdKhachHang = @IdKhachHang 
                        AND dsy.Active = 1
                        AND h.Active = 1
                    ORDER BY dsy.NgayThem DESC";
                
                return connection.Query<DanhSachYeuThichDto>(sql, new { IdKhachHang = idKhachHang, SoLuong = soLuong });
            }
            catch
            {
                return new List<DanhSachYeuThichDto>();
            }
        }

        /// <summary>
        /// Lấy thống kê sản phẩm yêu thích phổ biến nhất
        /// </summary>
        /// <param name="soLuong">Số lượng sản phẩm cần lấy</param>
        /// <returns>Danh sách sản phẩm được yêu thích nhiều nhất</returns>
        public IEnumerable<dynamic> LayThongKeSanPhamYeuThichPhoBien(int soLuong = 10)
        {
            try
            {
                var sql = @"
                    SELECT TOP (@SoLuong) *
                    FROM vw_ThongKeSanPhamYeuThich
                    WHERE SoLuotYeuThich > 0
                    ORDER BY SoLuotYeuThich DESC, NgayYeuThichGanNhat DESC";
                
                return connection.Query<dynamic>(sql, new { SoLuong = soLuong });
            }
            catch
            {
                return new List<dynamic>();
            }
        }

        /// <summary>
        /// Xóa tất cả sản phẩm khỏi danh sách yêu thích của khách hàng
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Số lượng sản phẩm đã xóa</returns>
        public int XoaTatCaDanhSachYeuThich(string idKhachHang)
        {
            try
            {
                var sql = @"
                    UPDATE DanhSachYeuThich 
                    SET Active = 0 
                    WHERE IdKhachHang = @IdKhachHang AND Active = 1";
                
                return connection.Execute(sql, new { IdKhachHang = idKhachHang });
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Lấy chi tiết một item trong danh sách yêu thích
        /// </summary>
        /// <param name="id">ID của bản ghi wishlist</param>
        /// <returns>Thông tin chi tiết</returns>
        public DanhSachYeuThichDto? LayChiTietYeuThich(long id)
        {
            try
            {
                var sql = @"
                    SELECT 
                        dsy.Id,
                        dsy.IdKhachHang,
                        dsy.IdHangHoa,
                        dsy.NgayThem,
                        dsy.GhiChu,
                        h.MaHangHoa,
                        h.TenHangHoa,
                        h.TenHangHoa_vi,
                        h.GiaBan,
                        h.UrlhinhAnhChinh,
                        h.MoTa,
                        nh.TenNhomHang
                    FROM DanhSachYeuThich dsy
                    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
                    LEFT JOIN NhomHang nh ON h.IdNhomHang = nh.Id
                    WHERE dsy.Id = @Id AND dsy.Active = 1";
                
                return connection.QuerySingleOrDefault<DanhSachYeuThichDto>(sql, new { Id = id });
            }
            catch
            {
                return null;
            }
        }
    }
}
