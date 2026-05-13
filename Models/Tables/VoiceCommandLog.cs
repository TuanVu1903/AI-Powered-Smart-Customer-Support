using System;

namespace WebApp.Models;

/// <summary>
/// Voice Command Log entity
/// Stores history of all voice commands
/// </summary>
public partial class VoiceCommandLog
{
    public long Id { get; set; }
    
    public long? IdKhachHang { get; set; }
    
    public string Command { get; set; } = null!;
    
    public string? Intent { get; set; }
    
    public double? Confidence { get; set; }
    
    public bool Success { get; set; }
    
    public string? ErrorMessage { get; set; }
    
    public DateTime CreatedDate { get; set; }
    
    public string? SessionId { get; set; }
    
    public string? UserAgent { get; set; }
    
    public string? IpAddress { get; set; }
}

