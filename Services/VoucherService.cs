using System;
using WebApp.Models;
using WebApp.Models.Repositories;
using WebApp.Models.Base;

namespace WebApp.Services
{
    /// <summary>
    /// Service xử lý logic kinh doanh liên quan đến voucher
    /// </summary>
    public class VoucherService
    {
        private readonly VoucherRepository _voucherRepository;
        private readonly VoucherUsageRepository _voucherUsageRepository;

        public VoucherService(SiteProvider provider)
        {
            _voucherRepository = provider.Voucher;
            _voucherUsageRepository = provider.VoucherUsage;
        }

        /// <summary>
        /// Kết quả kiểm tra voucher
        /// </summary>
        public class VoucherValidationResult
        {
            public bool IsValid { get; set; }
            public string Message { get; set; } = string.Empty;
            public decimal GiaTriGiam { get; set; }
            public Voucher? Voucher { get; set; }
        }

        /// <summary>
        /// Kiểm tra và tính giá trị giảm của voucher
        /// </summary>
        public VoucherValidationResult ValidateVoucher(string maVoucher, string idKhachHang, decimal giaTriDonHang)
        {
            var result = new VoucherValidationResult();

            try
            {
                // Tìm voucher
                var voucher = _voucherRepository.GetByMaVoucher(maVoucher);
                if (voucher == null)
                {
                    result.Message = "Mã voucher không tồn tại";
                    return result;
                }

                result.Voucher = voucher;

                // Kiểm tra voucher có active
                if (!voucher.Active)
                {
                    result.Message = "Mã voucher đã bị vô hiệu hóa";
                    return result;
                }

                // Kiểm tra thời gian
                var now = DateTime.Now;
                if (now < voucher.NgayBatDau)
                {
                    result.Message = $"Mã voucher chưa đến thời gian sử dụng (từ {voucher.NgayBatDau:dd/MM/yyyy HH:mm})";
                    return result;
                }

                if (now > voucher.NgayKetThuc)
                {
                    result.Message = $"Mã voucher đã hết hạn (đến {voucher.NgayKetThuc:dd/MM/yyyy HH:mm})";
                    return result;
                }

                // Kiểm tra số lượng
                if (voucher.SoLuongToiDa.HasValue && voucher.SoLuongDaSuDung >= voucher.SoLuongToiDa.Value)
                {
                    result.Message = "Mã voucher đã hết lượt sử dụng";
                    return result;
                }

                // Kiểm tra giá trị đơn hàng tối thiểu
                if (voucher.GiaTriDonHangToiThieu.HasValue && giaTriDonHang < voucher.GiaTriDonHangToiThieu.Value)
                {
                    result.Message = $"Đơn hàng chưa đủ giá trị tối thiểu {voucher.GiaTriDonHangToiThieu.Value:N0}đ để áp dụng voucher";
                    return result;
                }

                // Kiểm tra số lần sử dụng của khách hàng
                if (voucher.SoLanSuDungToiDaMotKhachHang.HasValue)
                {
                    var soLanDaSuDung = _voucherUsageRepository.CountUsageByCustomer(voucher.Id, idKhachHang);
                    if (soLanDaSuDung >= voucher.SoLanSuDungToiDaMotKhachHang.Value)
                    {
                        result.Message = "Bạn đã sử dụng hết số lần cho phép của voucher này";
                        return result;
                    }
                }

                // Tính giá trị giảm
                decimal giaTriGiam = 0;
                if (voucher.LoaiGiamGia == "PhanTram")
                {
                    giaTriGiam = giaTriDonHang * voucher.GiaTriGiam / 100;

                    // Áp dụng giảm tối đa nếu có
                    if (voucher.GiamToiDa.HasValue && giaTriGiam > voucher.GiamToiDa.Value)
                    {
                        giaTriGiam = voucher.GiamToiDa.Value;
                    }
                }
                else // TienMat
                {
                    giaTriGiam = voucher.GiaTriGiam;

                    // Không giảm quá giá trị đơn hàng
                    if (giaTriGiam > giaTriDonHang)
                    {
                        giaTriGiam = giaTriDonHang;
                    }
                }

                // Voucher hợp lệ
                result.IsValid = true;
                result.GiaTriGiam = giaTriGiam;
                result.Message = $"Áp dụng voucher thành công. Giảm {giaTriGiam:N0}đ";

                return result;
            }
            catch (Exception ex)
            {
                result.Message = $"Lỗi khi kiểm tra voucher: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Ghi nhận sử dụng voucher
        /// </summary>
        public (bool Success, string Message) UseVoucher(string maVoucher, string idKhachHang, string maGioHang, decimal giaTriDonHang, decimal giaTriGiam)
        {
            try
            {
                var voucher = _voucherRepository.GetByMaVoucher(maVoucher);
                if (voucher == null)
                {
                    return (false, "Mã voucher không tồn tại");
                }

                // Thêm vào lịch sử sử dụng
                var voucherUsage = new VoucherUsage
                {
                    IdVoucher = voucher.Id,
                    IdKhachHang = idKhachHang,
                    MaGioHang = maGioHang,
                    GiaTriDonHang = giaTriDonHang,
                    GiaTriGiam = giaTriGiam,
                    NgaySuDung = DateTime.Now
                };

                _voucherUsageRepository.Add(voucherUsage);

                // Cập nhật số lượng đã sử dụng
                _voucherRepository.IncrementUsageCount(voucher.Id);

                return (true, "Ghi nhận sử dụng voucher thành công");
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi khi ghi nhận sử dụng voucher: {ex.Message}");
            }
        }

        /// <summary>
        /// Lấy danh sách voucher có thể sử dụng cho khách hàng
        /// </summary>
        public IEnumerable<Voucher> GetAvailableVouchersForCustomer(string idKhachHang)
        {
            try
            {
                return _voucherRepository.GetAvailableForCustomer(idKhachHang);
            }
            catch
            {
                return new List<Voucher>();
            }
        }

        /// <summary>
        /// Kiểm tra xem đơn hàng đã sử dụng voucher chưa
        /// </summary>
        public bool IsVoucherUsedForOrder(string maGioHang)
        {
            try
            {
                var usage = _voucherUsageRepository.GetByMaGioHang(maGioHang);
                return usage != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy thông tin voucher đã sử dụng cho đơn hàng
        /// </summary>
        public VoucherUsage? GetVoucherUsageForOrder(string maGioHang)
        {
            try
            {
                return _voucherUsageRepository.GetByMaGioHang(maGioHang);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Tính tổng tiền sau khi áp dụng voucher
        /// </summary>
        public decimal CalculateFinalAmount(decimal giaTriDonHang, decimal giaTriGiam)
        {
            var finalAmount = giaTriDonHang - giaTriGiam;
            return finalAmount < 0 ? 0 : finalAmount;
        }

        /// <summary>
        /// Format số tiền hiển thị
        /// </summary>
        public string FormatCurrency(decimal amount)
        {
            return $"{amount:N0}đ";
        }
    }
}

