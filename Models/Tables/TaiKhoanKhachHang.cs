using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class TaiKhoanKhachHang
{
    public string? Id { get; set; }

    public string TaiKhoan { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string? IdKhachHang { get; set; }

    public bool? Active { get; set; }
    
    public string? Avatar { get; set; } = null!;
}
