using System;
using System.Collections.Generic;

namespace WebApp.Models;

public partial class HinhAnhHangHoa
{
    public long Id { get; set; }

    public string? UrlhinhAnh { get; set; }

    public long? IdHangHoa { get; set; }

}
