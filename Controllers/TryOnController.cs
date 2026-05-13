using Microsoft.AspNetCore.Mvc;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.IO;
using Microsoft.AspNetCore.Http;
using System.Net.Http.Headers;
using System.Linq;
using System.Text.Json;

namespace WebApp.Controllers
{
    public class TryOnController : Controller
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly string _apiBaseUrl = "http://localhost:8000";
        private readonly ILogger<TryOnController> _logger;

        public TryOnController(IHttpClientFactory clientFactory, ILogger<TryOnController> logger)
        {
            _clientFactory = clientFactory;
            _logger = logger;
        }

        [HttpPost("/api/try-on")]
        public async Task<IActionResult> TryOn()
        {
            try
            {
                _logger.LogInformation("Bắt đầu xử lý yêu cầu thử đồ ảo");
                
                // Tạo client HTTP để gửi yêu cầu đến API bên ngoài
                var client = _clientFactory.CreateClient();
                
                // Tạo yêu cầu đến API bên ngoài
                var apiUrl = $"{_apiBaseUrl}/api/try-on";
                _logger.LogInformation($"Gửi yêu cầu đến API: {apiUrl}");
                
                // Tạo MultipartFormDataContent để gửi các file và dữ liệu
                var formData = new MultipartFormDataContent();
                
                // Xử lý file ảnh người dùng
                var personImage = Request.Form.Files.FirstOrDefault(f => f.Name == "person_image");
                if (personImage != null)
                {
                    _logger.LogInformation($"Đã nhận ảnh người dùng: {personImage.FileName}, {personImage.ContentType}, {personImage.Length} bytes");
                    var personImageContent = new StreamContent(personImage.OpenReadStream());
                    personImageContent.Headers.ContentType = new MediaTypeHeaderValue(personImage.ContentType);
                    formData.Add(personImageContent, "person_image", personImage.FileName);
                }
                else
                {
                    _logger.LogWarning("Thiếu ảnh người dùng");
                    return BadRequest(new { status = "error", message = "Thiếu ảnh người dùng" });
                }
                
                // Xử lý file ảnh sản phẩm (nếu có)
                var productImage = Request.Form.Files.FirstOrDefault(f => f.Name == "product_image");
                if (productImage != null)
                {
                    _logger.LogInformation($"Đã nhận ảnh sản phẩm: {productImage.FileName}, {productImage.ContentType}, {productImage.Length} bytes");
                    var productImageContent = new StreamContent(productImage.OpenReadStream());
                    productImageContent.Headers.ContentType = new MediaTypeHeaderValue(productImage.ContentType);
                    formData.Add(productImageContent, "product_image", productImage.FileName);
                }
                
                // Thêm prompt nếu có
                if (Request.Form.TryGetValue("prompt", out var promptValues))
                {
                    var prompt = promptValues.ToString();
                    _logger.LogInformation($"Đã nhận prompt: {prompt}");
                    formData.Add(new StringContent(prompt), "prompt");
                }
                
                // Gửi yêu cầu đến API bên ngoài
                _logger.LogInformation("Đang gửi yêu cầu đến API...");
                var response = await client.PostAsync(apiUrl, formData);
                
                // Đọc nội dung phản hồi
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"Đã nhận phản hồi từ API, độ dài: {responseContent.Length} ký tự");
                
                // Kiểm tra phản hồi có phải JSON hợp lệ không
                try
                {
                    // Thử phân tích JSON
                    var jsonDocument = JsonDocument.Parse(responseContent);
                    
                    // Nếu phân tích thành công, trả về nội dung JSON
                    return Content(responseContent, "application/json");
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogError($"Lỗi phân tích JSON: {jsonEx.Message}");
                    _logger.LogInformation($"Nội dung phản hồi không phải JSON hợp lệ, 100 ký tự đầu: {responseContent.Substring(0, Math.Min(100, responseContent.Length))}");
                    
                    // Nếu không phải JSON hợp lệ, tạo JSON mới với thông báo lỗi
                    return Json(new { 
                        status = "error", 
                        message = "Lỗi khi xử lý phản hồi từ API", 
                        technical_details = $"Không thể phân tích JSON: {jsonEx.Message}" 
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Lỗi xử lý yêu cầu: {ex.Message}");
                return StatusCode(500, new { status = "error", message = $"Lỗi: {ex.Message}" });
            }
        }
    }
}
