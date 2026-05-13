using Microsoft.AspNetCore.Mvc;
using WebApp.Services;
using WebApp.Models.Repositories;
using WebApp.Models.Base;

namespace WebApp.Controllers
{
    /// <summary>
    /// API Controller xử lý các yêu cầu liên quan đến voucher
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class VoucherController : ControllerBase
    {
        private readonly VoucherService _voucherService;
        private readonly VoucherRepository _voucherRepository;

        public VoucherController(SiteProvider provider, VoucherService voucherService)
        {
            _voucherService = voucherService;
            _voucherRepository = provider.Voucher;
        }

        /// <summary>
        /// Kiểm tra và áp dụng voucher
        /// POST: api/voucher/validate
        /// </summary>
        [HttpPost("validate")]
        public IActionResult ValidateVoucher([FromBody] ValidateVoucherRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.MaVoucher))
                {
                    return BadRequest(new { success = false, message = "Vui lòng nhập mã voucher" });
                }

                if (string.IsNullOrWhiteSpace(request.IdKhachHang))
                {
                    return BadRequest(new { success = false, message = "Không xác định được khách hàng" });
                }

                if (request.GiaTriDonHang <= 0)
                {
                    return BadRequest(new { success = false, message = "Giá trị đơn hàng không hợp lệ" });
                }

                var result = _voucherService.ValidateVoucher(
                    request.MaVoucher,
                    request.IdKhachHang,
                    request.GiaTriDonHang
                );

                if (result.IsValid)
                {
                    return Ok(new
                    {
                        success = true,
                        message = result.Message,
                        giaTriGiam = result.GiaTriGiam,
                        giaTriSauGiam = _voucherService.CalculateFinalAmount(request.GiaTriDonHang, result.GiaTriGiam),
                        voucher = new
                        {
                            id = result.Voucher?.Id,
                            maVoucher = result.Voucher?.MaVoucher,
                            tenVoucher = result.Voucher?.TenVoucher,
                            moTa = result.Voucher?.MoTa
                        }
                    });
                }
                else
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = result.Message
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Lỗi khi kiểm tra voucher: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Lấy danh sách voucher có thể sử dụng
        /// GET: api/voucher/available/{idKhachHang}
        /// </summary>
        [HttpGet("available/{idKhachHang}")]
        public IActionResult GetAvailableVouchers(string idKhachHang)
        {
            try
            {
                var vouchers = _voucherService.GetAvailableVouchersForCustomer(idKhachHang);
                
                var result = vouchers.Select(v => new
                {
                    id = v.Id,
                    maVoucher = v.MaVoucher,
                    tenVoucher = v.TenVoucher,
                    moTa = v.MoTa,
                    loaiGiamGia = v.LoaiGiamGia,
                    giaTriGiam = v.GiaTriGiam,
                    giamToiDa = v.GiamToiDa,
                    giaTriDonHangToiThieu = v.GiaTriDonHangToiThieu,
                    ngayBatDau = v.NgayBatDau,
                    ngayKetThuc = v.NgayKetThuc,
                    soLuongToiDa = v.SoLuongToiDa,
                    soLuongDaSuDung = v.SoLuongDaSuDung,
                    giaTriGiamText = v.GetGiaTriGiamText(),
                    dieuKienText = v.GetDieuKienText()
                });

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Lỗi khi lấy danh sách voucher: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Lấy tất cả voucher đang hoạt động
        /// GET: api/voucher/active
        /// </summary>
        [HttpGet("active")]
        public IActionResult GetActiveVouchers()
        {
            try
            {
                var vouchers = _voucherRepository.GetAllActive();
                
                var result = vouchers.Select(v => new
                {
                    id = v.Id,
                    maVoucher = v.MaVoucher,
                    tenVoucher = v.TenVoucher,
                    moTa = v.MoTa,
                    loaiGiamGia = v.LoaiGiamGia,
                    giaTriGiam = v.GiaTriGiam,
                    giamToiDa = v.GiamToiDa,
                    giaTriDonHangToiThieu = v.GiaTriDonHangToiThieu,
                    ngayBatDau = v.NgayBatDau,
                    ngayKetThuc = v.NgayKetThuc,
                    giaTriGiamText = v.GetGiaTriGiamText(),
                    dieuKienText = v.GetDieuKienText()
                });

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Lỗi khi lấy danh sách voucher: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Lấy thông tin voucher theo mã
        /// GET: api/voucher/info/{maVoucher}
        /// </summary>
        [HttpGet("info/{maVoucher}")]
        public IActionResult GetVoucherInfo(string maVoucher)
        {
            try
            {
                var voucher = _voucherRepository.GetByMaVoucher(maVoucher);
                
                if (voucher == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy voucher"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = voucher.Id,
                        maVoucher = voucher.MaVoucher,
                        tenVoucher = voucher.TenVoucher,
                        moTa = voucher.MoTa,
                        loaiGiamGia = voucher.LoaiGiamGia,
                        giaTriGiam = voucher.GiaTriGiam,
                        giamToiDa = voucher.GiamToiDa,
                        giaTriDonHangToiThieu = voucher.GiaTriDonHangToiThieu,
                        ngayBatDau = voucher.NgayBatDau,
                        ngayKetThuc = voucher.NgayKetThuc,
                        soLuongToiDa = voucher.SoLuongToiDa,
                        soLuongDaSuDung = voucher.SoLuongDaSuDung,
                        active = voucher.Active,
                        isValid = voucher.IsValid(),
                        giaTriGiamText = voucher.GetGiaTriGiamText(),
                        dieuKienText = voucher.GetDieuKienText()
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Lỗi khi lấy thông tin voucher: {ex.Message}"
                });
            }
        }
    }

    /// <summary>
    /// Request model cho validate voucher
    /// </summary>
    public class ValidateVoucherRequest
    {
        public string MaVoucher { get; set; } = string.Empty;
        public string IdKhachHang { get; set; } = string.Empty;
        public decimal GiaTriDonHang { get; set; }
    }
}

