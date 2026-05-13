using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class DanhGiaSanPham
{
    public long Id { get; set; }

    public long? IdHangHoa { get; set; }

    public long? IdKhachHang { get; set; }

    public string? DanhGia { get; set; }

    public int? SoSao { get; set; }

    public DateTime NgayDanhGia { get; set; }
}
