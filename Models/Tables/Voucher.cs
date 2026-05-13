using System;
using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

/// <summary>
/// Entity đại diện cho mã giảm giá (Voucher)
/// </summary>
public partial class Voucher
{
    /// <summary>
    /// ID của voucher
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Mã voucher (unique, dùng để khách hàng nhập)
    /// </summary>
    [Required(ErrorMessage = "Mã voucher là bắt buộc")]
    [StringLength(50, ErrorMessage = "Mã voucher không được quá 50 ký tự")]
    public string MaVoucher { get; set; } = string.Empty;

    /// <summary>
    /// Tên voucher (hiển thị cho khách hàng)
    /// </summary>
    [Required(ErrorMessage = "Tên voucher là bắt buộc")]
    [StringLength(200, ErrorMessage = "Tên voucher không được quá 200 ký tự")]
    public string TenVoucher { get; set; } = string.Empty;

    /// <summary>
    /// Mô tả chi tiết về voucher
    /// </summary>
    [StringLength(500, ErrorMessage = "Mô tả không được quá 500 ký tự")]
    public string? MoTa { get; set; }

    /// <summary>
    /// Loại giảm giá: "PhanTram" hoặc "TienMat"
    /// </summary>
    [Required(ErrorMessage = "Loại giảm giá là bắt buộc")]
    public string LoaiGiamGia { get; set; } = "PhanTram";

    /// <summary>
    /// Giá trị giảm (% nếu LoaiGiamGia = "PhanTram", số tiền nếu "TienMat")
    /// </summary>
    [Required(ErrorMessage = "Giá trị giảm là bắt buộc")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Giá trị giảm phải lớn hơn 0")]
    public decimal GiaTriGiam { get; set; }

    /// <summary>
    /// Giảm tối đa (áp dụng cho loại phần trăm)
    /// </summary>
    public decimal? GiamToiDa { get; set; }

    /// <summary>
    /// Giá trị đơn hàng tối thiểu để áp dụng voucher
    /// </summary>
    public decimal? GiaTriDonHangToiThieu { get; set; }

    /// <summary>
    /// Ngày bắt đầu hiệu lực
    /// </summary>
    [Required(ErrorMessage = "Ngày bắt đầu là bắt buộc")]
    public DateTime NgayBatDau { get; set; }

    /// <summary>
    /// Ngày kết thúc hiệu lực
    /// </summary>
    [Required(ErrorMessage = "Ngày kết thúc là bắt buộc")]
    public DateTime NgayKetThuc { get; set; }

    /// <summary>
    /// Số lượng voucher tối đa có thể sử dụng (NULL = không giới hạn)
    /// </summary>
    public int? SoLuongToiDa { get; set; }

    /// <summary>
    /// Số lượng voucher đã được sử dụng
    /// </summary>
    public int SoLuongDaSuDung { get; set; } = 0;

    /// <summary>
    /// Số lần sử dụng tối đa cho mỗi khách hàng
    /// </summary>
    public int? SoLanSuDungToiDaMotKhachHang { get; set; } = 1;

    /// <summary>
    /// Trạng thái kích hoạt
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ngày tạo
    /// </summary>
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    /// <summary>
    /// Ngày cập nhật
    /// </summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>
    /// Kiểm tra voucher có còn hiệu lực không
    /// </summary>
    public bool IsValid()
    {
        var now = DateTime.Now;
        return Active && now >= NgayBatDau && now <= NgayKetThuc 
               && (SoLuongToiDa == null || SoLuongDaSuDung < SoLuongToiDa);
    }

    /// <summary>
    /// Lấy text hiển thị giá trị giảm
    /// </summary>
    public string GetGiaTriGiamText()
    {
        if (LoaiGiamGia == "PhanTram")
        {
            var text = $"Giảm {GiaTriGiam}%";
            if (GiamToiDa.HasValue)
                text += $" (tối đa {GiamToiDa.Value:N0}đ)";
            return text;
        }
        else
        {
            return $"Giảm {GiaTriGiam:N0}đ";
        }
    }

    /// <summary>
    /// Lấy text hiển thị điều kiện
    /// </summary>
    public string GetDieuKienText()
    {
        if (GiaTriDonHangToiThieu.HasValue && GiaTriDonHangToiThieu.Value > 0)
            return $"Đơn hàng tối thiểu {GiaTriDonHangToiThieu.Value:N0}đ";
        return "Không có điều kiện";
    }
}

