using Microsoft.AspNetCore.Mvc;
using System.Linq;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Controllers 
{
    public class HomeController : BaseController
    {
        private readonly IAprioriService _aprioriService;
        
        public HomeController(IAprioriService aprioriService)
        {
            _aprioriService = aprioriService;
        }
        [HttpGet("/")]
        public IActionResult Index()
        {
            var IDKH = Request.Cookies["CustomerId"];
            var IDTK = Request.Cookies["AccountId"];
            
            // Allow guest users
            ViewBag.IsGuest = false;
            if (string.IsNullOrEmpty(IDKH))
            {
                IDKH = "GUEST_" + Guid.NewGuid().ToString();
                Response.Cookies.Append("CustomerId", IDKH, new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(7),
                    HttpOnly = true
                });
                ViewBag.IsGuest = true;
                ViewBag.KH = null;
            }
            else if (IDKH.StartsWith("GUEST_"))
            {
                ViewBag.IsGuest = true;
                ViewBag.KH = null;
            }
            else if (long.TryParse(IDKH, out long khId))
            {
                ViewBag.KH = Provider.KhachHang.GetById(IDKH);
                if (!string.IsNullOrEmpty(IDTK))
                {
                    ViewBag.Avatar = Provider.TaiKhoanKhachHang.GetById(long.Parse(IDTK))?.Avatar;
                }
            }
            else
            {
                // Invalid CustomerId format - treat as guest
                ViewBag.IsGuest = true;
                ViewBag.KH = null;
            }
            
            return View("Index");
        }
        [HttpPost("/DanhGia")]
        public IActionResult DanhGia(string DanhGia, long idSP, int SoSao)
        {
            var IDKH = Request.Cookies["CustomerId"];
            if (string.IsNullOrEmpty(IDKH))
            {
                return RedirectToAction("Index");
            }else{
                var Check = Provider.DanhGiaSanPham.GetByKHSP(IDKH, idSP);
                if (Check == null)
                {
                    DanhGiaSanPham DGSP = new DanhGiaSanPham();
                DGSP.DanhGia = DanhGia;
                DGSP.IdKhachHang = long.Parse(IDKH);
                DGSP.IdHangHoa = idSP;
                DGSP.SoSao = SoSao;
                Provider.DanhGiaSanPham.Add(DGSP);
                }else{
                    Check.DanhGia = DanhGia;
                    Check.SoSao = SoSao;
                    Provider.DanhGiaSanPham.Update(Check);
                }
            }
            return RedirectToAction("Details", new { id = idSP});
        }
        [HttpGet("/Search")]
        public IActionResult Search(string key)
        {
            var IDKH = Request.Cookies["CustomerId"];
            var IDTK = Request.Cookies["AccountId"];

            // Allow guest users
            ViewBag.IsGuest = false;
            if (string.IsNullOrEmpty(IDKH))
            {
                IDKH = "GUEST_" + Guid.NewGuid().ToString();
                Response.Cookies.Append("CustomerId", IDKH, new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(7),
                    HttpOnly = true
                });
                ViewBag.IsGuest = true;
            }
            else if (IDKH.StartsWith("GUEST_"))
            {
                ViewBag.IsGuest = true;
            }
            else if (long.TryParse(IDKH, out long khId))
            {
                ViewBag.KH = Provider.KhachHang.GetById(IDKH);
                if (!string.IsNullOrEmpty(IDTK))
                {
                    ViewBag.Avatar = Provider.TaiKhoanKhachHang.GetById(long.Parse(IDTK))?.Avatar;
                }
            }
            else
            {
                // Invalid CustomerId - treat as guest
                ViewBag.IsGuest = true;
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                ViewBag.Message = "Vui lòng nhập từ khóa tìm kiếm.";
                ViewBag.Results = null;
                return View("SearchResults");
            }

            var searchResults = Provider.HangHoa.SearchByKey(key);

            if (searchResults == null || !searchResults.Any())
            {
                ViewBag.Message = "Không tìm thấy sản phẩm nào phù hợp.";
            }
            else
            {
                ViewBag.Message = null; // Xóa thông báo nếu có kết quả
            }

            ViewBag.SearchKey = key;
            ViewBag.Results = searchResults;

            return View("SearchResults");
        }


        [HttpGet("/Details/{id}")]
        public IActionResult Details(long id)
        {
            var IDKH = Request.Cookies["CustomerId"];
            var data = Provider.HangHoa.GetById(id);
            if (data == null)
            {
                return NotFound("Không tìm thấy sản phẩm.");
            }

            var nhomHang = Provider.NhomHang.GetById(data.IdNhomHang); // LẤY THÊM NHÓM HÀNG
            ViewBag.Data = data;
            ViewBag.DataNhomHang = nhomHang;

            if (!string.IsNullOrEmpty(IDKH) && !IDKH.StartsWith("GUEST_"))
            {
                // Only load customer info if logged in (not guest)
                if (long.TryParse(IDKH, out long customerId))
                {
                    var KH = Provider.KhachHang.GetById(IDKH);
                    if (KH != null)
                    {
                        ViewBag.KH = KH;
                        var DG = Provider.DanhGiaSanPham.GetByKHSP(KH.Id, id);
                        if (DG != null)
                        {
                            ViewBag.DanhGia = DG;
                        }
                    }
                }
            }

            ViewBag.TatCaDanhGia = Provider.DanhGiaSanPham.GetAllByIdHangHoa(id);

            // Lấy sản phẩm liên quan bằng thuật toán Apriori
            var relatedProductIds = _aprioriService.GetRelatedProducts(id, maxRecommendations: 4);
            var relatedProducts = relatedProductIds
                .Select(productId => Provider.HangHoa.GetById(productId))
                .Where(product => product != null)
                .ToList();
            
            ViewBag.RelatedProducts = relatedProducts;

            return View("Details");
        }


        [HttpGet("api/GetAllHangHoa")]
        public dynamic GetAllHangHoa()
        {
            var Data = Provider.HangHoa.GetAllForSearch();
            return Data;
        }
        [HttpGet("api/GetNhomHang")]
        public dynamic GetNhomHang()
        {
            var Data = Provider.NhomHang.GetAll();
            return Data;
        }
        [HttpGet("api/GetDetailsHangHoa")]
        public dynamic GetDetailsHangHoa(long id)
        {
            var Data = Provider.HangHoa.GetById(id);
            return Data;
        }

        [HttpGet("api/GetFlashSaleProducts")]
        public dynamic GetFlashSaleProducts()
        {
            var Data = Provider.HangHoa.GetRandomProductsForFlashSale(8);
            return Data;
        }

        [HttpGet("api/Product/GetByCode")]
        public IActionResult GetProductByCode(string code)
        {
            try
            {
                if (string.IsNullOrEmpty(code))
                {
                    return BadRequest(new { error = "Product code is required" });
                }

                var product = Provider.HangHoa.GetByProductCode(code);
                
                if (product == null)
                {
                    return NotFound(new { error = $"Product not found with code: {code}" });
                }

                return Ok(new { 
                    id = product.Id, 
                    name = product.TenHangHoa,
                    code = product.MaHangHoa,
                    price = product.GiaBan
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Internal server error: {ex.Message}" });
            }
        }

        [HttpGet("/About")]
        public IActionResult About()
        {
            var IDKH = Request.Cookies["CustomerId"];
            var IDTK = Request.Cookies["AccountId"];
            if (!string.IsNullOrEmpty(IDKH) && !IDKH.StartsWith("GUEST_") && long.TryParse(IDKH, out long khId))
            {
                ViewBag.KH = Provider.KhachHang.GetById(IDKH);
                if (!string.IsNullOrEmpty(IDTK) && long.TryParse(IDTK, out long tkId))
                {
                    ViewBag.Avatar = Provider.TaiKhoanKhachHang.GetById(tkId)?.Avatar;
                }
            }
            return View("About");
        }
    }
}
