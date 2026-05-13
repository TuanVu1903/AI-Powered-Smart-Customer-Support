using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Controllers
{
    /// <summary>
    /// MVC Controller cho trang danh sách yêu thích
    /// </summary>
    public class DanhSachYeuThichController : Controller
    {
        private readonly WishlistService _wishlistService;
        private readonly ILogger<DanhSachYeuThichController> _logger;

        public DanhSachYeuThichController(WishlistService wishlistService, ILogger<DanhSachYeuThichController> logger)
        {
            _wishlistService = wishlistService;
            _logger = logger;
        }

        /// <summary>
        /// Trang danh sách yêu thích chính
        /// </summary>
        /// <param name="page">Trang hiện tại</param>
        /// <param name="search">Từ khóa tìm kiếm</param>
        /// <returns>View danh sách yêu thích</returns>
        public async Task<IActionResult> Index(int page = 1, string search = "")
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    // Chuyển hướng đến trang đăng nhập
                    TempData["ReturnUrl"] = Url.Action("Index", "DanhSachYeuThich");
                    TempData["Message"] = "Vui lòng đăng nhập để xem danh sách yêu thích";
                    return RedirectToAction("Login", "Account");
                }

                const int pageSize = 12;
                var result = await _wishlistService.LayDanhSachYeuThichAsync(idKhachHang, page, pageSize, search);

                ViewBag.CurrentPage = page;
                ViewBag.Search = search;
                ViewBag.TotalPages = result.TotalPages;
                ViewBag.TotalCount = result.TotalCount;
                ViewBag.HasPreviousPage = result.HasPreviousPage;
                ViewBag.HasNextPage = result.HasNextPage;

                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hiển thị trang danh sách yêu thích");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải danh sách yêu thích";
                return View(new WishlistPaginationResult());
            }
        }

        /// <summary>
        /// Trang danh sách yêu thích dạng grid (AJAX)
        /// </summary>
        /// <param name="page">Trang hiện tại</param>
        /// <param name="search">Từ khóa tìm kiếm</param>
        /// <returns>Partial view grid</returns>
        public async Task<IActionResult> Grid(int page = 1, string search = "")
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { success = false, message = "Chưa đăng nhập" });
                }

                const int pageSize = 12;
                var result = await _wishlistService.LayDanhSachYeuThichAsync(idKhachHang, page, pageSize, search);

                return PartialView("_WishlistGrid", result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải grid danh sách yêu thích");
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Thêm sản phẩm vào danh sách yêu thích (từ trang sản phẩm)
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm</param>
        /// <param name="ghiChu">Ghi chú</param>
        /// <returns>JSON result</returns>
        [HttpPost]
        public async Task<IActionResult> ThemVaoYeuThich(long idHangHoa, string? ghiChu = null)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = false, 
                        message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        requireLogin = true 
                    });
                }

                var result = await _wishlistService.ThemVaoDanhSachYeuThichAsync(idKhachHang, idHangHoa, ghiChu);
                
                return Json(new { 
                    success = result.Success, 
                    message = result.Message,
                    result = result.Result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm sản phẩm vào danh sách yêu thích: {ProductId}", idHangHoa);
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra, vui lòng thử lại sau" 
                });
            }
        }

        /// <summary>
        /// Xóa sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm</param>
        /// <returns>JSON result</returns>
        [HttpPost]
        public async Task<IActionResult> XoaKhoiYeuThich(long idHangHoa)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = false, 
                        message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        requireLogin = true 
                    });
                }

                var result = await _wishlistService.XoaKhoiDanhSachYeuThichAsync(idKhachHang, idHangHoa);
                
                return Json(new { 
                    success = result.Success, 
                    message = result.Message,
                    result = result.Result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa sản phẩm khỏi danh sách yêu thích: {ProductId}", idHangHoa);
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra, vui lòng thử lại sau" 
                });
            }
        }

        /// <summary>
        /// Toggle trạng thái yêu thích (AJAX)
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm</param>
        /// <param name="ghiChu">Ghi chú</param>
        /// <returns>JSON result</returns>
        [HttpPost]
        public async Task<IActionResult> ToggleYeuThich(long idHangHoa, string? ghiChu = null)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = false, 
                        message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        requireLogin = true 
                    });
                }

                var result = await _wishlistService.ToggleYeuThichAsync(idKhachHang, idHangHoa, ghiChu);
                
                // Thêm thông tin về trạng thái hiện tại
                bool isInWishlist = _wishlistService.KiemTraSanPhamYeuThich(idKhachHang, idHangHoa);
                
                return Json(new { 
                    success = result.Success, 
                    message = result.Message,
                    result = result.Result,
                    isInWishlist = isInWishlist,
                    action = isInWishlist ? "added" : "removed"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi toggle yêu thích sản phẩm: {ProductId}", idHangHoa);
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra, vui lòng thử lại sau" 
                });
            }
        }

        /// <summary>
        /// Kiểm tra sản phẩm có trong danh sách yêu thích không (AJAX)
        /// </summary>
        /// <param name="idHangHoa">ID sản phẩm</param>
        /// <returns>JSON result</returns>
        [HttpGet]
        public IActionResult KiemTraYeuThich(long idHangHoa)
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = true, 
                        isInWishlist = false,
                        message = "Chưa đăng nhập"
                    });
                }

                bool isInWishlist = _wishlistService.KiemTraSanPhamYeuThich(idKhachHang, idHangHoa);
                
                return Json(new { 
                    success = true, 
                    isInWishlist = isInWishlist,
                    message = isInWishlist ? "Đã có trong danh sách yêu thích" : "Chưa có trong danh sách yêu thích"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi kiểm tra sản phẩm yêu thích: {ProductId}", idHangHoa);
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra" 
                });
            }
        }

        /// <summary>
        /// Lấy số lượng sản phẩm trong danh sách yêu thích (AJAX)
        /// </summary>
        /// <returns>JSON result</returns>
        [HttpGet]
        public IActionResult LaySoLuongYeuThich()
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = true, 
                        count = 0,
                        message = "Chưa đăng nhập"
                    });
                }

                int count = _wishlistService.LaySoLuongSanPhamYeuThich(idKhachHang);
                
                return Json(new { 
                    success = true, 
                    count = count,
                    message = $"Có {count} sản phẩm yêu thích"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy số lượng sản phẩm yêu thích");
                return Json(new { 
                    success = false, 
                    count = 0,
                    message = "Có lỗi xảy ra" 
                });
            }
        }

        /// <summary>
        /// Xóa tất cả sản phẩm khỏi danh sách yêu thích
        /// </summary>
        /// <returns>JSON result</returns>
        [HttpPost]
        public async Task<IActionResult> XoaTatCa()
        {
            try
            {
                var idKhachHang = LayIdKhachHang();
                if (string.IsNullOrEmpty(idKhachHang))
                {
                    return Json(new { 
                        success = false, 
                        message = "Vui lòng đăng nhập để sử dụng chức năng này",
                        requireLogin = true 
                    });
                }

                var result = await _wishlistService.XoaTatCaDanhSachYeuThichAsync(idKhachHang);
                
                return Json(new { 
                    success = result.Success, 
                    message = result.Message,
                    result = result.Result,
                    data = result.Data
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa tất cả danh sách yêu thích");
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra, vui lòng thử lại sau" 
                });
            }
        }

        #region Private Methods

        /// <summary>
        /// Lấy ID khách hàng từ cookie
        /// </summary>
        /// <returns>ID khách hàng hoặc null</returns>
        private string? LayIdKhachHang()
        {
            var customerIdCookie = Request.Cookies["CustomerId"];
            return !string.IsNullOrEmpty(customerIdCookie) ? customerIdCookie : null;
        }

        #endregion
    }
}
