namespace WebApp.Models;

/// <summary>
/// Brand entity
/// Stores product brands
/// </summary>
public partial class Brand
{
    public long Id { get; set; }
    
    public string BrandName { get; set; } = null!;
    
    public string? BrandName_vi { get; set; }
    
    public string? Description { get; set; }
    
    public string? LogoUrl { get; set; }
    
    public string? Website { get; set; }
    
    public bool Active { get; set; }
}

