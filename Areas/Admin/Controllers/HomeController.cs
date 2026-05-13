using Microsoft.AspNetCore.Mvc;
using System.Linq;
using WebApp.Models;
using WebApp.Controllers;

namespace WebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : BaseController
    {
        /// <summary>
        /// Trang Dashboard chính với thống kê tổng quan
        /// </summary>
        public IActionResult Index()
        {
            try
            {
                // Thống kê tổng quan
                var allOrders = Provider.GioHang.GetAll().ToList();
                var paidOrders = allOrders.Where(x => x.DaThanhToan == true).ToList();
                var groupedOrders = paidOrders.GroupBy(x => x.MaGioHang).ToList();
                
                ViewBag.TotalRevenue = paidOrders.Sum(x => x.GiaThanhToan ?? 0);
                ViewBag.TotalOrders = groupedOrders.Count;
                ViewBag.TotalProducts = Provider.HangHoa.GetAll().Count();
                ViewBag.TotalCustomers = Provider.KhachHang.GetAll().Count();
                
                // Doanh thu 30 ngày gần nhất
                var last30Days = DateTime.Now.AddDays(-30);
                var recentOrders = paidOrders
                    .Where(x => x.NgayThanhToan != null && x.NgayThanhToan >= last30Days)
                    .ToList();
                ViewBag.RevenueThisMonth = recentOrders.Sum(x => x.GiaThanhToan ?? 0);
                
                // Top 5 sản phẩm bán chạy
                var topProducts = paidOrders
                    .GroupBy(x => x.IdHangHoa)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        TotalSold = g.Sum(x => x.SoLuong ?? 0),
                        Product = Provider.HangHoa.GetById(g.Key)
                    })
                    .OrderByDescending(x => x.TotalSold)
                    .Take(5)
                    .ToList();
                ViewBag.TopProducts = topProducts;
                
                // Đơn hàng gần đây (10 đơn mới nhất)
                var recentOrdersList = groupedOrders
                    .Select(g => new
                    {
                        MaGioHang = g.Key,
                        NgayThanhToan = g.FirstOrDefault()?.NgayThanhToan,
                        TotalAmount = g.Sum(x => x.GiaThanhToan ?? 0),
                        ItemCount = g.Count()
                    })
                    .OrderByDescending(x => x.NgayThanhToan)
                    .Take(10)
                    .ToList();
                ViewBag.RecentOrders = recentOrdersList;
                
                // Thống kê đánh giá
                var allReviews = Provider.DanhGiaSanPham.GetAll().ToList();
                ViewBag.TotalReviews = allReviews.Count;
                ViewBag.PendingReviews = 0; // Model không có field duyệt
                ViewBag.AverageRating = allReviews.Any() ? allReviews.Average(x => x.SoSao ?? 0) : 0;
                
                // Thống kê theo ngày trong 7 ngày qua (cho chart)
                var last7Days = Enumerable.Range(0, 7)
                    .Select(i => DateTime.Now.AddDays(-i).Date)
                    .OrderBy(d => d)
                    .ToList();
                
                var dailyRevenue = last7Days.Select(day => new
                {
                    Date = day.ToString("dd/MM"),
                    Revenue = paidOrders
                        .Where(x => x.NgayThanhToan != null && x.NgayThanhToan.Value.Date == day)
                        .Sum(x => x.GiaThanhToan ?? 0)
                }).ToList();
                ViewBag.DailyRevenue = dailyRevenue;
                
                return View();
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải dashboard: {ex.Message}";
                return View();
            }
        }
    }
}
