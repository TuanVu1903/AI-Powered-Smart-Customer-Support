using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using WebApp.Models;
using WebApp.Models.Base;

namespace WebApp.Controllers
{
    /// <summary>
    /// Advanced Voice Agent Controller
    /// Handles voice commands and orchestrates website actions
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class VoiceController : BaseController
    {
        private readonly IHubContext<VoiceAgentHub> _hubContext;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<VoiceController> _logger;

        public VoiceController(
            IHubContext<VoiceAgentHub> hubContext,
            IHttpClientFactory httpClientFactory,
            ILogger<VoiceController> logger)
        {
            _hubContext = hubContext;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// Process voice command from frontend
        /// </summary>
        [HttpPost("command")]
        public async Task<IActionResult> ProcessVoiceCommand([FromBody] VoiceCommandDto command)
        {
            try
            {
                _logger.LogInformation($"Processing voice command: {command.Text}");

                // Send to Python Voice Agent API
                var client = _httpClientFactory.CreateClient("VoiceAgent");
                var json = JsonConvert.SerializeObject(new
                {
                    text = command.Text,
                    session_id = command.SessionId,
                    context = command.Context
                });

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await client.PostAsync("/api/voice/command", content);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, "Voice agent error");
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<VoiceAgentResponse>(responseContent);

                // Notify connected clients via SignalR
                await _hubContext.Clients.Group(command.SessionId).SendAsync("VoiceCommandProcessed", result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing voice command");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Execute browser action from voice agent
        /// </summary>
        [HttpPost("execute-action")]
        public async Task<IActionResult> ExecuteAction([FromBody] BrowserActionDto action)
        {
            try
            {
                _logger.LogInformation($"Executing browser action: {action.Type}");

                var result = new ActionResult
                {
                    Success = true,
                    ActionType = action.Type,
                    SessionId = action.SessionId
                };

                // Execute action based on type
                switch (action.Type.ToLower())
                {
                    case "navigate":
                        result.Data = await HandleNavigation(action);
                        break;

                    case "search":
                        result.Data = await HandleSearch(action);
                        break;

                    case "add_to_cart":
                        result.Data = await HandleAddToCart(action);
                        break;

                    case "checkout":
                        result.Data = await HandleCheckout(action);
                        break;

                    case "click":
                        result.Data = await HandleClick(action);
                        break;

                    case "fill_form":
                        result.Data = await HandleFormFill(action);
                        break;

                    case "scroll":
                        result.Data = await HandleScroll(action);
                        break;

                    case "filter":
                        result.Data = await HandleFilter(action);
                        break;

                    case "sort":
                        result.Data = await HandleSort(action);
                        break;

                    case "get_info":
                        result.Data = await HandleGetInfo(action);
                        break;

                    default:
                        result.Success = false;
                        result.Error = $"Unknown action type: {action.Type}";
                        break;
                }

                // Notify client to execute action
                await _hubContext.Clients.Group(action.SessionId).SendAsync("ExecuteAction", result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing action");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get current voice agent status
        /// </summary>
        [HttpGet("status")]
        public async Task<IActionResult> GetStatus()
        {
            try
            {
                var client = _httpClientFactory.CreateClient("VoiceAgent");
                var response = await client.GetAsync("/api/voice/status");

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, "Voice agent unavailable");
                }

                var content = await response.Content.ReadAsStringAsync();
                return Ok(JsonConvert.DeserializeObject(content));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting voice agent status");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        #region Action Handlers

        private async Task<object> HandleNavigation(BrowserActionDto action)
        {
            var target = action.Parameters?.GetValueOrDefault("target", "home")?.ToString();
            
            // Return navigation instructions for frontend
            return new
            {
                url = GetNavigationUrl(target),
                target = target,
                method = "pushState"
            };
        }

        private async Task<object> HandleSearch(BrowserActionDto action)
        {
            try
            {
                var query = action.Parameters?.GetValueOrDefault("query", "")?.ToString();
                
                if (string.IsNullOrWhiteSpace(query))
                {
                    return new { error = "Search query is required", results = new object[0], totalCount = 0 };
                }

                _logger.LogInformation($"Voice search: {query}");

                // Use existing search functionality
                var searchResults = Provider.HangHoa.SearchByKey(query);
                
                if (searchResults == null || !searchResults.Any())
                {
                    return new 
                    { 
                        query = query,
                        results = new object[0], 
                        totalCount = 0,
                        message = "Không tìm thấy sản phẩm nào phù hợp."
                    };
                }

                var results = searchResults.Take(10).Select(product => new
                {
                    id = product.Id,
                    name = string.IsNullOrWhiteSpace(product.TenHangHoa_vi) ? product.TenHangHoa : product.TenHangHoa_vi,
                    name_en = product.TenHangHoa,
                    name_vi = product.TenHangHoa_vi,
                    price = product.GiaBan,
                    image = product.UrlhinhAnhChinh,
                    description = product.MoTa,
                    category = product.IdNhomHang,
                    active = product.Active
                }).ToArray();

                return new
                {
                    query = query,
                    results = results,
                    totalCount = searchResults.Count(),
                    message = $"Tìm thấy {results.Length} sản phẩm."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in voice search");
                return new { error = "Lỗi khi tìm kiếm", results = new object[0], totalCount = 0 };
            }
        }

        private async Task<object> HandleAddToCart(BrowserActionDto action)
        {
            try
            {
                var productId = Convert.ToInt64(action.Parameters?.GetValueOrDefault("product_id", 0));
                var quantity = Convert.ToInt32(action.Parameters?.GetValueOrDefault("quantity", 1));
                var color = action.Parameters?.GetValueOrDefault("color", "Mặc định")?.ToString();
                var size = action.Parameters?.GetValueOrDefault("size", "Mặc định")?.ToString();

                // Check if user is logged in
                var customerId = Request.Cookies["CustomerId"];
                if (string.IsNullOrEmpty(customerId) || !long.TryParse(customerId, out long customerIdLong))
                {
                    return new
                    {
                        success = false,
                        error = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng",
                        requireLogin = true
                    };
                }

                // Check if product exists
                var product = Provider.HangHoa.GetById(productId);
                if (product == null)
                {
                    return new
                    {
                        success = false,
                        error = "Sản phẩm không tồn tại"
                    };
                }

                _logger.LogInformation($"Voice add to cart: Product {productId}, Quantity {quantity}, Customer {customerId}");

                // Get existing cart items
                var gioHangList = Provider.GioHang.GetByIdKH(customerId);
                var existingItem = gioHangList.FirstOrDefault(item => 
                    item.IdHangHoa == productId && 
                    item.Size == size && 
                    item.Color == color);

                if (existingItem != null)
                {
                    // Update existing item
                    existingItem.SoLuong += quantity;
                    var updateGioHang = new GioHang
                    {
                        Id = existingItem.GioHangId,
                        Size = existingItem.Size,
                        Color = existingItem.Color,
                        IdHangHoa = existingItem.IdHangHoa,
                        SoLuong = existingItem.SoLuong,
                        IdKhachHang = existingItem.IdKhachHang,  // Already long, no conversion needed
                        MaGioHang = existingItem.MaGioHang,
                        DaThanhToan = existingItem.DaThanhToan,
                        NgayThanhToan = existingItem.NgayThanhToan
                    };
                    Provider.GioHang.Update(updateGioHang);
                }
                else
                {
                    // Add new item
                    var newGioHang = new GioHang
                    {
                        MaGioHang = gioHangList.FirstOrDefault()?.MaGioHang ?? 
                                   "GH_" + DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + customerIdLong,
                        Color = color,
                        Size = size,
                        IdKhachHang = customerIdLong,  // Use long variable instead of string
                        DaThanhToan = false,
                        IdHangHoa = productId,
                        NgayThanhToan = null,
                        SoLuong = quantity
                    };
                    Provider.GioHang.Add(newGioHang);
                }

                // Get updated cart count
                var updatedCart = Provider.GioHang.GetByIdKH(customerId);
                var cartTotal = updatedCart.Sum(x => x.SoLuong ?? 0);

                return new
                {
                    success = true,
                    productId = productId,
                    productName = product.TenHangHoa,
                    quantity = quantity,
                    cartTotal = cartTotal,
                    message = $"Đã thêm {product.TenHangHoa} vào giỏ hàng"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in voice add to cart");
                return new
                {
                    success = false,
                    error = "Lỗi khi thêm vào giỏ hàng"
                };
            }
        }

        private async Task<object> HandleCheckout(BrowserActionDto action)
        {
            try
            {
                // Check if user is logged in
                var customerId = Request.Cookies["CustomerId"];
                if (string.IsNullOrEmpty(customerId))
                {
                    return new
                    {
                        success = false,
                        error = "Vui lòng đăng nhập để tiến hành thanh toán",
                        requireLogin = true,
                        redirectUrl = "/Auth/Login"
                    };
                }

                // Check if cart has items
                var cartItems = Provider.GioHang.GetByIdKH(customerId);
                if (cartItems == null || !cartItems.Any())
                {
                    return new
                    {
                        success = false,
                        error = "Giỏ hàng trống. Vui lòng thêm sản phẩm trước khi thanh toán.",
                        redirectUrl = "/"
                    };
                }

                _logger.LogInformation($"Voice checkout for customer: {customerId}");

                return new
                {
                    success = true,
                    redirectUrl = "/Cart/Checkout",
                    message = "Chuyển đến trang thanh toán",
                    cartItemCount = cartItems.Count(),
                    totalAmount = cartItems.Sum(x => (x.SoLuong ?? 0) * (Provider.HangHoa.GetById(x.IdHangHoa)?.GiaBan ?? 0))
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in voice checkout");
                return new
                {
                    success = false,
                    error = "Lỗi khi xử lý thanh toán"
                };
            }
        }

        private async Task<object> HandleClick(BrowserActionDto action)
        {
            var element = action.Parameters?.GetValueOrDefault("element", "")?.ToString();
            
            return new
            {
                selector = GetElementSelector(element),
                action = "click"
            };
        }

        private async Task<object> HandleFormFill(BrowserActionDto action)
        {
            var formData = action.Parameters?.GetValueOrDefault("form_data", new Dictionary<string, object>());
            
            return new
            {
                formId = action.Parameters?.GetValueOrDefault("form_id", ""),
                data = formData
            };
        }

        private async Task<object> HandleScroll(BrowserActionDto action)
        {
            var direction = action.Parameters?.GetValueOrDefault("direction", "down")?.ToString();
            var amount = Convert.ToInt32(action.Parameters?.GetValueOrDefault("amount", 300));

            return new
            {
                direction = direction,
                pixels = amount
            };
        }

        private async Task<object> HandleFilter(BrowserActionDto action)
        {
            var filters = action.Parameters?.GetValueOrDefault("filters", new Dictionary<string, object>());
            
            return new
            {
                filters = filters,
                reload = true
            };
        }

        private async Task<object> HandleSort(BrowserActionDto action)
        {
            var sortBy = action.Parameters?.GetValueOrDefault("sort_by", "relevance")?.ToString();
            var order = action.Parameters?.GetValueOrDefault("order", "desc")?.ToString();

            return new
            {
                sortBy = sortBy,
                order = order,
                reload = true
            };
        }

        private async Task<object> HandleGetInfo(BrowserActionDto action)
        {
            var infoType = action.Parameters?.GetValueOrDefault("info_type", "product")?.ToString();
            var target = action.Parameters?.GetValueOrDefault("target", "")?.ToString();

            // Get information based on type
            return new
            {
                type = infoType,
                target = target,
                data = new { /* mock data */ }
            };
        }

        private string GetNavigationUrl(string target)
        {
            var routes = new Dictionary<string, string>
            {
                ["home"] = "/",
                ["cart"] = "/Cart",
                ["checkout"] = "/Cart/Checkout",
                ["profile"] = "/Auth/Update",
                ["login"] = "/Auth/Login",
                ["register"] = "/Auth/Register",
                ["products"] = "/Home",
                ["search"] = "/Home/SearchResults"
            };

            return routes.GetValueOrDefault(target.ToLower(), "/");
        }

        private string GetElementSelector(string element)
        {
            var selectors = new Dictionary<string, string>
            {
                ["search"] = "#searchButton",
                ["cart"] = ".cart-icon",
                ["menu"] = ".menu-toggle",
                ["filter"] = ".filter-button",
                ["sort"] = "#sortDropdown"
            };

            return selectors.GetValueOrDefault(element.ToLower(), element);
        }

        #endregion
    }

    #region DTOs

    public class VoiceCommandDto
    {
        public string Text { get; set; }
        public string SessionId { get; set; }
        public Dictionary<string, object> Context { get; set; }
    }

    public class VoiceAgentResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public ActionResultData ActionResult { get; set; }
        public string SessionId { get; set; }
    }

    public class ActionResultData
    {
        public string ActionType { get; set; }
        public object Data { get; set; }
        public string Error { get; set; }
    }

    public class BrowserActionDto
    {
        public string Type { get; set; }
        public string SessionId { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
    }

    public class ActionResult
    {
        public bool Success { get; set; }
        public string ActionType { get; set; }
        public string SessionId { get; set; }
        public object Data { get; set; }
        public string Error { get; set; }
    }

    #endregion
}
