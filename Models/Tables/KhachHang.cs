using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class KhachHang
{
    public string? Id { get; set; }

    public string TenKhachHang { get; set; } = null!;

    public DateTime? NgaySinh { get; set; }

    public int NamSinh { get; set; }

    public string? GioiTinh { get; set; }

    public string? DiaChi { get; set; }

    public string? Sdt { get; set; }

    public bool? Active { get; set; }


}
