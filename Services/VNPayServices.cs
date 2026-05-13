using System.Collections;
using System.Net;
using Microsoft.Extensions.Options;
using WebApp.Models;
using WebApp.Service;
namespace WebApp.Services;
public class VnPayService
{
    IHttpContextAccessor accessor;
    VnPay vnPay;
    public VnPayService(IOptions<VnPay> options, IHttpContextAccessor accessor)
    {
        this.accessor = accessor;
        vnPay = options.Value;
    }
    public string ToUrl(string MaHoaDon, double SoTien)
    {
        // Get client IP address
        var ipAddress = accessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        
        // Create unique TxnRef with proper format
        var txnRef = $"{MaHoaDon}_{DateTime.Now:yyyyMMddHHmmss}";
        
        IDictionary<string, string> dict = new SortedDictionary<string, string>
    {
        {"vnp_Version", vnPay.Version},
        {"vnp_Command", vnPay.Command},
        {"vnp_TmnCode", vnPay.TmnCode},
        {"vnp_Locale", vnPay.Locale},
        {"vnp_OrderType", vnPay.OtherType},
        {"vnp_ReturnUrl", vnPay.ReturnUrl},
        {"vnp_IpAddr", ipAddress},
        {"vnp_Amount", ((long)(SoTien * 100)).ToString()}, // Must be integer
        {"vnp_TxnRef", txnRef}, // Fixed format
        {"vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss")},
        {"vnp_OrderInfo", $"Thanh toan don hang {MaHoaDon}"}, // Removed Vietnamese chars
        {"vnp_CurrCode", vnPay.Currcode}
    };

        string query = string.Join("&", dict.Select(p => $"{p.Key}={WebUtility.UrlEncode(p.Value)}"));

        string secureHash = Helper.HmacSha512(query, vnPay.HashSecret);

        return $"{vnPay.BaseUrl}?{query}&vnp_SecureHash={secureHash}";
    }
}