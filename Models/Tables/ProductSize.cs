namespace WebApp.Models;

/// <summary>
/// Product Size entity
/// Stores available sizes for products
/// </summary>
public partial class ProductSize
{
    public long Id { get; set; }
    
    public long IdHangHoa { get; set; }
    
    public string SizeName { get; set; } = null!;
    
    public int StockQuantity { get; set; }
    
    public bool Active { get; set; }
}

