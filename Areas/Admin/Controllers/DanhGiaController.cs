using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Controllers;

namespace WebApp.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý đánh giá sản phẩm trong Admin Area
    /// </summary>
    [Area("Admin")]
    public class DanhGiaController : BaseController
    {
        /// <summary>
        /// Hiển thị danh sách đánh giá với phân trang và lọc
        /// GET: Admin/DanhGia/Index
        /// </summary>
        public IActionResult Index(int page = 1, int pageSize = 20, string status = "all", string search = "")
        {
            try
            {
                var allReviews = Provider.DanhGiaSanPham.GetAll().ToList();
                
                // Tìm kiếm theo nội dung đánh giá
                if (!string.IsNullOrEmpty(search))
                {
                    allReviews = allReviews.Where(x => 
                        (x.DanhGia != null && x.DanhGia.Contains(search, StringComparison.OrdinalIgnoreCase))
                    ).ToList();
                }
                
                // Sắp xếp theo ngày mới nhất
                allReviews = allReviews.OrderByDescending(x => x.NgayDanhGia).ToList();
                
                // Phân trang
                var totalItems = allReviews.Count;
                var paginatedReviews = allReviews
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();
                
                // Lấy thông tin sản phẩm cho mỗi đánh giá
                var reviewsWithProduct = paginatedReviews.Select(review => new
                {
                    Review = review,
                    Product = review.IdHangHoa.HasValue ? Provider.HangHoa.GetById(review.IdHangHoa.Value) : null
                }).ToList();
                
                ViewBag.Page = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = totalItems;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
                ViewBag.Status = status;
                ViewBag.Search = search;
                
                // Thống kê
                ViewBag.TotalReviews = allReviews.Count;
                ViewBag.ApprovedReviews = 0; // Model không có field duyệt
                ViewBag.PendingReviews = 0;
                ViewBag.AverageRating = allReviews.Any() ? allReviews.Average(x => x.SoSao ?? 0) : 0;
                
                return View(reviewsWithProduct);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải danh sách đánh giá: {ex.Message}";
                return View(new List<dynamic>());
            }
        }
        
        
        /// <summary>
        /// Xóa đánh giá
        /// POST: Admin/DanhGia/Delete
        /// </summary>
        [HttpPost]
        public IActionResult Delete(long id)
        {
            try
            {
                var review = Provider.DanhGiaSanPham.GetById(id);
                if (review == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đánh giá" });
                }
                
                Provider.DanhGiaSanPham.Delete(id);
                
                return Json(new { success = true, message = "Đã xóa đánh giá thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
    }
}

