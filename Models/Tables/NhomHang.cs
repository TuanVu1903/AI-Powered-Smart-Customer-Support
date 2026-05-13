using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class NhomHang
{
    public long Id { get; set; }

    public string TenNhomHang { get; set; } = null!;

    public string? MoTa { get; set; }
    public string? HinhAnh { get; set; }

}
