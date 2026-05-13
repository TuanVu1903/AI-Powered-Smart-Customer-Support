using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class PhanQuyen
{
    public long Id { get; set; }

    public long? IdChucNang { get; set; }

    public long? IdVaiTro { get; set; }

    public bool? Xem { get; set; }

    public bool? Them { get; set; }

    public bool? Xoa { get; set; }

    public bool? Sua { get; set; }

    public bool? Xuat { get; set; }


}
