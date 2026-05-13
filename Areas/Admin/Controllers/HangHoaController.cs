using Microsoft.AspNetCore.Mvc;
using WebApp.Models.Repositories;
using WebApp.Models.Base;
using WebApp.Models;

namespace WebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HangHoaController : Controller
    {
        private readonly HangHoaRepository _repository;
        private readonly NhomHangRepository _nhomHangRepository;

        public HangHoaController(IConfiguration configuration)
        {
            var provider = new BaseProvider(configuration);
            _repository = new HangHoaRepository(provider.Connection);
            _nhomHangRepository = new NhomHangRepository(provider.Connection);
        }

        // Tải danh sách nhóm hàng cho dropdown
        private void LoadNhomHangList()
        {
            var nhomHangList = _nhomHangRepository.GetAll();
            ViewBag.NhomHangList = nhomHangList;
        }

        // Hiển thị danh sách hàng hóa với phân trang và tìm kiếm
        public IActionResult Index(int page = 1, int pageSize = 10, string search = "")
        {
            try
            {
                // Use simple query for admin to avoid timeout
                var hangHoas = _repository.GetAll().Take(100).ToList(); // Limit to 100 for performance
                var totalItems = hangHoas.Count;
                
                // Apply search filter in memory
                if (!string.IsNullOrEmpty(search))
                {
                    hangHoas = hangHoas.Where(h => 
                        (h.TenHangHoa != null && h.TenHangHoa.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                        (h.TenHangHoa_vi != null && h.TenHangHoa_vi.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                        (h.MaHangHoa != null && h.MaHangHoa.Contains(search, StringComparison.OrdinalIgnoreCase))
                    ).ToList();
                    totalItems = hangHoas.Count;
                }
                
                // Apply pagination in memory
                var paginatedHangHoas = hangHoas
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.Search = search;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

                return View(paginatedHangHoas);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi tải danh sách hàng hóa: {ex.Message}";
                return View(new List<HangHoa>());
            }
        }

        // Hiển thị chi tiết hàng hóa
        public IActionResult Details(long id)
        {
            var hangHoa = _repository.GetById(id);
            if (hangHoa == null)
                return NotFound();

            hangHoa.UrlhinhAnhChinh = string.IsNullOrEmpty(hangHoa.UrlhinhAnhChinh)
                ? null
                : "/data/images/" + hangHoa.UrlhinhAnhChinh;
            return View(hangHoa);
        }

        [HttpGet]
        public IActionResult Create()
        {
            LoadNhomHangList();
            return View(new HangHoa()); // Truyền Model rỗng
        }

        [HttpPost]
        public IActionResult Create(HangHoa model, IFormFile? UrlhinhAnhChinhFile)
        {
            if (ModelState.IsValid)
            {
                if (UrlhinhAnhChinhFile != null)
                {
                    var fileName = Guid.NewGuid().ToString() + "_" + UrlhinhAnhChinhFile.FileName;
                    var filePath = Path.Combine("wwwroot/data/images", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        UrlhinhAnhChinhFile.CopyTo(stream);
                    }
                    model.UrlhinhAnhChinh = fileName;
                }

                _repository.Add(model);
                TempData["ToastMessage"] = "Hàng hóa đã được thêm thành công!";
                return RedirectToAction("Index");
            }

            LoadNhomHangList();
            return View(model);
        }


        // Hiển thị form sửa
        [HttpGet]
        public IActionResult Edit(long id)
        {
            var hangHoa = _repository.GetById(id);
            if (hangHoa == null)
                return NotFound();

            LoadNhomHangList();
            return View(hangHoa);
        }

        // Xử lý cập nhật hàng hóa
        [HttpPost]
public IActionResult Edit(HangHoa model, IFormFile? imageFile)
{
    if (ModelState.IsValid)
    {
        // Kiểm tra nếu người dùng không upload ảnh mới
        if (imageFile != null)
        {
            // Lưu ảnh mới vào server
            var fileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
            var filePath = Path.Combine("wwwroot/data/images", fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                imageFile.CopyTo(stream);
            }

            // Gán URL ảnh mới cho model
            model.UrlhinhAnhChinh = fileName;
        }
        else
        {
            // Nếu không có ảnh mới, giữ lại ảnh cũ
            var currentHangHoa = _repository.GetById(model.Id);
            if (currentHangHoa != null)
            {
                model.UrlhinhAnhChinh = currentHangHoa.UrlhinhAnhChinh;
            }
        }

        // Cập nhật dữ liệu trong cơ sở dữ liệu
        _repository.Update(model);

        TempData["ToastMessage"] = "Hàng hóa đã được cập nhật thành công!";
        return RedirectToAction("Index");
    }

    // Nếu có lỗi, quay lại form với dữ liệu hiện tại
    return View(model);
}


        // Xử lý xóa hàng hóa
        [HttpPost]
        public IActionResult Delete(long id)
        {
            var hangHoa = _repository.GetById(id);
            if (hangHoa == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy hàng hóa để xóa!";
                return RedirectToAction("Index");
            }

            _repository.Delete(id);
            TempData["ToastMessage"] = "Hàng hóa đã được xóa thành công!";
            return RedirectToAction("Index");
        }
    }
}
