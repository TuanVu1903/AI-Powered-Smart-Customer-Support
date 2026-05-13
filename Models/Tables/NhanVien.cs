using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class NhanVien
{
    public long Id { get; set; }

    public string? MaNv { get; set; }

    public string? TenNhanVien { get; set; }

    public DateTime? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

}
