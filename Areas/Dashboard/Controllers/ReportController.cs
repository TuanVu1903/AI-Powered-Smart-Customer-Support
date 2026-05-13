using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Models.Base;
using WebApp.Models.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WebApp.Areas.Dashboard.Controllers
{
    [Area("Dashboard")]
    public class ReportController : Controller
    {
        private readonly NhomHangRepository _nhomHangRepository;
        private readonly KhachHangRepository _khachHangRepository;

        public ReportController(IConfiguration configuration)
        {
            var provider = new BaseProvider(configuration);
            _nhomHangRepository = new NhomHangRepository(provider.Connection);
            _khachHangRepository = new KhachHangRepository(provider.Connection);
        }

        // Trang chủ báo cáo
        public IActionResult Index()
        {
            return View();
        }

        // Báo cáo nhóm hàng
        public IActionResult ProductCategories()
        {
            var nhomHangs = _nhomHangRepository.GetAll();
            return View(nhomHangs);
        }

        // Báo cáo khách hàng
        public IActionResult Customers()
        {
            var khachHangs = _khachHangRepository.GetAll();
            return View(khachHangs);
        }

        // Báo cáo tổng quan
        public IActionResult Summary()
        {
            var viewModel = new ReportSummaryViewModel
            {
                TotalCategories = _nhomHangRepository.GetAll().Count(),
                TotalCustomers = _khachHangRepository.GetAll().Count(),
                ReportDate = DateTime.Now
            };

            return View(viewModel);
        }
    }

    // ViewModel cho báo cáo tổng quan
    public class ReportSummaryViewModel
    {
        public int TotalCategories { get; set; }
        public int TotalCustomers { get; set; }
        public DateTime ReportDate { get; set; }
    }
} 