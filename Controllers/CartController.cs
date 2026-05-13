using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Controllers
{
    public class CartController : BaseController
    {
        private CommonController _controller;
        private VnPayService service;

        public CartController(VnPayService service)
        {
            this.service = service;
            _controller = new CommonController();
        }
        public class CombinationResult
{
    public List<long> Numbers { get; set; } = new List<long>(); // Danh sách tổ hợp
    public long DefaultValue { get; set; } = 0;                // Giá trị mặc định
}


    // Hàm đệ quy để sinh tất cả các tổ hợp
    public List<CombinationResult> GenerateCombinationResults(List<long> inputList)
{
    // Kết quả chứa tất cả các tổ hợp
    List<CombinationResult> results = new List<CombinationResult>();

    // Hàm đệ quy để sinh tổ hợp
    void GenerateRecursive(List<long> current, int start)
    {
        if (current.Count > 0) // Nếu tổ hợp không rỗng
        {
            results.Add(new CombinationResult
            {
                Numbers = new List<long>(current), // Tạo bản sao của tổ hợp
                DefaultValue = 0                  // Mặc định giá trị là 0
            });
        }

        for (int i = start; i < inputList.Count; i++)
        {
            current.Add(inputList[i]); // Thêm phần tử vào tổ hợp hiện tại
            GenerateRecursive(current, i + 1); // Gọi đệ quy cho phần tử tiếp theo
            current.RemoveAt(current.Count - 1); // Loại bỏ phần tử đã thêm để quay lại bước trước
        }
    }

    // Bắt đầu đệ quy với danh sách rỗng
    GenerateRecursive(new List<long>(), 0);

    return results;
}


        [HttpGet("/api/CSDL")]
public List<CombinationResult> UpdateAllPredict2(long IDkh)
{
    // Lấy dữ liệu đầu vào
    var HH = Provider.GioHang.geGioHangByKHToPredict(IDkh);

    // Nhóm các hàng hóa theo mã giỏ hàng
    var LDT = HH.GroupBy(x => x.MaGioHang)
                .ToDictionary(g => g.Key, g => g.Select(h => h.idHangHoa).Distinct().ToList());

    // Lấy danh sách tất cả các hàng hóa
    var LHH = HH.Select(x => x.idHangHoa).Distinct().ToList();

    // Sinh tất cả các tổ hợp từ danh sách hàng hóa
    var AprioriRS = GenerateCombinationResults(LHH);
    long minsup = 2;

    // Duyệt qua từng giỏ hàng
    foreach (var gioHang in LDT)
    {
        var hangHoaGioHang = gioHang.Value; // Danh sách hàng hóa trong giỏ hàng

        // Duyệt qua tất cả các tổ hợp trong AprioriRS
        foreach (var combination in AprioriRS)
        {
            // Kiểm tra nếu tất cả phần tử của tổ hợp có trong giỏ hàng
            if (combination.Numbers.All(hangHoaGioHang.Contains))
            {
                // Tăng giá trị DefaultValue
                combination.DefaultValue++;
            }
        }
    }

    // Lọc danh sách loại bỏ tổ hợp có DefaultValue < minsup
    AprioriRS = AprioriRS.Where(combination => combination.DefaultValue >= minsup).ToList();

    return AprioriRS;
}

        [HttpPost("/Cart/ThanhToan")]
        public IActionResult Checkout(
            string MaHoaDon,
            double SoTien,
            string? MaVoucher = null,
            double GiamGiaVoucher = 0,
            string paymentMethod = "vnpay",
            string? GuestName = null,
            string? GuestPhone = null,
            string? GuestEmail = null,
            string? GuestAddress = null,
            string? GuestNote = null)
        {
            // ✅ GUEST CHECKOUT: Lấy CustomerId; nếu không có thì là guest
            string? code = Request.Cookies["CustomerId"];
            bool isGuest = false;

            if (string.IsNullOrEmpty(code))
            {
                isGuest = true;
                // Guest cart must have MaHoaDon (MaGioHang)
                if (string.IsNullOrEmpty(MaHoaDon))
                {
                    TempData["Error"] = "Không tìm thấy giỏ hàng!";
                    return RedirectToAction("Index", "Home");
                }

                // Validate guest info
                if (string.IsNullOrWhiteSpace(GuestName) ||
                    string.IsNullOrWhiteSpace(GuestPhone) ||
                    string.IsNullOrWhiteSpace(GuestAddress))
                {
                    TempData["Error"] = "Vui lòng nhập Họ tên, Số điện thoại và Địa chỉ để tiếp tục.";
                    TempData["GuestName"] = GuestName;
                    TempData["GuestPhone"] = GuestPhone;
                    TempData["GuestEmail"] = GuestEmail;
                    TempData["GuestAddress"] = GuestAddress;
                    TempData["GuestNote"] = GuestNote;
                    return RedirectToAction("CheckoutView");
                }

                // Gán placeholder guest id để phục vụ ghi nhận đơn (FK)
                code = "1"; // Guest placeholder
            }

            // Nếu có voucher, ghi nhận sử dụng
            if (!string.IsNullOrEmpty(MaVoucher) && GiamGiaVoucher > 0)
            {
                try
                {
                    var voucherService = new VoucherService(Provider);
                    var result = voucherService.UseVoucher(
                        MaVoucher, 
                        code, 
                        MaHoaDon, 
                        (decimal)SoTien + (decimal)GiamGiaVoucher, // Giá trị trước khi giảm
                        (decimal)GiamGiaVoucher
                    );

                    if (!result.Success)
                    {
                        // Log lỗi nhưng vẫn tiếp tục thanh toán
                        Console.WriteLine($"Lỗi ghi nhận voucher: {result.Message}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception khi ghi nhận voucher: {ex.Message}");
                }
            }

            // Check payment method
            if (paymentMethod == "cod")
            {
                // COD (Cash on Delivery) - Thanh toán khi nhận hàng
                return RedirectToAction("CODSuccess", new { maHoaDon = MaHoaDon, soTien = SoTien });
            }
            else
            {
                // VNPay online payment
                string url = service.ToUrl(MaHoaDon, SoTien);
                return Redirect(url);
            }
        }

        [HttpGet("/Cart/CODSuccess")]
        public IActionResult CODSuccess(string maHoaDon, double soTien)
        {
            // ✅ GUEST CHECKOUT: Lấy CustomerId hoặc GuestNumericId
            string? code = Request.Cookies["CustomerId"];
            
            if (string.IsNullOrEmpty(code))
            {
                code = Request.Cookies["GuestNumericId"];
            }

            // Đánh dấu đơn hàng là "chờ thanh toán khi nhận hàng"
            var gioHang = Provider.GioHang.GetByMaGioHang(maHoaDon);
            if (gioHang != null && gioHang.Any())
            {
                foreach (var item in gioHang)
                {
                    item.DaThanhToan = false; // Chưa thanh toán
                    item.NgayThanhToan = DateTime.Now; // Ngày đặt hàng
                    Provider.GioHang.Update(item);
                }
            }

            ViewBag.Message = "Đặt hàng thành công! Bạn sẽ thanh toán khi nhận hàng.";
            ViewBag.MaHoaDon = maHoaDon;
            ViewBag.SoTien = soTien;
            ViewBag.PaymentMethod = "COD";
            
            return View("PaymentSuccess");
        }
        [HttpGet("/Cart")]public IActionResult Index()
{
    // ✅ GUEST CHECKOUT: Lấy giỏ hàng theo CustomerId (customer) hoặc GuestCartId (guest)
    var IDKH = Request.Cookies["CustomerId"];
    bool isGuest = false;
    List<dynamic> gioHangWithDetails;
    
    // ✅ Validate CustomerId - xóa nếu không phải số
    if (!string.IsNullOrEmpty(IDKH) && !long.TryParse(IDKH, out _))
    {
        Response.Cookies.Delete("CustomerId");
        IDKH = null;
    }
    
    // Guest: dùng GuestCartId (MaGioHang)
    if (string.IsNullOrEmpty(IDKH))
    {
        var guestCartId = Request.Cookies["GuestCartId"];
        
        if (string.IsNullOrEmpty(guestCartId))
        {
            // Chưa có giỏ hàng - hiển thị giỏ rỗng
            ViewBag.LGH = new List<dynamic>();
            ViewBag.ListHHDT = new List<HangHoa>();
            ViewBag.IsGuest = true;
            return View("Index");
        }
        
        // Lấy giỏ hàng của guest theo MaGioHang
        gioHangWithDetails = Provider.GioHang.GetGuestCartByMaGioHang(guestCartId);
        ViewBag.LGH = gioHangWithDetails;
        ViewBag.ListHHDT = new List<HangHoa>();
        ViewBag.IsGuest = true;
        return View("Index");
    }

    // Customer: dùng IdKhachHang
    long customerId = long.Parse(IDKH);
    gioHangWithDetails = Provider.GioHang.GetByIdKH(IDKH);

    // Dữ liệu dự đoán từ hàm Apriori
    var predicList = UpdateAllPredict2(customerId) ?? new List<CombinationResult>();

    // Lấy danh sách sản phẩm trong giỏ hàng hiện tại
    List<long> SPdeDuDoan = new List<long>();
    foreach (var item in gioHangWithDetails)
    {
        SPdeDuDoan.Add(item.IdHangHoa);
    }

    // Gợi ý sản phẩm dựa trên dự đoán
List<long> suggestedProducts = new List<long>();

// Duyệt qua các tổ hợp dự đoán
foreach (var combination in predicList)
{
    bool anyItemMatch = false;

    // Kiểm tra nếu có ít nhất một sản phẩm trong tổ hợp có trong giỏ hàng
    foreach (var product in combination.Numbers)
    {
        if (SPdeDuDoan.Contains(product))
        {
            anyItemMatch = true;
            break; // Dừng vòng lặp ngay khi tìm thấy sản phẩm phù hợp
        }
    }

    // Nếu có ít nhất một sản phẩm trong tổ hợp có trong giỏ hàng
    if (anyItemMatch)
    {
        // Duyệt qua tổ hợp để gợi ý sản phẩm chưa có trong giỏ hàng
        foreach (var product in combination.Numbers)
        {
            // Thêm sản phẩm vào gợi ý nếu chưa có trong giỏ hàng và chưa được thêm vào danh sách gợi ý
            bool alreadySuggested = false;
            foreach (var suggestedProduct in suggestedProducts)
            {
                if (suggestedProduct == product)
                {
                    alreadySuggested = true;
                    break;
                }
            }

            if (!SPdeDuDoan.Contains(product) && !alreadySuggested)
            {
                suggestedProducts.Add(product);
            }
        }
    }
}

    // ✅ CHỈ LOG MỘT LẦN - Đã sửa code trùng lặp
    Console.WriteLine($"Tìm thấy {suggestedProducts.Count} sản phẩm gợi ý: {string.Join(", ", suggestedProducts)}");

    // Truyền dữ liệu vào View
    ViewBag.LGH = gioHangWithDetails; // Giỏ hàng
    List<HangHoa> list = new List<HangHoa>();
    foreach (var product in suggestedProducts)
    {
        HangHoa data2 = Provider.HangHoa.GetById(product);
        list.Add(data2);
    }
    // ✅ LOG THÔNG TIN DEBUG (đã gộp lại)
    Console.WriteLine($"Giỏ hàng hiện tại: [{string.Join(", ", SPdeDuDoan)}]");
    Console.WriteLine($"Số tổ hợp dự đoán: {predicList.Count}");

    ViewBag.ListHHDT = list;
    return View("Index");
}


        [HttpGet("/Cart/Checkout")]
        public IActionResult CheckoutView()
        {
            // ✅ GUEST CHECKOUT: Cho phép guest checkout
            var IDKH = Request.Cookies["CustomerId"];
            List<dynamic> gioHangWithDetails = new List<dynamic>();
            string? guestCartId = null;
            
            // ✅ Validate CustomerId - xóa nếu không phải số
            if (!string.IsNullOrEmpty(IDKH) && !long.TryParse(IDKH, out _))
            {
                Response.Cookies.Delete("CustomerId");
                IDKH = null;
            }
            
            // Guest
            if (string.IsNullOrEmpty(IDKH))
            {
                guestCartId = Request.Cookies["GuestCartId"];
                
                if (string.IsNullOrEmpty(guestCartId))
                {
                    TempData["Error"] = "Giỏ hàng trống. Vui lòng thêm sản phẩm!";
                    return RedirectToAction("Index", "Home");
                }
                
                gioHangWithDetails = Provider.GioHang.GetGuestCartByMaGioHang(guestCartId);
                ViewBag.KH = null;
                ViewBag.IsGuest = true;
            }
            // Customer
            else if (long.TryParse(IDKH, out long khId))
            {
                gioHangWithDetails = Provider.GioHang.GetByIdKH(IDKH);
                ViewBag.KH = Provider.KhachHang.GetById(IDKH);
                ViewBag.IsGuest = false;
            }
            else
            {
                // Invalid CustomerId - treat as guest
                guestCartId = Request.Cookies["GuestCartId"];
                if (!string.IsNullOrEmpty(guestCartId))
                {
                    gioHangWithDetails = Provider.GioHang.GetGuestCartByMaGioHang(guestCartId);
                }
                ViewBag.KH = null;
                ViewBag.IsGuest = true;
            }
            
            ViewBag.LGH = gioHangWithDetails;
            return View("Checkout");
        }
        [HttpGet("/Cart/DeleteCart")]
        public IActionResult DeleteCart(long id)
        {
            Provider.GioHang.Delete(id);
            return RedirectToAction("Index");
        }
        [HttpPost("/Cart/Add")]
        public IActionResult AddCart(long idCart, string Color, string Size, int SL)
        {
            // ✅ GUEST CHECKOUT: Cho phép khách vãng lai thêm vào giỏ hàng
            var IDKH = Request.Cookies["CustomerId"];
            string customerIdStr;
            
            // ✅ Validate CustomerId - xóa nếu không phải số (GUID cũ từ version trước)
            if (!string.IsNullOrEmpty(IDKH) && !long.TryParse(IDKH, out _))
            {
                Response.Cookies.Delete("CustomerId");
                IDKH = null;
            }
            
            var HH = Provider.HangHoa.GetById(idCart);
            if (HH == null)
            {
                return RedirectToAction("Index", "Home");
            }

            // ✅ Guest: Dùng MaGioHang; IdKhachHang dùng FK fallback (guest placeholder)
            const long GUEST_FALLBACK_ID = 1; // Guest placeholder; ensure KhachHang Id=1 exists (demo)
            string maGioHang;
            long customerId;
            List<dynamic> gioHangList;
            
            // Nếu chưa đăng nhập → Guest
            if (string.IsNullOrEmpty(IDKH))
            {
                // Guest: Lấy hoặc tạo MaGioHang từ cookie
                maGioHang = Request.Cookies["GuestCartId"];
                if (string.IsNullOrEmpty(maGioHang))
                {
                    maGioHang = "GUEST_" + Guid.NewGuid().ToString("N");
                    Response.Cookies.Append("GuestCartId", maGioHang, new CookieOptions
                    {
                        Expires = DateTimeOffset.Now.AddDays(30),
                        HttpOnly = true,
                        SameSite = SameSiteMode.Lax
                    });
                }
                gioHangList = Provider.GioHang.GetGuestCartByMaGioHang(maGioHang);
                customerId = GUEST_FALLBACK_ID;
            }
            else
            {
                // Real customer
                customerId = long.Parse(IDKH);
                maGioHang = "GH_" + customerId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss");
                gioHangList = Provider.GioHang.GetByIdKH(customerId.ToString());
            }
            
            var existingItem = gioHangList.FirstOrDefault(item => item.IdHangHoa == idCart && item.Size == Size && item.Color == Color);
            
            if (existingItem != null)
            {
                existingItem.SoLuong += SL;
                GioHang gh = new GioHang();
                gh.Id = existingItem.GioHangId;
                gh.Size = existingItem.Size;
                gh.Color = existingItem.Color;
                gh.IdHangHoa = existingItem.IdHangHoa;
                gh.SoLuong = existingItem.SoLuong;
                gh.IdKhachHang = existingItem.IdKhachHang;  // Guest placeholder or real customer
                gh.MaGioHang = existingItem.MaGioHang;
                gh.DaThanhToan = existingItem.DaThanhToan;
                gh.NgayThanhToan = existingItem?.NgayThanhToan;
                Provider.GioHang.Update(gh);
            }
            else
            {
                GioHang newGioHang = new GioHang
                {
                    MaGioHang = maGioHang,  // Use the MaGioHang from above
                    Color = Color,
                    Size = Size,
                    IdKhachHang = customerId,  // Guest uses fallback FK id
                    DaThanhToan = false,
                    IdHangHoa = idCart,
                    NgayThanhToan = null,
                    SoLuong = SL
                };

                Provider.GioHang.Add(newGioHang);
            }
            return RedirectToAction("Index");
        }
        [HttpGet]
        public IActionResult vnpaymenttresponse([FromQuery] VnPayResponse obj)
        {
            var IDKH = Request.Cookies["CustomerId"];
            if (ModelState.IsValid)
            {
                Provider.VNPAY.Add(obj);
                var ListData = Provider.GioHang.GetListByIdKH(long.Parse(IDKH));
                foreach (var item in ListData)
                {
                    item.DaThanhToan = true;
                    item.NgayThanhToan = DateTime.Now;
                    Provider.GioHang.Update(item);
                }
                return View("PaymentSuccess", obj); 
            }
            ModelState.AddModelError("Error", "Dữ liệu phản hồi không hợp lệ.");
            return Redirect("Index");
        }

        /// <summary>
        /// API endpoint để lấy số lượng sản phẩm trong giỏ hàng
        /// </summary>
        [HttpGet("/api/cart/count")]
        public IActionResult GetCartCount()
        {
            try
            {
                var IDKH = Request.Cookies["CustomerId"];
                if (string.IsNullOrEmpty(IDKH))
                {
                    return Ok(new { success = true, count = 0, message = "Chưa đăng nhập" });
                }

                var gioHangList = Provider.GioHang.GetByIdKH(IDKH);
                int count = gioHangList?.Count ?? 0;

                return Ok(new { success = true, count = count, message = $"Có {count} sản phẩm trong giỏ hàng" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, count = 0, message = "Có lỗi xảy ra khi lấy số lượng giỏ hàng" });
            }
        }
    }
}
