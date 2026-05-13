using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebApp.Models;
using WebApp.Models.Base;

namespace WebApp.Services
{
    /// <summary>
    /// Comprehensive Voice Command Service
    /// Handles all voice command processing with intent recognition
    /// </summary>
    public class VoiceCommandService
    {
        private readonly SiteProvider _provider;
        private readonly ILogger<VoiceCommandService> _logger;
        private readonly AprioriService _aprioriService;

        public VoiceCommandService(
            SiteProvider provider, 
            ILogger<VoiceCommandService> logger,
            AprioriService aprioriService)
        {
            _provider = provider;
            _logger = logger;
            _aprioriService = aprioriService;
        }

        /// <summary>
        /// Process voice command and return action result
        /// </summary>
        public async Task<VoiceCommandResult> ProcessCommandAsync(string command, long? customerId = null, Dictionary<string, object>? context = null)
        {
            try
            {
                _logger.LogInformation($"Processing voice command: {command}");

                // Normalize command
                var normalizedCommand = NormalizeCommand(command);

                // Detect intent
                var intent = DetectIntent(normalizedCommand);

                // Log command
                await LogVoiceCommandAsync(command, intent, customerId);

                // Execute based on intent
                return intent.Category switch
                {
                    VoiceCommandCategory.Navigation => await HandleNavigationAsync(intent, context),
                    VoiceCommandCategory.Search => await HandleSearchAsync(intent, context),
                    VoiceCommandCategory.Filter => await HandleFilterAsync(intent, context),
                    VoiceCommandCategory.Sort => await HandleSortAsync(intent, context),
                    VoiceCommandCategory.ProductDetail => await HandleProductDetailAsync(intent, context),
                    VoiceCommandCategory.Cart => await HandleCartAsync(intent, customerId, context),
                    VoiceCommandCategory.Checkout => await HandleCheckoutAsync(intent, customerId, context),
                    VoiceCommandCategory.Support => await HandleSupportAsync(intent, context),
                    VoiceCommandCategory.UIControl => await HandleUIControlAsync(intent, context),
                    VoiceCommandCategory.Recommendation => await HandleRecommendationAsync(intent, customerId, context),
                    _ => CreateErrorResult("Xin lỗi, tôi không hiểu lệnh này.")
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing voice command: {command}");
                return CreateErrorResult("Có lỗi xảy ra khi xử lý lệnh.");
            }
        }

        #region Intent Detection

        private string NormalizeCommand(string command)
        {
            return command.ToLower().Trim()
                .Replace("á", "a").Replace("à", "a").Replace("ả", "a").Replace("ã", "a").Replace("ạ", "a")
                .Replace("ă", "a").Replace("ắ", "a").Replace("ằ", "a").Replace("ẳ", "a").Replace("ẵ", "a").Replace("ặ", "a")
                .Replace("â", "a").Replace("ấ", "a").Replace("ầ", "a").Replace("ẩ", "a").Replace("ẫ", "a").Replace("ậ", "a")
                .Replace("é", "e").Replace("è", "e").Replace("ẻ", "e").Replace("ẽ", "e").Replace("ẹ", "e")
                .Replace("ê", "e").Replace("ế", "e").Replace("ề", "e").Replace("ể", "e").Replace("ễ", "e").Replace("ệ", "e")
                .Replace("í", "i").Replace("ì", "i").Replace("ỉ", "i").Replace("ĩ", "i").Replace("ị", "i")
                .Replace("ó", "o").Replace("ò", "o").Replace("ỏ", "o").Replace("õ", "o").Replace("ọ", "o")
                .Replace("ô", "o").Replace("ố", "o").Replace("ồ", "o").Replace("ổ", "o").Replace("ỗ", "o").Replace("ộ", "o")
                .Replace("ơ", "o").Replace("ớ", "o").Replace("ờ", "o").Replace("ở", "o").Replace("ỡ", "o").Replace("ợ", "o")
                .Replace("ú", "u").Replace("ù", "u").Replace("ủ", "u").Replace("ũ", "u").Replace("ụ", "u")
                .Replace("ư", "u").Replace("ứ", "u").Replace("ừ", "u").Replace("ử", "u").Replace("ữ", "u").Replace("ự", "u")
                .Replace("ý", "y").Replace("ỳ", "y").Replace("ỷ", "y").Replace("ỹ", "y").Replace("ỵ", "y")
                .Replace("đ", "d");
        }

        private VoiceIntent DetectIntent(string normalizedCommand)
        {
            var intent = new VoiceIntent { OriginalCommand = normalizedCommand };

            // Navigation patterns
            if (ContainsAny(normalizedCommand, "trang chu", "home", "ve trang chu"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "HOME";
                intent.Confidence = 0.95;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "danh muc", "category", "loai san pham"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "CATEGORY";
                intent.Confidence = 0.95;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "gio hang", "cart", "xem gio"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "CART";
                intent.Confidence = 0.95;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "tai khoan", "account", "ho so"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "ACCOUNT";
                intent.Confidence = 0.95;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "quay lai", "back", "tro lai"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "BACK";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "tien", "forward", "tiep theo"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "FORWARD";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "cuon xuong", "scroll down", "xuong"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "SCROLL_DOWN";
                intent.Confidence = 0.85;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "cuon len", "scroll up", "len"))
            {
                intent.Category = VoiceCommandCategory.Navigation;
                intent.Action = "SCROLL_UP";
                intent.Confidence = 0.85;
                return intent;
            }

            // Search patterns
            if (ContainsAny(normalizedCommand, "tim", "search", "tim kiem"))
            {
                intent.Category = VoiceCommandCategory.Search;
                intent.Action = "SEARCH";
                intent.Confidence = 0.9;
                intent.Parameters["keyword"] = ExtractSearchKeyword(normalizedCommand);
                
                // Detect search type
                if (ContainsAny(normalizedCommand, "ao", "shirt", "blouse"))
                    intent.Parameters["type"] = "ao";
                else if (ContainsAny(normalizedCommand, "quan", "pants", "jeans"))
                    intent.Parameters["type"] = "quan";
                else if (ContainsAny(normalizedCommand, "vay", "dam", "dress", "skirt"))
                    intent.Parameters["type"] = "vay";
                
                // Detect color
                var color = ExtractColor(normalizedCommand);
                if (!string.IsNullOrEmpty(color))
                    intent.Parameters["color"] = color;
                
                // Detect size
                var size = ExtractSize(normalizedCommand);
                if (!string.IsNullOrEmpty(size))
                    intent.Parameters["size"] = size;
                
                // Detect brand
                var brand = ExtractBrand(normalizedCommand);
                if (!string.IsNullOrEmpty(brand))
                    intent.Parameters["brand"] = brand;
                
                return intent;
            }

            // Filter patterns
            if (ContainsAny(normalizedCommand, "loc", "filter", "chi hien thi"))
            {
                intent.Category = VoiceCommandCategory.Filter;
                intent.Action = "FILTER";
                intent.Confidence = 0.85;
                
                // Extract filter criteria
                if (ContainsAny(normalizedCommand, "gia", "price"))
                {
                    intent.Parameters["filterType"] = "price";
                    ExtractPriceRange(normalizedCommand, intent.Parameters);
                }
                else if (ContainsAny(normalizedCommand, "mau", "color"))
                {
                    intent.Parameters["filterType"] = "color";
                    intent.Parameters["color"] = ExtractColor(normalizedCommand);
                }
                else if (ContainsAny(normalizedCommand, "size", "co"))
                {
                    intent.Parameters["filterType"] = "size";
                    intent.Parameters["size"] = ExtractSize(normalizedCommand);
                }
                else if (ContainsAny(normalizedCommand, "moi", "new", "san pham moi"))
                {
                    intent.Parameters["filterType"] = "new";
                }
                
                return intent;
            }

            // Sort patterns
            if (ContainsAny(normalizedCommand, "sap xep", "sort", "thu tu"))
            {
                intent.Category = VoiceCommandCategory.Sort;
                intent.Action = "SORT";
                intent.Confidence = 0.85;
                
                if (ContainsAny(normalizedCommand, "tang", "ascending", "thap den cao"))
                {
                    intent.Parameters["order"] = "asc";
                }
                else if (ContainsAny(normalizedCommand, "giam", "descending", "cao den thap"))
                {
                    intent.Parameters["order"] = "desc";
                }
                
                if (ContainsAny(normalizedCommand, "gia", "price"))
                    intent.Parameters["sortBy"] = "price";
                else if (ContainsAny(normalizedCommand, "ten", "name"))
                    intent.Parameters["sortBy"] = "name";
                else
                    intent.Parameters["sortBy"] = "price"; // default
                
                return intent;
            }

            // Product detail patterns
            if (ContainsAny(normalizedCommand, "chi tiet", "detail", "xem chi tiet"))
            {
                intent.Category = VoiceCommandCategory.ProductDetail;
                intent.Action = "VIEW_DETAIL";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "hinh tiep", "next image", "anh tiep"))
            {
                intent.Category = VoiceCommandCategory.ProductDetail;
                intent.Action = "NEXT_IMAGE";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "mo ta", "description", "thong tin"))
            {
                intent.Category = VoiceCommandCategory.ProductDetail;
                intent.Action = "VIEW_DESCRIPTION";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "danh gia", "review", "nhan xet"))
            {
                intent.Category = VoiceCommandCategory.ProductDetail;
                intent.Action = "VIEW_REVIEWS";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "kiem tra size", "check size", "size co san"))
            {
                intent.Category = VoiceCommandCategory.ProductDetail;
                intent.Action = "CHECK_SIZE";
                intent.Confidence = 0.9;
                return intent;
            }

            // Cart operations
            if (ContainsAny(normalizedCommand, "them vao gio", "add to cart", "cho vao gio"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "ADD_TO_CART";
                intent.Confidence = 0.95;
                
                var size = ExtractSize(normalizedCommand);
                if (!string.IsNullOrEmpty(size))
                    intent.Parameters["size"] = size;
                
                var color = ExtractColor(normalizedCommand);
                if (!string.IsNullOrEmpty(color))
                    intent.Parameters["color"] = color;
                
                var quantity = ExtractQuantity(normalizedCommand);
                if (quantity > 0)
                    intent.Parameters["quantity"] = quantity;
                
                return intent;
            }

            if (ContainsAny(normalizedCommand, "chon size"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "SELECT_SIZE";
                intent.Confidence = 0.9;
                intent.Parameters["size"] = ExtractSize(normalizedCommand);
                return intent;
            }

            if (ContainsAny(normalizedCommand, "chon mau"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "SELECT_COLOR";
                intent.Confidence = 0.9;
                intent.Parameters["color"] = ExtractColor(normalizedCommand);
                return intent;
            }

            if (ContainsAny(normalizedCommand, "tang so luong", "them so luong", "increase"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "INCREASE_QUANTITY";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "giam so luong", "bot so luong", "decrease"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "DECREASE_QUANTITY";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "xoa khoi gio", "remove", "xoa san pham"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "REMOVE_FROM_CART";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "xoa toan bo", "clear cart", "xoa het"))
            {
                intent.Category = VoiceCommandCategory.Cart;
                intent.Action = "CLEAR_CART";
                intent.Confidence = 0.9;
                return intent;
            }

            // Checkout patterns
            if (ContainsAny(normalizedCommand, "thanh toan", "checkout", "dat hang"))
            {
                intent.Category = VoiceCommandCategory.Checkout;
                intent.Action = "CHECKOUT";
                intent.Confidence = 0.95;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "chon dia chi", "address", "dia chi giao hang"))
            {
                intent.Category = VoiceCommandCategory.Checkout;
                intent.Action = "SELECT_ADDRESS";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "phuong thuc thanh toan", "payment method"))
            {
                intent.Category = VoiceCommandCategory.Checkout;
                intent.Action = "SELECT_PAYMENT";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "xac nhan", "confirm", "dong y"))
            {
                intent.Category = VoiceCommandCategory.Checkout;
                intent.Action = "CONFIRM_ORDER";
                intent.Confidence = 0.9;
                return intent;
            }

            // Support patterns
            if (ContainsAny(normalizedCommand, "chinh sach", "policy", "doi tra"))
            {
                intent.Category = VoiceCommandCategory.Support;
                intent.Action = "RETURN_POLICY";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "phi ship", "shipping fee", "phi van chuyen"))
            {
                intent.Category = VoiceCommandCategory.Support;
                intent.Action = "SHIPPING_FEE";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "thoi gian giao", "delivery time", "bao lau"))
            {
                intent.Category = VoiceCommandCategory.Support;
                intent.Action = "DELIVERY_TIME";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "kiem tra don", "check order", "trang thai don"))
            {
                intent.Category = VoiceCommandCategory.Support;
                intent.Action = "CHECK_ORDER";
                intent.Confidence = 0.9;
                return intent;
            }

            // UI Control patterns
            if (ContainsAny(normalizedCommand, "dong", "close", "tat"))
            {
                intent.Category = VoiceCommandCategory.UIControl;
                intent.Action = "CLOSE";
                intent.Confidence = 0.85;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "phong to", "zoom in", "to len"))
            {
                intent.Category = VoiceCommandCategory.UIControl;
                intent.Action = "ZOOM_IN";
                intent.Confidence = 0.85;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "thu nho", "zoom out", "nho lai"))
            {
                intent.Category = VoiceCommandCategory.UIControl;
                intent.Action = "ZOOM_OUT";
                intent.Confidence = 0.85;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "bat che do toi", "dark mode", "che do toi"))
            {
                intent.Category = VoiceCommandCategory.UIControl;
                intent.Action = "DARK_MODE_ON";
                intent.Confidence = 0.9;
                return intent;
            }

            if (ContainsAny(normalizedCommand, "tat che do toi", "light mode", "che do sang"))
            {
                intent.Category = VoiceCommandCategory.UIControl;
                intent.Action = "DARK_MODE_OFF";
                intent.Confidence = 0.9;
                return intent;
            }

            // Recommendation patterns
            if (ContainsAny(normalizedCommand, "goi y", "recommend", "de xuat"))
            {
                intent.Category = VoiceCommandCategory.Recommendation;
                
                if (ContainsAny(normalizedCommand, "nam", "men", "male"))
                {
                    intent.Action = "RECOMMEND_GENDER";
                    intent.Parameters["gender"] = "male";
                }
                else if (ContainsAny(normalizedCommand, "nu", "women", "female"))
                {
                    intent.Action = "RECOMMEND_GENDER";
                    intent.Parameters["gender"] = "female";
                }
                else if (ContainsAny(normalizedCommand, "xu huong", "trend", "hot"))
                {
                    intent.Action = "RECOMMEND_TRENDING";
                }
                else if (ContainsAny(normalizedCommand, "lich su", "history", "da mua"))
                {
                    intent.Action = "RECOMMEND_HISTORY";
                }
                else if (ContainsAny(normalizedCommand, "outfit", "phoi do", "set do"))
                {
                    intent.Action = "RECOMMEND_OUTFIT";
                }
                else if (ContainsAny(normalizedCommand, "tuong tu", "similar", "giong"))
                {
                    intent.Action = "RECOMMEND_SIMILAR";
                }
                else
                {
                    intent.Action = "RECOMMEND_GENERAL";
                }
                
                intent.Confidence = 0.85;
                return intent;
            }

            // Unknown intent
            intent.Category = VoiceCommandCategory.Unknown;
            intent.Action = "UNKNOWN";
            intent.Confidence = 0.1;
            return intent;
        }

        #endregion

        #region Command Handlers

        private async Task<VoiceCommandResult> HandleNavigationAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "HOME":
                    result.Message = "Đang chuyển về trang chủ";
                    result.SpeechText = "Đang chuyển về trang chủ";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/",
                        Method = "redirect"
                    });
                    break;

                case "CATEGORY":
                    result.Message = "Đang mở danh mục sản phẩm";
                    result.SpeechText = "Đang mở danh mục sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/Home/Categories",
                        Method = "redirect"
                    });
                    break;

                case "CART":
                    result.Message = "Đang mở giỏ hàng";
                    result.SpeechText = "Đang mở giỏ hàng của bạn";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/Cart",
                        Method = "redirect"
                    });
                    break;

                case "ACCOUNT":
                    result.Message = "Đang mở tài khoản";
                    result.SpeechText = "Đang mở trang tài khoản của bạn";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/Auth/Update",
                        Method = "redirect"
                    });
                    break;

                case "BACK":
                    result.Message = "Quay lại trang trước";
                    result.SpeechText = "Quay lại trang trước";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "history",
                        Target = "back"
                    });
                    break;

                case "FORWARD":
                    result.Message = "Chuyển sang trang tiếp theo";
                    result.SpeechText = "Chuyển sang trang tiếp theo";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "history",
                        Target = "forward"
                    });
                    break;

                case "SCROLL_DOWN":
                    result.Message = "Cuộn xuống";
                    result.SpeechText = "Đang cuộn xuống";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "scroll",
                        Target = "down",
                        Data = new Dictionary<string, object> { ["amount"] = 300 }
                    });
                    break;

                case "SCROLL_UP":
                    result.Message = "Cuộn lên";
                    result.SpeechText = "Đang cuộn lên";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "scroll",
                        Target = "up",
                        Data = new Dictionary<string, object> { ["amount"] = 300 }
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Lệnh điều hướng không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleSearchAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var keyword = intent.Parameters.GetValueOrDefault("keyword")?.ToString() ?? "";
            var type = intent.Parameters.GetValueOrDefault("type")?.ToString();
            var color = intent.Parameters.GetValueOrDefault("color")?.ToString();
            var size = intent.Parameters.GetValueOrDefault("size")?.ToString();
            var brand = intent.Parameters.GetValueOrDefault("brand")?.ToString();

            if (string.IsNullOrEmpty(keyword) && string.IsNullOrEmpty(type))
            {
                return CreateErrorResult("Bạn muốn tìm sản phẩm gì?");
            }

            // Build search query
            var searchQuery = keyword;
            if (!string.IsNullOrEmpty(type))
                searchQuery = $"{type} {searchQuery}".Trim();

            // Perform search
            var products = _provider.HangHoa.SearchByKey(searchQuery);

            // Apply additional filters if specified
            if (!string.IsNullOrEmpty(color))
            {
                // Note: Màu sắc cần được thêm vào database
                _logger.LogWarning("Color filter requested but not yet implemented in database");
            }

            if (!string.IsNullOrEmpty(size))
            {
                // Note: Size filter cần được thêm vào database
                _logger.LogWarning("Size filter requested but not yet implemented in database");
            }

            if (!string.IsNullOrEmpty(brand))
            {
                // Note: Brand filter cần được thêm vào database
                _logger.LogWarning("Brand filter requested but not yet implemented in database");
            }

            var result = new VoiceCommandResult
            {
                Success = true,
                Message = $"Tìm thấy {products.Count} sản phẩm",
                SpeechText = $"Tôi đã tìm thấy {products.Count} sản phẩm phù hợp",
                Data = new Dictionary<string, object>
                {
                    ["products"] = products.Take(20).ToList(),
                    ["totalCount"] = products.Count,
                    ["searchQuery"] = searchQuery
                }
            };

            result.Actions.Add(new VoiceActionResult
            {
                Type = "navigate",
                Target = $"/Search?key={Uri.EscapeDataString(searchQuery)}",
                Method = "redirect"
            });

            return result;
        }

        private async Task<VoiceCommandResult> HandleFilterAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var filterType = intent.Parameters.GetValueOrDefault("filterType")?.ToString();
            var result = new VoiceCommandResult { Success = true };

            switch (filterType)
            {
                case "price":
                    var minPrice = intent.Parameters.GetValueOrDefault("minPrice");
                    var maxPrice = intent.Parameters.GetValueOrDefault("maxPrice");
                    result.Message = $"Lọc sản phẩm theo giá";
                    result.SpeechText = $"Đang lọc sản phẩm theo khoảng giá bạn yêu cầu";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "filter",
                        Target = "price",
                        Data = new Dictionary<string, object>
                        {
                            ["minPrice"] = minPrice ?? 0,
                            ["maxPrice"] = maxPrice ?? 999999999
                        }
                    });
                    break;

                case "color":
                    var color = intent.Parameters.GetValueOrDefault("color")?.ToString();
                    result.Message = $"Lọc sản phẩm màu {color}";
                    result.SpeechText = $"Đang lọc sản phẩm màu {color}";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "filter",
                        Target = "color",
                        Data = new Dictionary<string, object> { ["color"] = color ?? "" }
                    });
                    _logger.LogWarning("Color filter not yet fully implemented in database");
                    break;

                case "size":
                    var size = intent.Parameters.GetValueOrDefault("size")?.ToString();
                    result.Message = $"Lọc sản phẩm size {size}";
                    result.SpeechText = $"Đang lọc sản phẩm size {size}";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "filter",
                        Target = "size",
                        Data = new Dictionary<string, object> { ["size"] = size ?? "" }
                    });
                    _logger.LogWarning("Size filter not yet fully implemented in database");
                    break;

                case "new":
                    result.Message = "Lọc sản phẩm mới";
                    result.SpeechText = "Đang hiển thị các sản phẩm mới nhất";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "filter",
                        Target = "new",
                        Data = new Dictionary<string, object> { ["days"] = 30 }
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Loại lọc không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleSortAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var sortBy = intent.Parameters.GetValueOrDefault("sortBy")?.ToString() ?? "price";
            var order = intent.Parameters.GetValueOrDefault("order")?.ToString() ?? "asc";

            var result = new VoiceCommandResult
            {
                Success = true,
                Message = $"Sắp xếp theo {sortBy} {(order == "asc" ? "tăng dần" : "giảm dần")}",
                SpeechText = $"Đang sắp xếp sản phẩm theo {sortBy} {(order == "asc" ? "từ thấp đến cao" : "từ cao đến thấp")}"
            };

            result.Actions.Add(new VoiceActionResult
            {
                Type = "sort",
                Target = sortBy,
                Data = new Dictionary<string, object>
                {
                    ["sortBy"] = sortBy,
                    ["order"] = order
                }
            });

            return result;
        }

        private async Task<VoiceCommandResult> HandleProductDetailAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "VIEW_DETAIL":
                    result.Message = "Xem chi tiết sản phẩm";
                    result.SpeechText = "Đang mở trang chi tiết sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "view_detail"
                    });
                    break;

                case "NEXT_IMAGE":
                    result.Message = "Xem hình tiếp theo";
                    result.SpeechText = "Đang chuyển sang hình tiếp theo";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "next_image"
                    });
                    break;

                case "VIEW_DESCRIPTION":
                    result.Message = "Xem mô tả sản phẩm";
                    result.SpeechText = "Đang hiển thị mô tả sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "view_description"
                    });
                    break;

                case "VIEW_REVIEWS":
                    result.Message = "Xem đánh giá";
                    result.SpeechText = "Đang hiển thị các đánh giá của sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "view_reviews"
                    });
                    break;

                case "CHECK_SIZE":
                    result.Message = "Kiểm tra size";
                    result.SpeechText = "Đang kiểm tra các size có sẵn";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "check_size"
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Lệnh không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleCartAsync(VoiceIntent intent, long? customerId, Dictionary<string, object>? context)
        {
            if (!customerId.HasValue)
            {
                return CreateErrorResult("Vui lòng đăng nhập để sử dụng giỏ hàng", requireLogin: true);
            }

            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "ADD_TO_CART":
                    var productId = context?.GetValueOrDefault("productId");
                    if (productId == null)
                    {
                        result.Success = false;
                        result.Message = "Không xác định được sản phẩm";
                        result.SpeechText = "Vui lòng chọn sản phẩm trước khi thêm vào giỏ";
                        break;
                    }

                    var size = intent.Parameters.GetValueOrDefault("size")?.ToString() ?? "M";
                    var color = intent.Parameters.GetValueOrDefault("color")?.ToString() ?? "Mặc định";
                    var quantity = Convert.ToInt32(intent.Parameters.GetValueOrDefault("quantity", 1));

                    result.Message = "Đã thêm vào giỏ hàng";
                    result.SpeechText = $"Đã thêm {quantity} sản phẩm vào giỏ hàng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "add",
                        Data = new Dictionary<string, object>
                        {
                            ["productId"] = productId,
                            ["size"] = size,
                            ["color"] = color,
                            ["quantity"] = quantity
                        }
                    });
                    break;

                case "SELECT_SIZE":
                    size = intent.Parameters.GetValueOrDefault("size")?.ToString() ?? "M";
                    result.Message = $"Đã chọn size {size}";
                    result.SpeechText = $"Đã chọn size {size}";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "select_size",
                        Data = new Dictionary<string, object> { ["size"] = size }
                    });
                    break;

                case "SELECT_COLOR":
                    color = intent.Parameters.GetValueOrDefault("color")?.ToString() ?? "Mặc định";
                    result.Message = $"Đã chọn màu {color}";
                    result.SpeechText = $"Đã chọn màu {color}";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "select_color",
                        Data = new Dictionary<string, object> { ["color"] = color }
                    });
                    break;

                case "INCREASE_QUANTITY":
                    result.Message = "Tăng số lượng";
                    result.SpeechText = "Đã tăng số lượng sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "increase_quantity"
                    });
                    break;

                case "DECREASE_QUANTITY":
                    result.Message = "Giảm số lượng";
                    result.SpeechText = "Đã giảm số lượng sản phẩm";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "decrease_quantity"
                    });
                    break;

                case "REMOVE_FROM_CART":
                    result.Message = "Xóa sản phẩm khỏi giỏ";
                    result.SpeechText = "Đã xóa sản phẩm khỏi giỏ hàng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "remove"
                    });
                    break;

                case "CLEAR_CART":
                    result.Message = "Xóa toàn bộ giỏ hàng";
                    result.SpeechText = "Đã xóa toàn bộ sản phẩm trong giỏ hàng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "cart_action",
                        Target = "clear"
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Lệnh giỏ hàng không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleCheckoutAsync(VoiceIntent intent, long? customerId, Dictionary<string, object>? context)
        {
            if (!customerId.HasValue)
            {
                return CreateErrorResult("Vui lòng đăng nhập để thanh toán", requireLogin: true);
            }

            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "CHECKOUT":
                    var cartItems = _provider.GioHang.GetByIdKH(customerId.ToString());
                    if (!cartItems.Any())
                    {
                        result.Success = false;
                        result.Message = "Giỏ hàng trống";
                        result.SpeechText = "Giỏ hàng của bạn đang trống. Vui lòng thêm sản phẩm trước khi thanh toán";
                        break;
                    }

                    result.Message = "Chuyển đến trang thanh toán";
                    result.SpeechText = "Đang chuyển đến trang thanh toán";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/Cart/Checkout",
                        Method = "redirect"
                    });
                    break;

                case "SELECT_ADDRESS":
                    result.Message = "Chọn địa chỉ giao hàng";
                    result.SpeechText = "Vui lòng chọn địa chỉ giao hàng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "select_address"
                    });
                    break;

                case "SELECT_PAYMENT":
                    result.Message = "Chọn phương thức thanh toán";
                    result.SpeechText = "Vui lòng chọn phương thức thanh toán";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "select_payment"
                    });
                    break;

                case "CONFIRM_ORDER":
                    result.Message = "Xác nhận đặt hàng";
                    result.SpeechText = "Đang xác nhận đơn hàng của bạn";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_action",
                        Target = "confirm_order"
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Lệnh thanh toán không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleSupportAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "RETURN_POLICY":
                    result.Message = "Chính sách đổi trả";
                    result.SpeechText = "Chúng tôi hỗ trợ đổi trả trong vòng 30 ngày kể từ ngày mua hàng. Sản phẩm phải còn nguyên tem mác và chưa qua sử dụng";
                    result.Data = new Dictionary<string, object>
                    {
                        ["policy"] = "30_days_return",
                        ["conditions"] = new[] { "Còn nguyên tem mác", "Chưa qua sử dụng", "Có hóa đơn" }
                    };
                    break;

                case "SHIPPING_FEE":
                    result.Message = "Phí vận chuyển";
                    result.SpeechText = "Phí vận chuyển là 30,000 đồng cho đơn hàng dưới 500,000 đồng. Miễn phí vận chuyển cho đơn hàng từ 500,000 đồng trở lên";
                    result.Data = new Dictionary<string, object>
                    {
                        ["standardFee"] = 30000,
                        ["freeShippingThreshold"] = 500000
                    };
                    break;

                case "DELIVERY_TIME":
                    result.Message = "Thời gian giao hàng";
                    result.SpeechText = "Thời gian giao hàng từ 2 đến 5 ngày làm việc tùy theo khu vực. Nội thành Hà Nội và TP.HCM thường nhận hàng trong 1-2 ngày";
                    result.Data = new Dictionary<string, object>
                    {
                        ["standardDelivery"] = "2-5 days",
                        ["expressDelivery"] = "1-2 days"
                    };
                    break;

                case "CHECK_ORDER":
                    result.Message = "Kiểm tra đơn hàng";
                    result.SpeechText = "Đang chuyển đến trang theo dõi đơn hàng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "navigate",
                        Target = "/Order/History",
                        Method = "redirect"
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Câu hỏi không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleUIControlAsync(VoiceIntent intent, Dictionary<string, object>? context)
        {
            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "CLOSE":
                    result.Message = "Đóng";
                    result.SpeechText = "Đã đóng";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_control",
                        Target = "close"
                    });
                    break;

                case "ZOOM_IN":
                    result.Message = "Phóng to";
                    result.SpeechText = "Đã phóng to";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_control",
                        Target = "zoom_in"
                    });
                    break;

                case "ZOOM_OUT":
                    result.Message = "Thu nhỏ";
                    result.SpeechText = "Đã thu nhỏ";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_control",
                        Target = "zoom_out"
                    });
                    break;

                case "DARK_MODE_ON":
                    result.Message = "Bật chế độ tối";
                    result.SpeechText = "Đã bật chế độ tối";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_control",
                        Target = "dark_mode",
                        Data = new Dictionary<string, object> { ["enabled"] = true }
                    });
                    break;

                case "DARK_MODE_OFF":
                    result.Message = "Tắt chế độ tối";
                    result.SpeechText = "Đã tắt chế độ tối";
                    result.Actions.Add(new VoiceActionResult
                    {
                        Type = "ui_control",
                        Target = "dark_mode",
                        Data = new Dictionary<string, object> { ["enabled"] = false }
                    });
                    break;

                default:
                    result.Success = false;
                    result.Message = "Lệnh điều khiển không được hỗ trợ";
                    break;
            }

            return result;
        }

        private async Task<VoiceCommandResult> HandleRecommendationAsync(VoiceIntent intent, long? customerId, Dictionary<string, object>? context)
        {
            var result = new VoiceCommandResult { Success = true };

            switch (intent.Action)
            {
                case "RECOMMEND_GENDER":
                    var gender = intent.Parameters.GetValueOrDefault("gender")?.ToString();
                    result.Message = $"Gợi ý sản phẩm cho {(gender == "male" ? "nam" : "nữ")}";
                    result.SpeechText = $"Đây là những sản phẩm phù hợp cho {(gender == "male" ? "nam" : "nữ")}";
                    
                    // Get products by gender category
                    var genderProducts = _provider.HangHoa.GetAll().Take(8).ToList();
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = genderProducts,
                        ["recommendationType"] = "gender"
                    };
                    break;

                case "RECOMMEND_TRENDING":
                    result.Message = "Sản phẩm xu hướng";
                    result.SpeechText = "Đây là những sản phẩm đang hot nhất hiện nay";
                    
                    // Get trending products (random for now)
                    var trendingProducts = _provider.HangHoa.GetRandomProductsForFlashSale(8).ToList();
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = trendingProducts,
                        ["recommendationType"] = "trending"
                    };
                    break;

                case "RECOMMEND_HISTORY":
                    if (!customerId.HasValue)
                    {
                        return CreateErrorResult("Vui lòng đăng nhập để xem gợi ý dựa trên lịch sử", requireLogin: true);
                    }

                    result.Message = "Gợi ý dựa trên lịch sử";
                    result.SpeechText = "Đây là những sản phẩm phù hợp với sở thích của bạn";
                    
                    // Use Apriori algorithm for recommendations
                    var historyProducts = new List<HangHoa>();
                    var cartItems = _provider.GioHang.GetByIdKH(customerId.ToString());
                    if (cartItems.Any())
                    {
                        var firstProductId = cartItems.First().IdHangHoa;
                        var relatedIds = _aprioriService.GetRelatedProducts(firstProductId, 8);
                        foreach (var id in relatedIds)
                        {
                            var product = _provider.HangHoa.GetById(id);
                            if (product != null)
                            {
                                historyProducts.Add(product);
                            }
                        }
                    }
                    
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = historyProducts,
                        ["recommendationType"] = "history"
                    };
                    break;

                case "RECOMMEND_OUTFIT":
                    result.Message = "Gợi ý outfit";
                    result.SpeechText = "Đây là những outfit phù hợp với bạn";
                    
                    // Get outfit recommendations (using Apriori)
                    var outfitProducts = _provider.HangHoa.GetRandomProductsForFlashSale(6).ToList();
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = outfitProducts,
                        ["recommendationType"] = "outfit"
                    };
                    break;

                case "RECOMMEND_SIMILAR":
                    var currentProductId = context?.GetValueOrDefault("productId");
                    if (currentProductId == null)
                    {
                        result.Success = false;
                        result.Message = "Không xác định được sản phẩm";
                        break;
                    }

                    result.Message = "Sản phẩm tương tự";
                    result.SpeechText = "Đây là những sản phẩm tương tự";
                    
                    var productIdLong = Convert.ToInt64(currentProductId);
                    var similarIds = _aprioriService.GetRelatedProducts(productIdLong, 8);
                    var similarProducts = new List<HangHoa>();
                    foreach (var id in similarIds)
                    {
                        var product = _provider.HangHoa.GetById(id);
                        if (product != null)
                        {
                            similarProducts.Add(product);
                        }
                    }
                    
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = similarProducts,
                        ["recommendationType"] = "similar"
                    };
                    break;

                case "RECOMMEND_GENERAL":
                    result.Message = "Gợi ý sản phẩm";
                    result.SpeechText = "Đây là những sản phẩm được gợi ý cho bạn";
                    
                    var generalProducts = _provider.HangHoa.GetRandomProductsForFlashSale(8).ToList();
                    result.Data = new Dictionary<string, object>
                    {
                        ["products"] = generalProducts,
                        ["recommendationType"] = "general"
                    };
                    break;

                default:
                    result.Success = false;
                    result.Message = "Loại gợi ý không được hỗ trợ";
                    break;
            }

            return result;
        }

        #endregion

        #region Helper Methods

        private bool ContainsAny(string text, params string[] keywords)
        {
            return keywords.Any(keyword => text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        private string ExtractSearchKeyword(string command)
        {
            var stopWords = new[] { "tim", "tim kiem", "search", "cho", "toi", "xem", "mua", "san pham" };
            var words = command.Split(' ')
                .Where(w => !stopWords.Contains(w.ToLower()))
                .ToArray();
            return string.Join(" ", words).Trim();
        }

        private string ExtractColor(string command)
        {
            var colors = new Dictionary<string, string>
            {
                ["trang"] = "Trắng",
                ["white"] = "Trắng",
                ["den"] = "Đen",
                ["black"] = "Đen",
                ["do"] = "Đỏ",
                ["red"] = "Đỏ",
                ["xanh"] = "Xanh",
                ["blue"] = "Xanh",
                ["vang"] = "Vàng",
                ["yellow"] = "Vàng",
                ["hong"] = "Hồng",
                ["pink"] = "Hồng",
                ["nau"] = "Nâu",
                ["brown"] = "Nâu",
                ["xam"] = "Xám",
                ["gray"] = "Xám",
                ["tim"] = "Tím",
                ["purple"] = "Tím",
                ["cam"] = "Cam",
                ["orange"] = "Cam"
            };

            foreach (var kvp in colors)
            {
                if (command.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            return string.Empty;
        }

        private string ExtractSize(string command)
        {
            var sizes = new[] { "xs", "s", "m", "l", "xl", "xxl", "xxxl" };
            var words = command.ToLower().Split(' ');

            foreach (var size in sizes)
            {
                if (words.Contains(size))
                    return size.ToUpper();
            }

            // Check for number sizes (e.g., 38, 39, 40)
            foreach (var word in words)
            {
                if (int.TryParse(word, out int numSize) && numSize >= 28 && numSize <= 50)
                    return numSize.ToString();
            }

            return string.Empty;
        }

        private string ExtractBrand(string command)
        {
            var brands = new[] { "nike", "adidas", "puma", "zara", "h&m", "uniqlo", "gucci", "prada", "chanel" };
            var words = command.ToLower().Split(' ');

            foreach (var brand in brands)
            {
                if (words.Contains(brand))
                    return brand;
            }

            return string.Empty;
        }

        private int ExtractQuantity(string command)
        {
            var words = command.Split(' ');
            foreach (var word in words)
            {
                if (int.TryParse(word, out int quantity) && quantity > 0 && quantity <= 100)
                    return quantity;
            }
            return 1;
        }

        private void ExtractPriceRange(string command, Dictionary<string, object> parameters)
        {
            // Extract price range from command
            // Examples: "từ 100k đến 500k", "dưới 200k", "trên 1 triệu"
            
            var words = command.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Contains("k") || words[i].Contains("trieu"))
                {
                    var numStr = words[i].Replace("k", "").Replace("trieu", "").Replace(",", "").Replace(".", "");
                    if (double.TryParse(numStr, out double price))
                    {
                        var multiplier = words[i].Contains("trieu") ? 1000000 : 1000;
                        var actualPrice = price * multiplier;

                        if (i > 0 && (words[i - 1] == "tu" || words[i - 1] == "from"))
                        {
                            parameters["minPrice"] = actualPrice;
                        }
                        else if (i > 0 && (words[i - 1] == "den" || words[i - 1] == "to"))
                        {
                            parameters["maxPrice"] = actualPrice;
                        }
                        else if (i > 0 && (words[i - 1] == "duoi" || words[i - 1] == "under"))
                        {
                            parameters["maxPrice"] = actualPrice;
                        }
                        else if (i > 0 && (words[i - 1] == "tren" || words[i - 1] == "over"))
                        {
                            parameters["minPrice"] = actualPrice;
                        }
                    }
                }
            }
        }

        private VoiceCommandResult CreateErrorResult(string message, bool requireLogin = false)
        {
            return new VoiceCommandResult
            {
                Success = false,
                Message = message,
                SpeechText = message,
                Data = new Dictionary<string, object>
                {
                    ["requireLogin"] = requireLogin
                }
            };
        }

        private async Task LogVoiceCommandAsync(string command, VoiceIntent intent, long? customerId)
        {
            try
            {
                var log = new VoiceCommandLog
                {
                    IdKhachHang = customerId,
                    Command = command,
                    Intent = intent.Action,
                    Confidence = intent.Confidence,
                    Success = true,
                    CreatedDate = DateTime.Now
                };

                _provider.VoiceCommandLog.Add(log);
                
                _logger.LogInformation($"Voice Command: {command} | Intent: {intent.Action} | Customer: {customerId} | Confidence: {intent.Confidence}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging voice command");
            }
        }

        #endregion
    }

    #region DTOs and Enums

    public enum VoiceCommandCategory
    {
        Unknown,
        Navigation,
        Search,
        Filter,
        Sort,
        ProductDetail,
        Cart,
        Checkout,
        Support,
        UIControl,
        Recommendation
    }

    public class VoiceIntent
    {
        public string OriginalCommand { get; set; } = "";
        public VoiceCommandCategory Category { get; set; }
        public string Action { get; set; } = "";
        public Dictionary<string, object> Parameters { get; set; } = new();
        public double Confidence { get; set; }
    }

    public class VoiceCommandResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string SpeechText { get; set; } = "";
        public Dictionary<string, object> Data { get; set; } = new();
        public List<VoiceActionResult> Actions { get; set; } = new();
    }

    public class VoiceActionResult
    {
        public string Type { get; set; } = "";
        public string Target { get; set; } = "";
        public string Method { get; set; } = "";
        public Dictionary<string, object> Data { get; set; } = new();
    }

    #endregion
}

