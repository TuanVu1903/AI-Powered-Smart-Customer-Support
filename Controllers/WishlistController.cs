using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApp.Models;
using WebApp.Services;
using System.Security.Claims;

namespace WebApp.Controllers
{
    /// <summary>
    /// Controller xử lý các API endpoints cho chức năng danh sách yêu thích
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class WishlistController : ControllerBase
    {
        private readonly WishlistService _wishlistService;
        private readonly ILogger<WishlistController> _logger;

        public WishlistController(WishlistService wishlistService, ILogger<WishlistController> logger)
        {
            _wishlistService = wishlistService;
            _logger = logger;
        }

        /// <summary>
        /// Thêm sản phẩm vào danh sách yêu thích
        /// </summary>
        /// <param name="request">Thông tin sản phẩm cần thêm</param>
        /// <returns>Kết quả thao tác</returns>
        [HttpPost("add")]
        public async Task<IActionResult> ThemVaoDanhSachYeuThich([FromBody] WishlistRequest request)
        {
            try
            {
                // Validate request
                var (isValid, errorMessage) = _wishlistService.ValidateWishlistRequest(request);
                if (!isValid)
                {
                    return BadRequest(new WishlistResponse
                    {
                        Success = false,
                        Message = errorMessage,
                        Result = "VALIDATION_ERROR"
                    });
                }

                // Lấy ID khách hàng từ cookie hoặc claims
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        Result = "UNAUTHORIZED"
                    });
                }

                var result = await _wishlistService.ThemVaoDanhSachYeuThichAsync(idKhachHang, request.IdHangHoa, request.GhiChu);
                
                if (result.Success)
                    return Ok(result);
                else
                    return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm sản phẩm vào danh sách yêu thích: {ProductId}", request?.IdHangHoa);
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Xóa sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm cần xóa</param>
        /// <returns>Kết quả thao tác</returns>
        [HttpDelete("remove/{idHangHoa}")]
        public async Task<IActionResult> XoaKhoiDanhSachYeuThich(long idHangHoa)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        Result = "UNAUTHORIZED"
                    });
                }

                var result = await _wishlistService.XoaKhoiDanhSachYeuThichAsync(idKhachHang, idHangHoa);
                
                if (result.Success)
                    return Ok(result);
                else
                    return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa sản phẩm khỏi danh sách yêu thích: {ProductId}", idHangHoa);
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Toggle trạng thái yêu thích của sản phẩm
        /// </summary>
        /// <param name="request">Thông tin sản phẩm</param>
        /// <returns>Kết quả thao tác</returns>
        [HttpPost("toggle")]
        public async Task<IActionResult> ToggleYeuThich([FromBody] WishlistRequest request)
        {
            try
            {
                var (isValid, errorMessage) = _wishlistService.ValidateWishlistRequest(request);
                if (!isValid)
                {
                    return BadRequest(new WishlistResponse
                    {
                        Success = false,
                        Message = errorMessage,
                        Result = "VALIDATION_ERROR"
                    });
                }

                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        Result = "UNAUTHORIZED"
                    });
                }

                var result = await _wishlistService.ToggleYeuThichAsync(idKhachHang, request.IdHangHoa, request.GhiChu);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi toggle yêu thích sản phẩm: {ProductId}", request?.IdHangHoa);
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy danh sách yêu thích của khách hàng
        /// </summary>
        /// <param name="page">Trang hiện tại</param>
        /// <param name="pageSize">Số sản phẩm mỗi trang</param>
        /// <param name="search">Từ khóa tìm kiếm</param>
        /// <returns>Danh sách sản phẩm yêu thích</returns>
        [HttpGet("list")]
        public async Task<IActionResult> LayDanhSachYeuThich(int page = 1, int pageSize = 12, string search = "")
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để xem danh sách yêu thích",
                        Result = "UNAUTHORIZED"
                    });
                }

                var result = await _wishlistService.LayDanhSachYeuThichAsync(idKhachHang, page, pageSize, search);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = "Lấy danh sách yêu thích thành công",
                    Result = "SUCCESS",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách yêu thích");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Kiểm tra sản phẩm có trong danh sách yêu thích không
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm</param>
        /// <returns>True/False</returns>
        [HttpGet("check/{idHangHoa}")]
        public IActionResult KiemTraSanPhamYeuThich(long idHangHoa)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Ok(new WishlistResponse
                    {
                        Success = true,
                        Message = "Chưa đăng nhập",
                        Result = "NOT_LOGGED_IN",
                        Data = false
                    });
                }

                bool isInWishlist = _wishlistService.KiemTraSanPhamYeuThich(idKhachHang, idHangHoa);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = isInWishlist ? "Sản phẩm đã có trong danh sách yêu thích" : "Sản phẩm chưa có trong danh sách yêu thích",
                    Result = "SUCCESS",
                    Data = isInWishlist
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi kiểm tra sản phẩm yêu thích: {ProductId}", idHangHoa);
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy số lượng sản phẩm trong danh sách yêu thích
        /// </summary>
        /// <returns>Số lượng sản phẩm</returns>
        [HttpGet("count")]
        public IActionResult LaySoLuongSanPhamYeuThich()
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Ok(new WishlistResponse
                    {
                        Success = true,
                        Message = "Chưa đăng nhập",
                        Result = "NOT_LOGGED_IN",
                        Data = 0
                    });
                }

                int count = _wishlistService.LaySoLuongSanPhamYeuThich(idKhachHang);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = $"Có {count} sản phẩm trong danh sách yêu thích",
                    Result = "SUCCESS",
                    Data = count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy số lượng sản phẩm yêu thích");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy danh sách ID sản phẩm yêu thích (dùng cho việc đánh dấu trên giao diện)
        /// </summary>
        /// <returns>Danh sách ID sản phẩm</returns>
        [HttpGet("ids")]
        public IActionResult LayDanhSachIdSanPhamYeuThich()
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Ok(new WishlistResponse
                    {
                        Success = true,
                        Message = "Chưa đăng nhập",
                        Result = "NOT_LOGGED_IN",
                        Data = new List<long>()
                    });
                }

                var ids = _wishlistService.LayDanhSachIdSanPhamYeuThich(idKhachHang);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = "Lấy danh sách ID thành công",
                    Result = "SUCCESS",
                    Data = ids
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách ID sản phẩm yêu thích");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy sản phẩm yêu thích mới nhất
        /// </summary>
        /// <param name="soLuong">Số lượng sản phẩm</param>
        /// <returns>Danh sách sản phẩm yêu thích mới nhất</returns>
        [HttpGet("recent")]
        public IActionResult LayDanhSachYeuThichMoiNhat(int soLuong = 5)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Ok(new WishlistResponse
                    {
                        Success = true,
                        Message = "Chưa đăng nhập",
                        Result = "NOT_LOGGED_IN",
                        Data = new List<DanhSachYeuThichDto>()
                    });
                }

                var items = _wishlistService.LayDanhSachYeuThichMoiNhat(idKhachHang, soLuong);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = "Lấy danh sách thành công",
                    Result = "SUCCESS",
                    Data = items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách yêu thích mới nhất");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Xóa tất cả sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <returns>Kết quả thao tác</returns>
        [HttpDelete("clear")]
        public async Task<IActionResult> XoaTatCaDanhSachYeuThich()
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        Result = "UNAUTHORIZED"
                    });
                }

                var result = await _wishlistService.XoaTatCaDanhSachYeuThichAsync(idKhachHang);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa tất cả danh sách yêu thích");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy thống kê sản phẩm yêu thích phổ biến (public API)
        /// </summary>
        /// <param name="soLuong">Số lượng sản phẩm</param>
        /// <returns>Danh sách sản phẩm được yêu thích nhiều nhất</returns>
        [HttpGet("popular")]
        public IActionResult LayThongKeSanPhamYeuThichPhoBien(int soLuong = 10)
        {
            try
            {
                var items = _wishlistService.LayThongKeSanPhamYeuThichPhoBien(soLuong);
                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = "Lấy thống kê thành công",
                    Result = "SUCCESS",
                    Data = items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê sản phẩm yêu thích phổ biến");
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        /// <summary>
        /// Lấy chi tiết một item trong danh sách yêu thích
        /// </summary>
        /// <param name="id">ID của bản ghi wishlist</param>
        /// <returns>Thông tin chi tiết</returns>
        [HttpGet("detail/{id}")]
        public IActionResult LayChiTietYeuThich(long id)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Unauthorized(new WishlistResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để xem chi tiết",
                        Result = "UNAUTHORIZED"
                    });
                }

                var item = _wishlistService.LayChiTietYeuThich(id, idKhachHang);
                if (item == null)
                {
                    return NotFound(new WishlistResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm trong danh sách yêu thích",
                        Result = "NOT_FOUND"
                    });
                }

                return Ok(new WishlistResponse
                {
                    Success = true,
                    Message = "Lấy chi tiết thành công",
                    Result = "SUCCESS",
                    Data = item
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết sản phẩm yêu thích: {Id}", id);
                return StatusCode(500, new WishlistResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại sau",
                    Result = "INTERNAL_ERROR"
                });
            }
        }

        #region Private Methods

        /// <summary>
        /// Lấy ID khách hàng từ cookie hoặc claims
        /// </summary>
        /// <returns>ID khách hàng hoặc null</returns>
        private string? LayIdKhachHang()
        {
            // Thử lấy từ cookie trước (theo pattern hiện tại của dự án)
            var customerIdCookie = Request.Cookies["CustomerId"];
            if (!string.IsNullOrEmpty(customerIdCookie))
            {
                return customerIdCookie;
            }

            // Nếu không có cookie, thử lấy từ claims (nếu sử dụng JWT hoặc Identity)
            return _wishlistService.LayIdKhachHangTuClaims(User);
        }

        #endregion
    }
}
