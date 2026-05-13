using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class TaiKhoanQuanLy
{
    public long Id { get; set; }

    public string? TaiKhoan { get; set; }

    public string? MatKhau { get; set; }

    public long IdVaiTro { get; set; }

    public long IdNhanVien { get; set; }


}
