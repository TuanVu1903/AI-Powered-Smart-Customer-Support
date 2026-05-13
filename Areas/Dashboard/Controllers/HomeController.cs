using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using WebApp.Models;
using WebApp.Controllers;
namespace WebApp.Areas.Dashboard.Controllers
{
    [Area("Dashboard")]
    public class HomeController : BaseController
    {
        public IActionResult Index()
        {
            try
            {
                // Thống kê cơ bản
                var allProducts = Provider.HangHoa.GetAll().ToList();
                var allCustomers = Provider.KhachHang.GetAll().ToList();
                var allOrders = Provider.GioHang.GetAll().Where(x => x.DaThanhToan == true).ToList();
                
                ViewBag.TotalProducts = allProducts.Count;
                ViewBag.TotalCustomers = allCustomers.Count;
                ViewBag.TotalOrders = allOrders.Count;
                ViewBag.TotalRevenue = allOrders.Sum(x => x.GiaThanhToan ?? 0);
                
                // Thống kê đơn hàng trong 30 ngày gần nhất
                var last30Days = DateTime.Now.AddDays(-30);
                ViewBag.RecentOrders = allOrders.Count(x => x.NgayThanhToan >= last30Days);
                
                // Top sản phẩm bán chạy
                var topProducts = allOrders
                    .Where(x => x.IdHangHoa != null)
                    .GroupBy(x => x.IdHangHoa)
                    .Select(g => new {
                        ProductId = g.Key,
                        TotalQuantity = g.Sum(x => x.SoLuong ?? 0)
                    })
                    .OrderByDescending(x => x.TotalQuantity)
                    .Take(5)
                    .ToList();

                var topProductsDetail = topProducts.Select(x => new {
                    Product = allProducts.FirstOrDefault(p => p.Id == x.ProductId),
                    TotalQuantity = x.TotalQuantity
                }).Where(x => x.Product != null).ToList();
                
                ViewBag.TopProducts = topProductsDetail;
                
                // Thống kê theo nhóm hàng
                var allCategories = Provider.NhomHang.GetAll().ToList();
                var categoryStats = allCategories
                    .Select(nh => new {
                        Category = nh,
                        ProductCount = allProducts.Count(h => h.IdNhomHang == nh.Id)
                    })
                    .ToList();
                
                ViewBag.CategoryStats = categoryStats;
                
                // Giao dịch gần đây
                ViewBag.RecentTransactions = allOrders
                    .OrderByDescending(x => x.NgayThanhToan)
                    .Take(5)
                    .ToList();

                //ViewBag.SalesMonthly = Provider.Invoice.GetSalesMonthly(DateTime.Now.Year);
                return View("Dashboard");
            }
            catch (Exception ex)
            {
                // Log lỗi nếu cần
                ViewBag.ErrorMessage = ex.Message;
                return View("Dashboard");
            }
        }
        //[HttpGet]
        //public IActionResult SalesCategory(int year)
        //{
        //    return Json(Provider.Invoice.GetSalesByCategory(year));
        //}
        //[HttpGet]
        //public IActionResult SalesCategoryMonth(int month)
        //{
        //    return Json(Provider.Invoice.GetSalesByCategoryMonth(month));
        //}
    }
}
