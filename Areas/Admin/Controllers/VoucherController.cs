using Microsoft.AspNetCore.Mvc;
using WebApp.Models.Repositories;
using WebApp.Models.Base;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý voucher trong Admin Area
    /// </summary>
    [Area("Admin")]
    public class VoucherController : Controller
    {
        private readonly VoucherRepository _voucherRepository;
        private readonly VoucherUsageRepository _voucherUsageRepository;
        private readonly VoucherService _voucherService;

        public VoucherController(SiteProvider provider, VoucherService voucherService)
        {
            _voucherRepository = provider.Voucher;
            _voucherUsageRepository = provider.VoucherUsage;
            _voucherService = voucherService;
        }

        /// <summary>
        /// Hiển thị danh sách voucher với phân trang và tìm kiếm
        /// GET: Admin/Voucher/Index
        /// </summary>
        public IActionResult Index(int page = 1, int pageSize = 10, string search = "")
        {
            try
            {
                var totalItems = _voucherRepository.GetTotalCount(search);
                var vouchers = _voucherRepository.GetAllVoiPhanTrang(page, pageSize, search);

                ViewBag.Page = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = totalItems;
                ViewBag.Search = search;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                return View(vouchers);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải danh sách voucher: {ex.Message}";
                return View(new List<Voucher>());
            }
        }

        /// <summary>
        /// Hiển thị form tạo voucher mới
        /// GET: Admin/Voucher/Create
        /// </summary>
        public IActionResult Create()
        {
            var voucher = new Voucher
            {
                NgayBatDau = DateTime.Now,
                NgayKetThuc = DateTime.Now.AddMonths(1),
                Active = true,
                LoaiGiamGia = "PhanTram",
                SoLanSuDungToiDaMotKhachHang = 1
            };
            return View(voucher);
        }

        /// <summary>
        /// Xử lý tạo voucher mới
        /// POST: Admin/Voucher/Create
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Voucher voucher)
        {
            try
            {
                // Kiểm tra mã voucher đã tồn tại
                if (_voucherRepository.IsVoucherCodeExists(voucher.MaVoucher))
                {
                    ModelState.AddModelError("MaVoucher", "Mã voucher đã tồn tại");
                }

                // Kiểm tra ngày hợp lệ
                if (voucher.NgayKetThuc <= voucher.NgayBatDau)
                {
                    ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc phải sau ngày bắt đầu");
                }

                // Kiểm tra giá trị giảm
                if (voucher.LoaiGiamGia == "PhanTram" && voucher.GiaTriGiam > 100)
                {
                    ModelState.AddModelError("GiaTriGiam", "Giá trị giảm phần trăm không được vượt quá 100%");
                }

                if (!ModelState.IsValid)
                {
                    return View(voucher);
                }

                voucher.CreatedDate = DateTime.Now;
                voucher.SoLuongDaSuDung = 0;

                _voucherRepository.Add(voucher);
                TempData["Success"] = "Tạo voucher thành công";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tạo voucher: {ex.Message}";
                return View(voucher);
            }
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa voucher
        /// GET: Admin/Voucher/Edit/{id}
        /// </summary>
        public IActionResult Edit(long id)
        {
            try
            {
                var voucher = _voucherRepository.GetById(id);
                if (voucher == null)
                {
                    TempData["Error"] = "Không tìm thấy voucher";
                    return RedirectToAction(nameof(Index));
                }

                return View(voucher);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải voucher: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Xử lý cập nhật voucher
        /// POST: Admin/Voucher/Edit/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(long id, Voucher voucher)
        {
            try
            {
                if (id != voucher.Id)
                {
                    TempData["Error"] = "ID không khớp";
                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra mã voucher đã tồn tại (trừ chính nó)
                if (_voucherRepository.IsVoucherCodeExists(voucher.MaVoucher, voucher.Id))
                {
                    ModelState.AddModelError("MaVoucher", "Mã voucher đã tồn tại");
                }

                // Kiểm tra ngày hợp lệ
                if (voucher.NgayKetThuc <= voucher.NgayBatDau)
                {
                    ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc phải sau ngày bắt đầu");
                }

                // Kiểm tra giá trị giảm
                if (voucher.LoaiGiamGia == "PhanTram" && voucher.GiaTriGiam > 100)
                {
                    ModelState.AddModelError("GiaTriGiam", "Giá trị giảm phần trăm không được vượt quá 100%");
                }

                if (!ModelState.IsValid)
                {
                    return View(voucher);
                }

                voucher.UpdatedDate = DateTime.Now;
                _voucherRepository.Update(voucher);
                
                TempData["Success"] = "Cập nhật voucher thành công";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi cập nhật voucher: {ex.Message}";
                return View(voucher);
            }
        }

        /// <summary>
        /// Hiển thị chi tiết voucher
        /// GET: Admin/Voucher/Details/{id}
        /// </summary>
        public IActionResult Details(long id)
        {
            try
            {
                var voucher = _voucherRepository.GetById(id);
                if (voucher == null)
                {
                    TempData["Error"] = "Không tìm thấy voucher";
                    return RedirectToAction(nameof(Index));
                }

                // Lấy lịch sử sử dụng
                var usageHistory = _voucherUsageRepository.GetByVoucher(id);
                ViewBag.UsageHistory = usageHistory;

                // Tính tổng giá trị đã giảm
                var totalDiscount = _voucherUsageRepository.GetTotalDiscountByVoucher(id);
                ViewBag.TotalDiscount = totalDiscount;

                return View(voucher);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải chi tiết voucher: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Xóa voucher
        /// POST: Admin/Voucher/Delete/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(long id)
        {
            try
            {
                var voucher = _voucherRepository.GetById(id);
                if (voucher == null)
                {
                    TempData["Error"] = "Không tìm thấy voucher";
                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra xem voucher đã được sử dụng chưa
                if (voucher.SoLuongDaSuDung > 0)
                {
                    // Nếu đã sử dụng, chỉ vô hiệu hóa thay vì xóa
                    _voucherRepository.Deactivate(id);
                    TempData["Success"] = "Đã vô hiệu hóa voucher (voucher đã được sử dụng nên không thể xóa)";
                }
                else
                {
                    // Chưa sử dụng, có thể xóa
                    _voucherRepository.Delete(id);
                    TempData["Success"] = "Xóa voucher thành công";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi xóa voucher: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Kích hoạt/Vô hiệu hóa voucher
        /// POST: Admin/Voucher/ToggleActive/{id}
        /// </summary>
        [HttpPost]
        public IActionResult ToggleActive(long id)
        {
            try
            {
                var voucher = _voucherRepository.GetById(id);
                if (voucher == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy voucher" });
                }

                voucher.Active = !voucher.Active;
                voucher.UpdatedDate = DateTime.Now;
                _voucherRepository.Update(voucher);

                var status = voucher.Active ? "kích hoạt" : "vô hiệu hóa";
                return Json(new { success = true, message = $"Đã {status} voucher", active = voucher.Active });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        /// <summary>
        /// Xem lịch sử sử dụng voucher
        /// GET: Admin/Voucher/UsageHistory
        /// </summary>
        public IActionResult UsageHistory(int page = 1, int pageSize = 20)
        {
            try
            {
                var totalItems = _voucherUsageRepository.GetTotalCount();
                var usageHistory = _voucherUsageRepository.GetUsageStatistics(page, pageSize);

                ViewBag.Page = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = totalItems;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                return View(usageHistory);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải lịch sử: {ex.Message}";
                return View(new List<dynamic>());
            }
        }
    }
}

