using Microsoft.AspNetCore.Mvc;
using System.Linq;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Controllers 
{
    public class ProductController : BaseController
    {
        [HttpGet("/Product")]
        public IActionResult Index(string? category = null, string? search = null, string? sortBy = "Featured", 
            int page = 1, int pageSize = 12, double? minPrice = null, double? maxPrice = null)
        {
            // Lấy thông tin khách hàng nếu đã đăng nhập
            var IDKH = Request.Cookies["CustomerId"];
            var IDTK = Request.Cookies["AccountId"];
            
            // Allow guest users
            ViewBag.IsGuest = false;
            if (!string.IsNullOrEmpty(IDKH))
            {
                if (IDKH.StartsWith("GUEST_"))
                {
                    ViewBag.IsGuest = true;
                    ViewBag.KH = null;
                }
                else if (long.TryParse(IDKH, out long khId))
                {
                    ViewBag.KH = Provider.KhachHang.GetById(IDKH);
                    if (!string.IsNullOrEmpty(IDTK) && long.TryParse(IDTK, out long accountId))
                    {
                        ViewBag.Avatar = Provider.TaiKhoanKhachHang.GetById(accountId)?.Avatar;
                    }
                }
                else
                {
                    // Invalid CustomerId - treat as guest
                    ViewBag.IsGuest = true;
                    ViewBag.KH = null;
                }
            }
            else
            {
                // Create guest session
                IDKH = "GUEST_" + Guid.NewGuid().ToString();
                Response.Cookies.Append("CustomerId", IDKH, new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(7),
                    HttpOnly = true
                });
                ViewBag.IsGuest = true;
            }

            // Lấy tất cả sản phẩm hoặc lọc theo category/search
            var allProducts = Provider.HangHoa.GetAll()?.ToList() ?? new List<HangHoa>();
            
            // Lọc theo category nếu có
            if (!string.IsNullOrEmpty(category) && long.TryParse(category, out long categoryId))
            {
                allProducts = allProducts.Where(p => p.IdNhomHang == categoryId).ToList();
            }
            
            // Lọc theo search key nếu có
            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                allProducts = allProducts.Where(p => 
                    (!string.IsNullOrEmpty(p.TenHangHoa) && p.TenHangHoa.ToLower().Contains(searchLower)) ||
                    (!string.IsNullOrEmpty(p.TenHangHoa_vi) && p.TenHangHoa_vi.ToLower().Contains(searchLower))
                ).ToList();
            }
            
            // Lọc theo giá nếu có
            if (minPrice.HasValue && minPrice.Value > 0)
            {
                allProducts = allProducts.Where(p => p.GiaBan >= minPrice.Value).ToList();
            }
            
            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                allProducts = allProducts.Where(p => p.GiaBan <= maxPrice.Value).ToList();
            }
            
            // Sắp xếp
            switch (sortBy)
            {
                case "Price: Low to High":
                    allProducts = allProducts.OrderBy(p => p.GiaBan).ToList();
                    break;
                case "Price: High to Low":
                    allProducts = allProducts.OrderByDescending(p => p.GiaBan).ToList();
                    break;
                case "Newest Arrivals":
                    allProducts = allProducts.OrderByDescending(p => p.Id).ToList(); // Sắp xếp theo ID thay vì NgayTao
                    break;
                default: // Featured
                    allProducts = allProducts.OrderBy(p => p.Id).ToList();
                    break;
            }
            
            // Phân trang
            var totalCount = allProducts.Count;
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            var paginatedProducts = allProducts.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            // Truyền dữ liệu vào ViewBag
            ViewBag.Products = paginatedProducts;
            ViewBag.TotalCount = totalCount;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = totalPages;
            ViewBag.Category = category;
            ViewBag.Search = search;
            ViewBag.SortBy = sortBy;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Categories = Provider.NhomHang.GetAll()?.ToList() ?? new List<NhomHang>();
            
            return View("Index");
        }
    }
}
