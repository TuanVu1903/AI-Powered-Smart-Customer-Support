using System;

namespace WebApp.Models;

/// <summary>
/// Entity đại diện cho lịch sử sử dụng voucher
/// </summary>
public partial class VoucherUsage
{
    /// <summary>
    /// ID của bản ghi sử dụng
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// ID của voucher được sử dụng
    /// </summary>
    public long IdVoucher { get; set; }

    /// <summary>
    /// ID của khách hàng sử dụng
    /// </summary>
    public string IdKhachHang { get; set; } = string.Empty;

    /// <summary>
    /// Mã giỏ hàng/đơn hàng
    /// </summary>
    public string? MaGioHang { get; set; }

    /// <summary>
    /// Giá trị đơn hàng trước khi giảm
    /// </summary>
    public decimal GiaTriDonHang { get; set; }

    /// <summary>
    /// Giá trị được giảm
    /// </summary>
    public decimal GiaTriGiam { get; set; }

    /// <summary>
    /// Ngày sử dụng voucher
    /// </summary>
    public DateTime NgaySuDung { get; set; } = DateTime.Now;
}

