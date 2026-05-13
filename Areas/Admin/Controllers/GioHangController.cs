using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Controllers;

namespace WebApp.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý đơn hàng (GioHang) trong Admin Area
    /// </summary>
    [Area("Admin")]
    public class GioHangController : BaseController
    {
        /// <summary>
        /// Hiển thị danh sách đơn hàng với phân trang và lọc
        /// GET: Admin/GioHang/Index
        /// </summary>
        public IActionResult Index(int page = 1, int pageSize = 20, string status = "all", string search = "")
        {
            try
            {
                var allOrders = Provider.GioHang.GetAll().ToList();
                
                // Lọc theo trạng thái
                if (status == "paid")
                {
                    allOrders = allOrders.Where(x => x.DaThanhToan == true).ToList();
                }
                else if (status == "unpaid")
                {
                    allOrders = allOrders.Where(x => x.DaThanhToan == false || x.DaThanhToan == null).ToList();
                }
                
                // Tìm kiếm theo MaGioHang
                if (!string.IsNullOrEmpty(search))
                {
                    allOrders = allOrders.Where(x => 
                        x.MaGioHang != null && x.MaGioHang.Contains(search, StringComparison.OrdinalIgnoreCase)
                    ).ToList();
                }
                
                // Nhóm theo MaGioHang để hiển thị theo đơn hàng
                var groupedOrders = allOrders
                    .GroupBy(x => x.MaGioHang)
                    .Select(g => new
                    {
                        MaGioHang = g.Key,
                        Items = g.ToList(),
                        TotalQuantity = g.Sum(x => x.SoLuong ?? 0),
                        TotalAmount = g.Sum(x => x.GiaThanhToan ?? 0),
                        NgayThanhToan = g.FirstOrDefault()?.NgayThanhToan,
                        DaThanhToan = g.FirstOrDefault()?.DaThanhToan ?? false,
                        IdKhachHang = g.FirstOrDefault()?.IdKhachHang
                    })
                    .OrderByDescending(x => x.NgayThanhToan ?? DateTime.MinValue)
                    .ToList();
                
                // Phân trang
                var totalItems = groupedOrders.Count;
                var paginatedOrders = groupedOrders
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();
                
                ViewBag.Page = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = totalItems;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
                ViewBag.Status = status;
                ViewBag.Search = search;
                
                // Thống kê
                ViewBag.TotalOrders = groupedOrders.Count;
                ViewBag.PaidOrders = groupedOrders.Count(x => x.DaThanhToan);
                ViewBag.UnpaidOrders = groupedOrders.Count(x => !x.DaThanhToan);
                ViewBag.TotalRevenue = groupedOrders.Where(x => x.DaThanhToan).Sum(x => x.TotalAmount);
                
                return View(paginatedOrders);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải danh sách đơn hàng: {ex.Message}";
                return View(new List<dynamic>());
            }
        }
        
        /// <summary>
        /// Xem chi tiết đơn hàng
        /// GET: Admin/GioHang/Details/{maGioHang}
        /// </summary>
        public IActionResult Details(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    TempData["Error"] = "Mã đơn hàng không hợp lệ";
                    return RedirectToAction(nameof(Index));
                }
                
                var orderItems = Provider.GioHang.GetByMaGioHang(id);
                if (orderItems == null || !orderItems.Any())
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng";
                    return RedirectToAction(nameof(Index));
                }
                
                // Lấy thông tin sản phẩm
                var orderDetails = orderItems.Select(item => new
                {
                    Item = item,
                    Product = Provider.HangHoa.GetById(item.IdHangHoa)
                }).ToList();
                
                // Lấy thông tin khách hàng nếu có
                var firstItem = orderItems.First();
                ViewBag.KhachHang = firstItem.IdKhachHang > 0 && firstItem.IdKhachHang != 1 
                    ? Provider.KhachHang.GetById(firstItem.IdKhachHang.ToString()) 
                    : null;
                
                ViewBag.MaGioHang = id;
                ViewBag.DaThanhToan = firstItem.DaThanhToan ?? false;
                ViewBag.NgayThanhToan = firstItem.NgayThanhToan;
                ViewBag.TotalAmount = orderItems.Sum(x => x.GiaThanhToan ?? 0);
                ViewBag.TotalQuantity = orderItems.Sum(x => x.SoLuong ?? 0);
                
                return View(orderDetails);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải chi tiết đơn hàng: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
        
        /// <summary>
        /// Cập nhật trạng thái thanh toán
        /// POST: Admin/GioHang/UpdateStatus
        /// </summary>
        [HttpPost]
        public IActionResult UpdateStatus(string maGioHang, bool daThanhToan)
        {
            try
            {
                var orderItems = Provider.GioHang.GetByMaGioHang(maGioHang);
                if (orderItems == null || !orderItems.Any())
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }
                
                foreach (var item in orderItems)
                {
                    item.DaThanhToan = daThanhToan;
                    if (daThanhToan && item.NgayThanhToan == null)
                    {
                        item.NgayThanhToan = DateTime.Now;
                    }
                    Provider.GioHang.Update(item);
                }
                
                var status = daThanhToan ? "đã thanh toán" : "chưa thanh toán";
                return Json(new { success = true, message = $"Đã cập nhật đơn hàng thành {status}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
        
        /// <summary>
        /// Xóa đơn hàng
        /// POST: Admin/GioHang/Delete
        /// </summary>
        [HttpPost]
        public IActionResult Delete(string maGioHang)
        {
            try
            {
                var orderItems = Provider.GioHang.GetByMaGioHang(maGioHang);
                if (orderItems == null || !orderItems.Any())
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }
                
                foreach (var item in orderItems)
                {
                    Provider.GioHang.Delete(item.Id);
                }
                
                return Json(new { success = true, message = "Đã xóa đơn hàng thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
    }
}

