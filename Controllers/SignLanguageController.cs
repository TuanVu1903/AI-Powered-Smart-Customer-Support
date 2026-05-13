using Microsoft.AspNetCore.Mvc;
using System.Text;
using WebApp.Models.Repositories;
using WebApp.Models;

namespace WebApp.Controllers
{
    /// <summary>
    /// SignLanguageController - Xử lý nhận diện ngôn ngữ ký hiệu
    /// Tích hợp với API localhost:8001 và mapping sang logic giỏ hàng
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class SignLanguageController : BaseController
    {
        private readonly ILogger<SignLanguageController> _logger;
        private readonly HangHoaRepository _hangHoaRepository;
        private readonly GioHangRepository _gioHangRepository;

        public SignLanguageController(
            ILogger<SignLanguageController> logger,
            IConfiguration configuration)
        {
            _logger = logger;
            
            // Initialize repositories through Provider
            var provider = new Models.Base.BaseProvider(configuration);
            _hangHoaRepository = new HangHoaRepository(provider.Connection);
            _gioHangRepository = new GioHangRepository(provider.Connection);
        }

        /// <summary>
        /// POST: /SignLanguage/ProcessSignLanguageFromModal
        /// Xử lý text nhận diện được từ modal và thực hiện action tương ứng
        /// </summary>
        [HttpPost("ProcessSignLanguageFromModal")]
        [Route("~/SignLanguage/ProcessSignLanguageFromModal")]
        public async Task<IActionResult> ProcessSignLanguageFromModal([FromBody] SignLanguageRequest request)
        {
            try
            {
                _logger.LogInformation("Processing sign language recognition: {Text}", request.RecognizedText);

                if (string.IsNullOrWhiteSpace(request.RecognizedText))
                {
                    return BadRequest(new SignLanguageResponse
                    {
                        Success = false,
                        Message = "Không nhận diện được cử chỉ"
                    });
                }

                var recognizedText = request.RecognizedText.ToLower().Trim();

                // ==========================================
                // MAPPING LOGIC - Map recognized text to actions
                // ==========================================

                // Action 1: "tôi" -> Search for "áo sơ mi"
                if (recognizedText == "tôi" || 
                    recognizedText.Contains("mua áo sơ mi") || 
                    recognizedText.Contains("áo sơ mi"))
                {
                    return HandleSearchProduct("áo sơ mi");
                }

                // Action 2: "tôi muốn mua đồng hồ" -> Search for "đồng hồ"
                if (recognizedText.Contains("tôi muốn mua đồng hồ") || 
                    recognizedText.Contains("mua đồng hồ") ||
                    recognizedText.Contains("đồng hồ"))
                {
                    return HandleSearchProduct("đồng hồ");
                }

                // Action 3: "tôi muốn xem giỏ hàng" -> View cart
                if (recognizedText.Contains("tôi muốn xem giỏ hàng") ||
                    recognizedText.Contains("xem giỏ hàng") || 
                    recognizedText.Contains("giỏ hàng"))
                {
                    return HandleViewCart();
                }

                // Action 4: "tìm kiếm" or search related
                if (recognizedText.Contains("tìm") || recognizedText.Contains("search"))
                {
                    return HandleSearch(recognizedText);
                }

                // Default: Unknown gesture
                return Ok(new SignLanguageResponse
                {
                    Success = false,
                    Message = $"Không hiểu cử chỉ: '{request.RecognizedText}'. Vui lòng thử lại."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing sign language recognition");
                return StatusCode(500, new SignLanguageResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xử lý. Vui lòng thử lại."
                });
            }
        }

        /// <summary>
        /// Xử lý tìm kiếm sản phẩm
        /// Tìm sản phẩm theo từ khóa và chuyển đến trang kết quả tìm kiếm
        /// </summary>
        private IActionResult HandleSearchProduct(string keyword)
        {
            try
            {
                _logger.LogInformation("Searching for products with keyword: {Keyword}", keyword);

                // Tìm sản phẩm theo từ khóa
                var products = _hangHoaRepository.SearchByKey(keyword).ToList();

                if (!products.Any())
                {
                    return Ok(new SignLanguageResponse
                    {
                        Success = true,
                        Message = $"Không tìm thấy sản phẩm nào với từ khóa '{keyword}'",
                        RedirectUrl = $"/Product?search={Uri.EscapeDataString(keyword)}"
                    });
                }

                // Tìm thấy sản phẩm
                var productCount = products.Count;
                return Ok(new SignLanguageResponse
                {
                    Success = true,
                    Message = $"✅ Tìm thấy {productCount} sản phẩm '{keyword}'!",
                    RedirectUrl = $"/Product?search={Uri.EscapeDataString(keyword)}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching for products via sign language");
                return Ok(new SignLanguageResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi tìm kiếm sản phẩm"
                });
            }
        }

        /// <summary>
        /// Xử lý xem giỏ hàng
        /// </summary>
        private IActionResult HandleViewCart()
        {
            return Ok(new SignLanguageResponse
            {
                Success = true,
                Message = "Đang chuyển đến giỏ hàng...",
                CartUrl = "/Cart"
            });
        }

        /// <summary>
        /// Xử lý tìm kiếm sản phẩm
        /// </summary>
        private IActionResult HandleSearch(string recognizedText)
        {
            // Extract search keyword (simple implementation)
            var keyword = recognizedText.Replace("tìm", "").Replace("search", "").Trim();

            if (string.IsNullOrWhiteSpace(keyword))
            {
                keyword = "áo"; // Default search
            }

            return Ok(new SignLanguageResponse
            {
                Success = true,
                Message = $"Đang tìm kiếm: {keyword}",
                RedirectUrl = $"/Product?search={Uri.EscapeDataString(keyword)}"
            });
        }

        /// <summary>
        /// Log sign language usage for analytics
        /// </summary>
        [HttpPost("LogUsage")]
        public IActionResult LogUsage([FromBody] SignLanguageLogRequest logRequest)
        {
            try
            {
                _logger.LogInformation(
                    "Sign Language Usage - User: {UserId}, Command: {Command}, Success: {Success}", 
                    logRequest.UserId ?? "Anonymous", 
                    logRequest.RecognizedText, 
                    logRequest.Success);

                // TODO: Save to database for analytics
                // Create SignRecognitionSession table if needed

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging sign language usage");
                return Ok(new { success = false });
            }
        }
    }

    #region Request/Response Models

    /// <summary>
    /// Request model cho sign language recognition
    /// </summary>
    public class SignLanguageRequest
    {
        public string RecognizedText { get; set; } = string.Empty;
        public string? Context { get; set; }
    }

    /// <summary>
    /// Response model cho sign language recognition
    /// </summary>
    public class SignLanguageResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? CartUrl { get; set; }
        public string? RedirectUrl { get; set; }
        public string? ProductName { get; set; }
        public long? ProductId { get; set; }
    }

    /// <summary>
    /// Request model cho logging
    /// </summary>
    public class SignLanguageLogRequest
    {
        public string? UserId { get; set; }
        public string RecognizedText { get; set; } = string.Empty;
        public bool Success { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }

    #endregion
}

