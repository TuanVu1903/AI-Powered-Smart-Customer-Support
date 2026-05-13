using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class HangHoa
{
    public long Id { get; set; }

    public string? MaHangHoa { get; set; }

    public long IdNhomHang { get; set; }

    public string? TenHangHoa { get; set; }

    public string? TenHangHoa_vi { get; set; }

    public string? DonViTinh { get; set; }

    public double? GiaBan { get; set; }

    public string? UrlhinhAnhChinh { get; set; }

    public string? MoTa { get; set; }

    public bool Active { get; set; }


}
