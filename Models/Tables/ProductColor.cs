namespace WebApp.Models;

/// <summary>
/// Product Color entity
/// Stores available colors for products
/// </summary>
public partial class ProductColor
{
    public long Id { get; set; }
    
    public long IdHangHoa { get; set; }
    
    public string ColorName { get; set; } = null!;
    
    public string? ColorCode { get; set; }
    
    public string? ImageUrl { get; set; }
    
    public int StockQuantity { get; set; }
    
    public bool Active { get; set; }
}

