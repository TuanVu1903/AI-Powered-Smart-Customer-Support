using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Models.Base;

namespace WebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class KhachHangController : Controller
    {
        private readonly KhachHangRepository _repository;

        public KhachHangController(IConfiguration configuration)
        {
            var provider = new BaseProvider(configuration);
            _repository = new KhachHangRepository(provider.Connection);
        }

        // Hiển thị danh sách khách hàng
        public IActionResult Index()
        {
            var khachHangs = _repository.GetAll();
            return View(khachHangs);
        }

        // Hiển thị chi tiết khách hàng
        public IActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var khachHang = _repository.GetById(id);
            if (khachHang == null)
                return NotFound();

            return View(khachHang);
        }

        // Hiển thị form tạo mới khách hàng
        public IActionResult Create()
        {
            return View();
        }

        // Xử lý tạo mới khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(KhachHang khachHang)
        {
            if (ModelState.IsValid)
            {
                khachHang.Active = true;
                _repository.Add(khachHang);
                return RedirectToAction(nameof(Index));
            }
            return View(khachHang);
        }

        // Hiển thị form chỉnh sửa khách hàng
        public IActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var khachHang = _repository.GetById(id);
            if (khachHang == null)
                return NotFound();

            return View(khachHang);
        }

        // Xử lý chỉnh sửa khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, KhachHang khachHang)
        {
            if (string.IsNullOrEmpty(id) || id != khachHang.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                _repository.Update(khachHang);
                return RedirectToAction(nameof(Index));
            }
            return View(khachHang);
        }

        // Hiển thị form xóa khách hàng
        public IActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var khachHang = _repository.GetById(id);
            if (khachHang == null)
                return NotFound();

            return View(khachHang);
        }

        // Xử lý xóa khách hàng
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            _repository.Delete(long.Parse(id));
            return RedirectToAction(nameof(Index));
        }
    }
} 