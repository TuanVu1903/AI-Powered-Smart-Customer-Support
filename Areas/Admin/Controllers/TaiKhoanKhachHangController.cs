using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Controllers;

namespace WebApp.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý tài khoản khách hàng trong Admin Area
    /// </summary>
    [Area("Admin")]
    public class TaiKhoanKhachHangController : BaseController
    {
        /// <summary>
        /// Hiển thị danh sách tài khoản khách hàng với phân trang
        /// GET: Admin/TaiKhoanKhachHang/Index
        /// </summary>
        public IActionResult Index(int page = 1, int pageSize = 20, string search = "")
        {
            try
            {
                var allAccounts = Provider.TaiKhoanKhachHang.GetAll().ToList();
                
                // Tìm kiếm theo username
                if (!string.IsNullOrEmpty(search))
                {
                    allAccounts = allAccounts.Where(x => 
                        (x.TaiKhoan != null && x.TaiKhoan.Contains(search, StringComparison.OrdinalIgnoreCase))
                    ).ToList();
                }
                
                // Sắp xếp theo Id
                allAccounts = allAccounts.OrderByDescending(x => x.Id).ToList();
                
                // Phân trang
                var totalItems = allAccounts.Count;
                var paginatedAccounts = allAccounts
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();
                
                // Lấy thông tin khách hàng tương ứng
                var accountsWithCustomer = paginatedAccounts.Select(account => new
                {
                    Account = account,
                    Customer = !string.IsNullOrEmpty(account.IdKhachHang) ? Provider.KhachHang.GetById(account.IdKhachHang) : null
                }).ToList();
                
                ViewBag.Page = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = totalItems;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
                ViewBag.Search = search;
                
                // Thống kê
                ViewBag.TotalAccounts = allAccounts.Count;
                ViewBag.ActiveAccounts = allAccounts.Count(x => x.Active == true);
                ViewBag.InactiveAccounts = allAccounts.Count(x => x.Active != true);
                
                return View(accountsWithCustomer);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải danh sách tài khoản: {ex.Message}";
                return View(new List<dynamic>());
            }
        }
        
        /// <summary>
        /// Xem chi tiết tài khoản
        /// GET: Admin/TaiKhoanKhachHang/Details/{id}
        /// </summary>
        public IActionResult Details(string id)
        {
            try
            {
                if (!long.TryParse(id, out long accountId))
                {
                    TempData["Error"] = "ID không hợp lệ";
                    return RedirectToAction(nameof(Index));
                }
                
                var account = Provider.TaiKhoanKhachHang.GetById(accountId);
                if (account == null)
                {
                    TempData["Error"] = "Không tìm thấy tài khoản";
                    return RedirectToAction(nameof(Index));
                }
                
                ViewBag.Customer = !string.IsNullOrEmpty(account.IdKhachHang) && long.TryParse(account.IdKhachHang, out long khId2) ? Provider.KhachHang.GetById(account.IdKhachHang) : null;
                
                // Lấy lịch sử đơn hàng
                if (!string.IsNullOrEmpty(account.IdKhachHang) && long.TryParse(account.IdKhachHang, out long khId))
                {
                    var orders = Provider.GioHang.GetAll()
                        .Where(x => x.IdKhachHang == khId && x.DaThanhToan == true)
                        .GroupBy(x => x.MaGioHang)
                        .Select(g => new
                        {
                            MaGioHang = g.Key,
                            NgayThanhToan = g.FirstOrDefault()?.NgayThanhToan,
                            TotalAmount = g.Sum(x => x.GiaThanhToan ?? 0),
                            TotalQuantity = g.Sum(x => x.SoLuong ?? 0)
                        })
                        .OrderByDescending(x => x.NgayThanhToan)
                        .Take(10)
                        .ToList();
                    
                    ViewBag.RecentOrders = orders;
                    ViewBag.TotalSpent = orders.Sum(x => x.TotalAmount);
                    ViewBag.TotalOrders = orders.Count;
                }
                
                return View(account);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải chi tiết tài khoản: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
        
        /// <summary>
        /// Kích hoạt/Vô hiệu hóa tài khoản
        /// POST: Admin/TaiKhoanKhachHang/ToggleStatus
        /// </summary>
        [HttpPost]
        public IActionResult ToggleStatus(string id)
        {
            try
            {
                if (!long.TryParse(id, out long accountId))
                {
                    return Json(new { success = false, message = "ID không hợp lệ" });
                }
                
                var account = Provider.TaiKhoanKhachHang.GetById(accountId);
                if (account == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản" });
                }
                
                account.Active = !account.Active;
                Provider.TaiKhoanKhachHang.Update(account);
                
                var status = account.Active == true ? "kích hoạt" : "vô hiệu hóa";
                return Json(new { success = true, message = $"Đã {status} tài khoản", active = account.Active });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
        
        /// <summary>
        /// Xóa tài khoản
        /// POST: Admin/TaiKhoanKhachHang/Delete
        /// </summary>
        [HttpPost]
        public IActionResult Delete(string id)
        {
            try
            {
                if (!long.TryParse(id, out long accountId))
                {
                    return Json(new { success = false, message = "ID không hợp lệ" });
                }
                
                var account = Provider.TaiKhoanKhachHang.GetById(accountId);
                if (account == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản" });
                }
                
                Provider.TaiKhoanKhachHang.Delete(accountId);
                
                return Json(new { success = true, message = "Đã xóa tài khoản thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
    }
}

