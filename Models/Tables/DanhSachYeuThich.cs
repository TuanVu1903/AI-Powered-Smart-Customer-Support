using System;
using System.Collections.Generic;

namespace WebApp.Models;

/// <summary>
/// Model cho bảng DanhSachYeuThich - Danh sách sản phẩm yêu thích của khách hàng
/// </summary>
public partial class DanhSachYeuThich
{
    /// <summary>
    /// ID duy nhất của bản ghi wishlist
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// ID khách hàng (Foreign Key đến bảng KhachHang)
    /// </summary>
    public string IdKhachHang { get; set; } = null!;

    /// <summary>
    /// ID hàng hóa (Foreign Key đến bảng HangHoa)
    /// </summary>
    public long IdHangHoa { get; set; }

    /// <summary>
    /// Ngày thêm vào danh sách yêu thích
    /// </summary>
    public DateTime NgayThem { get; set; }

    /// <summary>
    /// Ghi chú của khách hàng về sản phẩm yêu thích (tùy chọn)
    /// </summary>
    public string? GhiChu { get; set; }

    /// <summary>
    /// Trạng thái hoạt động (true = còn trong wishlist, false = đã xóa)
    /// </summary>
    public bool Active { get; set; }

    // Navigation properties (không map với database, chỉ dùng cho business logic)
    
    /// <summary>
    /// Thông tin khách hàng (không map với DB)
    /// </summary>
    public virtual KhachHang? KhachHang { get; set; }

    /// <summary>
    /// Thông tin hàng hóa (không map với DB)
    /// </summary>
    public virtual HangHoa? HangHoa { get; set; }
}

/// <summary>
/// DTO cho việc hiển thị danh sách yêu thích với thông tin chi tiết sản phẩm
/// </summary>
public class DanhSachYeuThichDto
{
    public long Id { get; set; }
    public string IdKhachHang { get; set; } = null!;
    public long IdHangHoa { get; set; }
    public DateTime NgayThem { get; set; }
    public string? GhiChu { get; set; }
    
    // Thông tin sản phẩm
    public string? MaHangHoa { get; set; }
    public string? TenHangHoa { get; set; }
    public string? TenHangHoa_vi { get; set; }
    public double? GiaBan { get; set; }
    public string? UrlhinhAnhChinh { get; set; }
    public string? MoTa { get; set; }
    public string? TenNhomHang { get; set; }
    
    /// <summary>
    /// Tên hiển thị ưu tiên tiếng Việt
    /// </summary>
    public string TenHienThi => !string.IsNullOrEmpty(TenHangHoa_vi) ? TenHangHoa_vi : TenHangHoa ?? "";
    
    /// <summary>
    /// Giá hiển thị định dạng tiền tệ
    /// </summary>
    public string GiaHienThi => GiaBan?.ToString("N0") + " VNĐ" ?? "Liên hệ";
    
    /// <summary>
    /// URL hình ảnh với fallback
    /// </summary>
    public string HinhAnhHienThi => !string.IsNullOrEmpty(UrlhinhAnhChinh) ? UrlhinhAnhChinh : "/images/no-image.jpg";
}

/// <summary>
/// Request model cho việc thêm/xóa sản phẩm khỏi wishlist
/// </summary>
public class WishlistRequest
{
    public string IdKhachHang { get; set; } = null!;
    public long IdHangHoa { get; set; }
    public string? GhiChu { get; set; }
}

/// <summary>
/// Response model cho các thao tác wishlist
/// </summary>
public class WishlistResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = null!;
    public string? Result { get; set; }
    public object? Data { get; set; }
}

/// <summary>
/// Model cho pagination của wishlist
/// </summary>
public class WishlistPaginationResult
{
    public IEnumerable<DanhSachYeuThichDto> Items { get; set; } = new List<DanhSachYeuThichDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
