using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class GioHang
{
    public long Id { get; set; }

public long IdKhachHang { get; set; }  // Non-nullable; guest uses fallback FK id

    public long IdHangHoa { get; set; }

    public string? Size { get; set; }

    public string? Color { get; set; }

    public int? SoLuong { get; set; }

    public bool? DaThanhToan { get; set; }
    
    public string? MaGioHang { get; set; }

    public DateTime? NgayThanhToan { get; set; }

    public float? GiaThanhToan { get; set; }
}
