using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using WebApp.Models.Base;
using WebApp.Models;
using WebApp.Models.Repositories;
using WebApp.Controllers;
namespace WebApp.Areas.Admin.Controllers 
{
    public class BaoCaoController : BaseController
    {
        // Tạo giao diện lọc báo cáo
        [HttpGet]
        public IActionResult Index()
        {
            
            return View();
        }
        [HttpGet("lumBaoCao")]
        public IActionResult TraPartialView(string TN, string ToiNgay)
        {
            var data = Provider.GioHang.LumBaoCao(TN, ToiNgay);
            ViewBag.data = data;
            var sp = Provider.HangHoa.LayHet().ToList();
            ViewBag.sp = sp;
            return View("ViewPDF");
        }
        
    }
}

