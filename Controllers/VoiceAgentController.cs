using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Text;
using WebApp.Services;

namespace WebApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VoiceAgentController : BaseController
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<VoiceAgentController> _logger;
        private readonly VoiceCommandService _voiceCommandService;

        public VoiceAgentController(
            HttpClient httpClient, 
            ILogger<VoiceAgentController> logger,
            VoiceCommandService voiceCommandService)
        {
            _httpClient = httpClient;
            _logger = logger;
            _voiceCommandService = voiceCommandService;
            _httpClient.BaseAddress = new Uri("http://localhost:8000"); // Groq API endpoint
        }

        [HttpPost("process")]
        public async Task<IActionResult> ProcessVoiceCommand([FromBody] VoiceCommandRequest request)
        {
            try
            {
                // Kiểm tra authentication (optional for some commands)
                var customerIdCookie = Request.Cookies["CustomerId"];
                long? customerId = null;
                if (!string.IsNullOrEmpty(customerIdCookie) && long.TryParse(customerIdCookie, out long customerIdParsed))
                {
                    customerId = customerIdParsed;
                }

                // Validate input
                if (string.IsNullOrWhiteSpace(request.Command))
                {
                    return BadRequest(new VoiceCommandResponse
                    {
                        Success = false,
                        Message = "Lệnh không được để trống",
                        SpeechText = "Tôi không nghe thấy lệnh của bạn"
                    });
                }

                _logger.LogInformation("Processing voice command for customer {CustomerId}: {Command}", 
                    customerId, request.Command);

                // Use new VoiceCommandService
                var result = await _voiceCommandService.ProcessCommandAsync(
                    request.Command, 
                    customerId, 
                    request.Context);

                // Convert to legacy response format
                var response = new VoiceCommandResponse
                {
                    Success = result.Success,
                    Message = result.Message,
                    SpeechText = result.SpeechText,
                    Actions = result.Actions.Select(a => new VoiceAction
                    {
                        Type = a.Type,
                        Target = a.Target,
                        Data = a.Data
                    }).ToList(),
                    Data = result.Data
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in VoiceAgentController.ProcessVoiceCommand");
                return StatusCode(500, new VoiceCommandResponse
                {
                    Success = false,
                    Message = "Lỗi hệ thống",
                    SpeechText = "Xin lỗi, có lỗi hệ thống xảy ra"
                });
            }
        }

        private async Task<VoiceCommandResponse> ProcessVoiceCommandAsync(string command, long customerId)
        {
            try
            {
                // 1. Gọi Groq LLM để phân tích intent
                var intent = await AnalyzeIntentWithGroq(command, customerId);
                
                // 2. Thực hiện action dựa trên intent
                var result = await ExecuteVoiceCommand(intent, customerId);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing voice command: {Command}", command);
                return new VoiceCommandResponse
                {
                    Success = false,
                    Message = "Xin lỗi, có lỗi xảy ra khi xử lý lệnh.",
                    SpeechText = "Xin lỗi, tôi không thể thực hiện yêu cầu này lúc này."
                };
            }
        }

        private async Task<VoiceIntent> AnalyzeIntentWithGroq(string command, long customerId)
        {
            // Tạo context cho user
            var userContext = await GetUserContext(customerId);
            
            var prompt = $@"
Bạn là AI assistant cho website thương mại điện tử. Phân tích lệnh tiếng Việt sau và trả về JSON.

Context người dùng:
- Tên: {userContext.CustomerName}
- Số sản phẩm trong giỏ: {userContext.CartItemCount}

Lệnh của người dùng: ""{command}""

Các intent có thể:
- SEARCH_PRODUCT: tìm kiếm sản phẩm
- VIEW_CART: xem giỏ hàng
- CHECKOUT: thanh toán
- LOGIN: đăng nhập
- NAVIGATE: điều hướng trang

Trả về CHÍNH XÁC format JSON này:
{{
  ""action"": ""INTENT_NAME"",
  ""parameters"": {{
    ""keyword"": ""từ khóa tìm kiếm nếu có""
  }},
  ""confidence"": 0.95,
  ""response_text"": ""Phản hồi bằng tiếng Việt cho người dùng""
}}";

            var payload = new { text = prompt };
            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("/api/chat", content);
            var responseContent = await response.Content.ReadAsStringAsync();
            
            dynamic result = JsonConvert.DeserializeObject(responseContent);
            string botReply = result?.answer ?? "";
            
            // Parse JSON response from Groq
            try
            {
                var intentData = JsonConvert.DeserializeObject<VoiceIntent>(botReply);
                return intentData ?? CreateFallbackIntent(command);
            }
            catch
            {
                // Fallback nếu Groq không trả về JSON đúng format
                return CreateFallbackIntent(command);
            }
        }

        private VoiceIntent CreateFallbackIntent(string command)
        {
            // Rule-based fallback
            command = command.ToLower();
            
            if (command.Contains("tìm") || command.Contains("search"))
                return new VoiceIntent 
                { 
                    Action = "SEARCH_PRODUCT", 
                    Confidence = 0.8,
                    ResponseText = "Tôi sẽ tìm sản phẩm cho bạn.",
                    Parameters = new Dictionary<string, object> { ["keyword"] = ExtractKeyword(command) }
                };
                
            if (command.Contains("giỏ hàng"))
                return new VoiceIntent 
                { 
                    Action = "VIEW_CART", 
                    Confidence = 0.9,
                    ResponseText = "Đang mở giỏ hàng của bạn."
                };
                
            return new VoiceIntent 
            { 
                Action = "UNKNOWN", 
                Confidence = 0.1,
                ResponseText = "Xin lỗi, tôi không hiểu lệnh này."
            };
        }

        private async Task<VoiceCommandResponse> ExecuteVoiceCommand(VoiceIntent intent, long customerId)
        {
            return intent.Action switch
            {
                "SEARCH_PRODUCT" => await HandleSearchProduct(intent, customerId),
                "VIEW_CART" => await HandleViewCart(customerId),
                "CHECKOUT" => await HandleCheckout(customerId),
                "NAVIGATE" => await HandleNavigate(intent),
                _ => new VoiceCommandResponse
                {
                    Success = false,
                    Message = intent.ResponseText ?? "Lệnh không được hỗ trợ",
                    SpeechText = intent.ResponseText ?? "Xin lỗi, tôi không hiểu yêu cầu này."
                }
            };
        }

        private async Task<VoiceCommandResponse> HandleSearchProduct(VoiceIntent intent, long customerId)
        {
            var keyword = intent.Parameters.GetValueOrDefault("keyword")?.ToString() ?? "";
            
            if (string.IsNullOrEmpty(keyword))
            {
                return new VoiceCommandResponse
                {
                    Success = false,
                    Message = "Bạn muốn tìm sản phẩm gì?",
                    SpeechText = "Vui lòng cho biết tên sản phẩm bạn muốn tìm."
                };
            }
            
            var products = Provider.HangHoa.GetAll()
                .Where(p => p.TenHangHoa.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .ToList();
            
            return new VoiceCommandResponse
            {
                Success = true,
                Message = $"Đã tìm thấy {products.Count} sản phẩm cho '{keyword}'",
                SpeechText = $"Tôi đã tìm thấy {products.Count} sản phẩm phù hợp với {keyword}. Đang chuyển đến trang kết quả.",
                Actions = new List<VoiceAction>
                {
                    new VoiceAction
                    {
                        Type = "NAVIGATE",
                        Target = "/Search",
                        Data = new Dictionary<string, object> { ["key"] = keyword }
                    }
                }
            };
        }

        private async Task<VoiceCommandResponse> HandleViewCart(long customerId)
        {
            var cartItems = Provider.GioHang.GetByIdKH(customerId.ToString());
            var totalAmount = cartItems.Sum(x => (x.GiaThanhToan ?? 0));
            
            return new VoiceCommandResponse
            {
                Success = true,
                Message = $"Giỏ hàng: {cartItems.Count} sản phẩm - {totalAmount:C}",
                SpeechText = $"Giỏ hàng của bạn có {cartItems.Count} sản phẩm với tổng giá trị {totalAmount:N0} đồng",
                Actions = new List<VoiceAction>
                {
                    new VoiceAction { Type = "NAVIGATE", Target = "/Cart" }
                }
            };
        }

        private async Task<VoiceCommandResponse> HandleCheckout(long customerId)
        {
            return new VoiceCommandResponse
            {
                Success = true,
                Message = "Đang chuyển đến trang thanh toán",
                SpeechText = "Tôi sẽ đưa bạn đến trang thanh toán",
                Actions = new List<VoiceAction>
                {
                    new VoiceAction { Type = "NAVIGATE", Target = "/Cart/Checkout" }
                }
            };
        }

        private async Task<VoiceCommandResponse> HandleNavigate(VoiceIntent intent)
        {
            var page = intent.Parameters.GetValueOrDefault("page")?.ToString() ?? "/";
            
            return new VoiceCommandResponse
            {
                Success = true,
                Message = "Đang chuyển trang",
                SpeechText = "Đang chuyển đến trang bạn yêu cầu",
                Actions = new List<VoiceAction>
                {
                    new VoiceAction { Type = "NAVIGATE", Target = page }
                }
            };
        }

        private async Task<UserContext> GetUserContext(long customerId)
        {
            var customer = Provider.KhachHang.GetById(customerId.ToString());
            var cartItems = Provider.GioHang.GetByIdKH(customerId.ToString());
            
            return new UserContext
            {
                CustomerName = customer?.TenKhachHang ?? "Khách hàng",
                CartItemCount = cartItems.Count
            };
        }

        private string ExtractKeyword(string command)
        {
            var commonWords = new[] { "tìm", "search", "tìm kiếm", "cho", "tôi", "xem", "mua" };
            var words = command.ToLower().Split(' ')
                .Where(w => !commonWords.Contains(w))
                .ToArray();
            
            return string.Join(" ", words);
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { status = "Voice Agent API is working", timestamp = DateTime.Now });
        }
    }

    // DTOs
    public class VoiceCommandRequest
    {
        public string Command { get; set; }
        public Dictionary<string, object> Context { get; set; } = new();
        public long Timestamp { get; set; }
    }

    public class VoiceCommandResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string SpeechText { get; set; }
        public List<VoiceAction> Actions { get; set; } = new();
        public Dictionary<string, object> Data { get; set; } = new();
    }

    public class VoiceAction
    {
        public string Type { get; set; }
        public string Target { get; set; }
        public Dictionary<string, object> Data { get; set; } = new();
    }

    public class VoiceIntent
    {
        public string Action { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new();
        public double Confidence { get; set; }
        public string ResponseText { get; set; }
    }

    public class UserContext
    {
        public string CustomerName { get; set; }
        public int CartItemCount { get; set; }
    }
}
