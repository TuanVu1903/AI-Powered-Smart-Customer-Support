using Microsoft.AspNetCore.Mvc;
using WebApp.Models.Repositories;
using WebApp.Models.Base;
using WebApp.Models;
using System.IO;

namespace WebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class NhomHangController : Controller
    {
        private readonly NhomHangRepository _repository;

        public NhomHangController(IConfiguration configuration)
        {
            var provider = new BaseProvider(configuration);
            _repository = new NhomHangRepository(provider.Connection);
        }

        // Hiển thị danh sách nhóm hàng
        public IActionResult Index()
        {
            var nhomHangs = _repository.GetAll();
            return View(nhomHangs);
        }

        // Hiển thị chi tiết nhóm hàng
        public IActionResult Details(long id)
        {
            var nhomHang = _repository.GetById(id);
            if (nhomHang == null)
                return NotFound();

            return View(nhomHang);
        }

        // Hiển thị form tạo mới nhóm hàng
        public IActionResult Create()
        {
            return View();
        }

        // Xử lý tạo mới nhóm hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NhomHang nhomHang, IFormFile hinhAnh)
        {
            if (ModelState.IsValid)
            {
                // Xử lý upload hình ảnh nếu có
                if (hinhAnh != null && hinhAnh.Length > 0)
                {
                    var fileName = Path.GetFileName(hinhAnh.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", "images", fileName);
                    
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        hinhAnh.CopyTo(stream);
                    }
                    
                    nhomHang.HinhAnh = fileName;
                }

                // Lưu nhóm hàng vào cơ sở dữ liệu
                _repository.Add(nhomHang);
                return RedirectToAction(nameof(Index));
            }
            return View(nhomHang);
        }

        // Hiển thị form chỉnh sửa nhóm hàng
        public IActionResult Edit(long id)
        {
            var nhomHang = _repository.GetById(id);
            if (nhomHang == null)
                return NotFound();

            return View(nhomHang);
        }

        // Xử lý chỉnh sửa nhóm hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(long id, NhomHang nhomHang, IFormFile hinhAnh)
        {
            if (id != nhomHang.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                // Xử lý upload hình ảnh nếu có
                if (hinhAnh != null && hinhAnh.Length > 0)
                {
                    var fileName = Path.GetFileName(hinhAnh.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", "images", fileName);
                    
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        hinhAnh.CopyTo(stream);
                    }
                    
                    nhomHang.HinhAnh = fileName;
                }

                // Cập nhật nhóm hàng trong cơ sở dữ liệu
                _repository.Update(nhomHang);
                return RedirectToAction(nameof(Index));
            }
            return View(nhomHang);
        }

        // Hiển thị form xóa nhóm hàng
        public IActionResult Delete(long id)
        {
            var nhomHang = _repository.GetById(id);
            if (nhomHang == null)
                return NotFound();

            return View(nhomHang);
        }

        // Xử lý xóa nhóm hàng
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(long id)
        {
            _repository.Delete(id);
            return RedirectToAction(nameof(Index));
        }
    }
} 