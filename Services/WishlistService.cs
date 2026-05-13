using WebApp.Models;
using WebApp.Models.Repositories;
using System.Security.Claims;

namespace WebApp.Services
{
    /// <summary>
    /// Service xử lý business logic cho chức năng danh sách yêu thích
    /// </summary>
    public class WishlistService
    {
        private readonly DanhSachYeuThichRepository _wishlistRepository;
        private readonly HangHoaRepository _hangHoaRepository;
        private readonly KhachHangRepository _khachHangRepository;

        public WishlistService(
            DanhSachYeuThichRepository wishlistRepository,
            HangHoaRepository hangHoaRepository,
            KhachHangRepository khachHangRepository)
        {
            _wishlistRepository = wishlistRepository;
            _hangHoaRepository = hangHoaRepository;
            _khachHangRepository = khachHangRepository;
        }

        /// <summary>
        /// Thêm sản phẩm vào danh sách yêu thích
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="idHangHoa">ID hàng hóa</param>
        /// <param name="ghiChu">Ghi chú (tùy chọn)</param>
        /// <returns>Kết quả thao tác</returns>
        public async Task<WishlistResponse> ThemVaoDanhSachYeuThichAsync(string idKhachHang, long idHangHoa, string? ghiChu = null)
        {
            try
            {
                // Kiểm tra khách hàng tồn tại
                var khachHang = _khachHangRepository.GetById(idKhachHang);
                if (khachHang == null)
                {
                    return new WishlistResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin khách hàng",
                        Result = "CUSTOMER_NOT_FOUND"
                    };
                }

                // Kiểm tra sản phẩm tồn tại và còn hoạt động
                var hangHoa = _hangHoaRepository.GetById(idHangHoa);
                if (hangHoa == null || !hangHoa.Active)
                {
                    return new WishlistResponse
                    {
                        Success = false,
                        Message = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh",
                        Result = "PRODUCT_NOT_FOUND"
                    };
                }

                // Thực hiện thêm vào wishlist
                var result = _wishlistRepository.ThemVaoDanhSachYeuThich(idKhachHang, idHangHoa, ghiChu);
                
                return result;
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Có lỗi xảy ra: {ex.Message}",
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
        public async Task<WishlistResponse> XoaKhoiDanhSachYeuThichAsync(string idKhachHang, long idHangHoa)
        {
            try
            {
                var result = _wishlistRepository.XoaKhoiDanhSachYeuThich(idKhachHang, idHangHoa);
                return result;
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Có lỗi xảy ra: {ex.Message}",
                    Result = "ERROR"
                };
            }
        }

        /// <summary>
        /// Toggle trạng thái yêu thích của sản phẩm (thêm nếu chưa có, xóa nếu đã có)
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="idHangHoa">ID hàng hóa</param>
        /// <param name="ghiChu">Ghi chú (chỉ dùng khi thêm mới)</param>
        /// <returns>Kết quả thao tác</returns>
        public async Task<WishlistResponse> ToggleYeuThichAsync(string idKhachHang, long idHangHoa, string? ghiChu = null)
        {
            try
            {
                // Kiểm tra sản phẩm có trong wishlist không
                bool isInWishlist = _wishlistRepository.KiemTraSanPhamYeuThich(idKhachHang, idHangHoa);

                if (isInWishlist)
                {
                    // Nếu đã có thì xóa
                    return await XoaKhoiDanhSachYeuThichAsync(idKhachHang, idHangHoa);
                }
                else
                {
                    // Nếu chưa có thì thêm
                    return await ThemVaoDanhSachYeuThichAsync(idKhachHang, idHangHoa, ghiChu);
                }
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Có lỗi xảy ra: {ex.Message}",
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
        public async Task<WishlistPaginationResult> LayDanhSachYeuThichAsync(string idKhachHang, int page = 1, int pageSize = 12, string search = "")
        {
            try
            {
                return _wishlistRepository.LayDanhSachYeuThich(idKhachHang, page, pageSize, search);
            }
            catch (Exception)
            {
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
                return _wishlistRepository.KiemTraSanPhamYeuThich(idKhachHang, idHangHoa);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy số lượng sản phẩm trong danh sách yêu thích
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Số lượng sản phẩm yêu thích</returns>
        public int LaySoLuongSanPhamYeuThich(string idKhachHang)
        {
            try
            {
                return _wishlistRepository.LaySoLuongSanPhamYeuThich(idKhachHang);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Lấy danh sách ID sản phẩm yêu thích (dùng cho việc đánh dấu trên giao diện)
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Danh sách ID sản phẩm yêu thích</returns>
        public IEnumerable<long> LayDanhSachIdSanPhamYeuThich(string idKhachHang)
        {
            try
            {
                return _wishlistRepository.LayDanhSachIdSanPhamYeuThich(idKhachHang);
            }
            catch
            {
                return new List<long>();
            }
        }

        /// <summary>
        /// Lấy sản phẩm yêu thích mới nhất
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <param name="soLuong">Số lượng sản phẩm</param>
        /// <returns>Danh sách sản phẩm yêu thích mới nhất</returns>
        public IEnumerable<DanhSachYeuThichDto> LayDanhSachYeuThichMoiNhat(string idKhachHang, int soLuong = 5)
        {
            try
            {
                return _wishlistRepository.LayDanhSachYeuThichMoiNhat(idKhachHang, soLuong);
            }
            catch
            {
                return new List<DanhSachYeuThichDto>();
            }
        }

        /// <summary>
        /// Xóa tất cả sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <param name="idKhachHang">ID khách hàng</param>
        /// <returns>Kết quả thao tác</returns>
        public async Task<WishlistResponse> XoaTatCaDanhSachYeuThichAsync(string idKhachHang)
        {
            try
            {
                int soLuongXoa = _wishlistRepository.XoaTatCaDanhSachYeuThich(idKhachHang);
                
                return new WishlistResponse
                {
                    Success = true,
                    Message = $"Đã xóa {soLuongXoa} sản phẩm khỏi danh sách yêu thích",
                    Result = "SUCCESS",
                    Data = soLuongXoa
                };
            }
            catch (Exception ex)
            {
                return new WishlistResponse
                {
                    Success = false,
                    Message = $"Có lỗi xảy ra: {ex.Message}",
                    Result = "ERROR"
                };
            }
        }

        /// <summary>
        /// Lấy thống kê sản phẩm yêu thích phổ biến
        /// </summary>
        /// <param name="soLuong">Số lượng sản phẩm</param>
        /// <returns>Danh sách sản phẩm được yêu thích nhiều nhất</returns>
        public IEnumerable<dynamic> LayThongKeSanPhamYeuThichPhoBien(int soLuong = 10)
        {
            try
            {
                return _wishlistRepository.LayThongKeSanPhamYeuThichPhoBien(soLuong);
            }
            catch
            {
                return new List<dynamic>();
            }
        }

        /// <summary>
        /// Lấy ID khách hàng từ Claims (dùng cho authenticated user)
        /// </summary>
        /// <param name="user">ClaimsPrincipal từ controller</param>
        /// <returns>ID khách hàng hoặc null nếu chưa đăng nhập</returns>
        public string? LayIdKhachHangTuClaims(ClaimsPrincipal user)
        {
            try
            {
                // Thử lấy từ các claim phổ biến
                var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? user.FindFirst("sub")?.Value
                          ?? user.FindFirst("userId")?.Value
                          ?? user.FindFirst("id")?.Value;

                return userId;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Validate request data cho wishlist operations
        /// </summary>
        /// <param name="request">WishlistRequest</param>
        /// <returns>Kết quả validation</returns>
        public (bool IsValid, string ErrorMessage) ValidateWishlistRequest(WishlistRequest request)
        {
            if (request == null)
                return (false, "Dữ liệu không hợp lệ");

            if (string.IsNullOrEmpty(request.IdKhachHang))
                return (false, "ID khách hàng không được để trống");

            if (request.IdHangHoa <= 0)
                return (false, "ID sản phẩm không hợp lệ");

            if (!string.IsNullOrEmpty(request.GhiChu) && request.GhiChu.Length > 500)
                return (false, "Ghi chú không được vượt quá 500 ký tự");

            return (true, "");
        }

        /// <summary>
        /// Lấy chi tiết một item trong danh sách yêu thích
        /// </summary>
        /// <param name="id">ID của bản ghi wishlist</param>
        /// <param name="idKhachHang">ID khách hàng (để verify ownership)</param>
        /// <returns>Thông tin chi tiết hoặc null</returns>
        public DanhSachYeuThichDto? LayChiTietYeuThich(long id, string idKhachHang)
        {
            try
            {
                var item = _wishlistRepository.LayChiTietYeuThich(id);
                
                // Verify ownership
                if (item != null && item.IdKhachHang != idKhachHang)
                    return null;
                    
                return item;
            }
            catch
            {
                return null;
            }
        }
    }
}
