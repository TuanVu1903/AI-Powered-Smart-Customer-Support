using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using WebApp.Models;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using WebApp.Service;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace WebApp.Controllers
{
    public class Member
    {
        public string MemberId { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string GivenName { get; set; } = null!;

        public string? Surname { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class AuthController : BaseController
    {
        private readonly IWebHostEnvironment _env;
        private const int MaxLoginAttempts = 3;
        private const int LockoutDurationMinutes = 1; // Khóa tài khoản trong 1 phút

        public AuthController(IWebHostEnvironment env)
        {
            _env = env;
        }
        public PhanQuyen GetPhanQuyen(long idChucNang){
            var IDKH = Request.Cookies["CustomerId"];
            PhanQuyen PQ = Provider.PhanQuyen.GetByIdTaiKhoan(idChucNang,long.Parse(IDKH));
            return PQ;
        }
        // Trang đăng nhập
        [HttpGet("/Auth")]
        public IActionResult DangNhap()
        {
            // Kiểm tra nếu tài khoản đang bị khóa
            if (IsAccountLocked())
            {
                SetLockoutInfo();
            }
            
            // Kiểm tra nếu đã có nhiều lần đăng nhập thất bại
            if (TempData["LoginAttempts"] != null && (int)TempData["LoginAttempts"] >= MaxLoginAttempts)
            {
                // Tạo CAPTCHA mới nếu cần
                if (TempData["CaptchaImage"] == null)
                {
                    GenerateCaptcha();
                }
            }
            
            return View("Login");
        }

        // Đăng nhập
        [HttpPost("/Auth/LoginKH")]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password, string captchaCode = "")
        {
            // Kiểm tra nếu tài khoản đang bị khóa
            if (IsAccountLocked())
            {
                SetLockoutInfo();
                return View("Login");
            }

            // Kiểm tra CAPTCHA nếu cần
            if (TempData["LoginAttempts"] != null && (int)TempData["LoginAttempts"] >= MaxLoginAttempts)
            {
                if (string.IsNullOrEmpty(captchaCode) || !ValidateCaptcha(captchaCode))
                {
                    TempData["ErrorMessage"] = "Mã xác thực không chính xác";
                    GenerateCaptcha();
                    return View("Login");
                }
            }

            // Đăng nhập
            var RS = Provider.TaiKhoanKhachHang.Login(username, password);

            if (RS.statusCode == 200)
            {
                // Đăng nhập thành công, xóa đếm số lần đăng nhập thất bại
                HttpContext.Session.Remove("LoginAttempts");
                HttpContext.Session.Remove("LastFailedLoginTime");
                
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = false, // Allow JavaScript to read for voucher functionality
                    Secure = false, // Set to true only in production with HTTPS
                    SameSite = SameSiteMode.Lax, // Allow cookie to be sent with navigation
                    Expires = DateTimeOffset.UtcNow.AddDays(7), // Extend to 7 days
                    Path = "/" // Ensure cookie is available for all paths
                };

                Response.Cookies.Append("CustomerId", RS.KH.ToString(), cookieOptions);
                Response.Cookies.Append("AccountId", RS.Id.ToString(), cookieOptions);
                return Redirect("/");
            }
            else
            {
                // Đăng nhập thất bại, tăng số lần đăng nhập thất bại
                IncrementLoginAttempts(username);
                
                if (IsAccountLocked())
                {
                    SetLockoutInfo();
                }
                else if (TempData["LoginAttempts"] != null && (int)TempData["LoginAttempts"] >= MaxLoginAttempts)
                {
                    GenerateCaptcha();
                }

                ViewBag.ErrorMessage = RS.statusCode == 404 ? "Username không tồn tại" : "Mật khẩu không chính xác";
                return View("Login");
            }
        }

        // Cập nhật tài khoản và avatar
        [HttpGet("/Auth/Update")]
        public IActionResult Update()
        {
            var userId = GetUserIdFromCookie();
            var user = Provider.TaiKhoanKhachHang.GetById(userId);
            return View(user);
        }

        [HttpPost("/Auth/Update")]
        [ValidateAntiForgeryToken]
        public IActionResult Update(TaiKhoanKhachHang model, IFormFile avatar)
        {
            if (avatar != null)
            {
                var filePath = Path.Combine(_env.WebRootPath, "img/", avatar.FileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    avatar.CopyTo(stream);
                }

                model.Avatar = "/avatar/" + avatar.FileName;
            }

            Provider.TaiKhoanKhachHang.Update(model);
            return RedirectToAction("Profile");
        }
        [HttpPost("/Auth/Register")]
        [ValidateAntiForgeryToken]
        public IActionResult Register(TaiKhoanKhachHang model, IFormFile avatar){
            if (avatar != null)
            {
                var filePath = Path.Combine(_env.WebRootPath, "img/", avatar.FileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    avatar.CopyTo(stream);
                }

                model.Avatar = "/avatar/" + avatar.FileName;
            }
            else
            {
                model.Avatar = "default-avatar.png";
            }
            model.Avatar = avatar.FileName;
            Provider.TaiKhoanKhachHang.Add(model);
            return RedirectToAction("DangNhap");
        }
        // Đổi mật khẩu
        [HttpGet("/Auth/ChangePassword")]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost("/Auth/ChangePassword")]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(string oldPassword, string newPassword)
        {
            var userId = GetUserIdFromCookie();
            var user = Provider.TaiKhoanKhachHang.GetById(userId);

            if (user.MatKhau != oldPassword)
            {
                ViewBag.ErrorMessage = "Mật khẩu cũ không chính xác";
                return View();
            }

            user.MatKhau = newPassword;
            Provider.TaiKhoanKhachHang.Update(user);
            ViewBag.SuccessMessage = "Mật khẩu đã được cập nhật thành công";
            return View();
        }

        // Quên mật khẩu
        [HttpGet("/Auth/ForgotPassword")]
        public IActionResult ForgotPassword()
        {
            return View();
        }
        
        [HttpPost("/Auth/ForgotPassword")]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(string email)
        {
            // Kiểm tra email tồn tại
            var user = Provider.TaiKhoanKhachHang.GetByEmail(email);
            if (user == null)
            {
                ViewBag.ErrorMessage = "Email không tồn tại trong hệ thống";
                return View();
            }
            
            // Tạo mã xác nhận và gửi email
            string resetToken = GenerateResetToken();
            // TODO: Lưu token vào database và gửi email
            
            ViewBag.SuccessMessage = "Vui lòng kiểm tra email của bạn để đặt lại mật khẩu";
            return View();
        }

        // Logout
        [HttpGet("/Auth/Logout")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("CustomerId");
            return RedirectToAction("DangNhap", "Auth");
        }

        // Làm mới CAPTCHA
        [HttpGet("/Auth/RefreshCaptcha")]
        public IActionResult RefreshCaptcha()
        {
            GenerateCaptcha();
            // Đảm bảo TempData được giữ cho request tiếp theo
            TempData.Keep("CaptchaImage");
            return Content(TempData["CaptchaImage"].ToString(), "text/html");
        }
        
        // Đăng nhập bằng tài khoản khác
        [HttpGet("/Auth/ResetLoginForm")]
        public IActionResult ResetLoginForm()
        {
            // Xóa thông tin khóa tài khoản cũ nhưng giữ lại số lần đăng nhập thất bại
            // để vẫn hiển thị CAPTCHA nếu cần
            string lockedUsername = "";
            
            if (TempData["LockedUsername"] != null)
            {
                lockedUsername = TempData["LockedUsername"].ToString();
            }
            
            // Xóa thông tin tài khoản bị khóa
            TempData.Remove("LockoutTime");
            TempData.Remove("LockedUsername");
            
            // Trả về view đăng nhập
            ViewBag.ResetMessage = $"Bạn có thể đăng nhập bằng tài khoản khác. Tài khoản '{lockedUsername}' vẫn bị khóa tạm thời.";
            return View("Login");
        }

        // Lấy ID người dùng từ cookie
        private long GetUserIdFromCookie()
        {
            var customerId = Request.Cookies["CustomerId"];
            return string.IsNullOrEmpty(customerId) ? 0 : long.Parse(customerId);
        }
        public IActionResult GoogleLogin()
        {
            string? url = Url.Action("googleresponse" , "auth" , null, protocol: Request.Scheme);
            if (string.IsNullOrEmpty(url))
            {
                return Redirect("/auth/login");
            }
            AuthenticationProperties properties = new AuthenticationProperties
            {
                RedirectUri = url
            };
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
            
        }
        public async Task<IActionResult> GoogleResponse()
        {
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (result?.Principal == null)
            {
                // Handle the case where authentication failed
                return Redirect("/auth/login");
            }

            var claims = result.Principal.Claims;

            var member = new Member
            {
                MemberId = claims.FirstOrDefault(static p => p.Type == ClaimTypes.NameIdentifier)?.Value ?? "default-id",
                Name = claims.FirstOrDefault(static p => p.Type == ClaimTypes.Name)?.Value ?? "Unknown",
                GivenName = claims.FirstOrDefault(static p => p.Type == ClaimTypes.GivenName)?.Value ?? "",
                Surname = claims.FirstOrDefault(static p => p.Type == ClaimTypes.Surname)?.Value ?? "",
                Email = claims.FirstOrDefault(static p => p.Type == ClaimTypes.Email)?.Value ?? "",
                Password = Helper.Hash("123")
            };

            // Ensure the Member object has valid data
            if (string.IsNullOrEmpty(member.Email))
            {
                return Redirect("/auth/login");
            }

            // Proceed with adding the user
            KhachHang kh = new KhachHang
            {
              
                TenKhachHang = $"{member.Surname} {member.GivenName} {member.Name}"
            };
            Provider.KhachHang.Add(kh);

            TaiKhoanKhachHang us = new TaiKhoanKhachHang
            {
                TaiKhoan = member.Email,
                MatKhau = member.Password,
                IdKhachHang = "1"
            };
            Provider.TaiKhoanKhachHang.Add(us);

            return Redirect("/");
        }
        
        // ===== Phương thức hỗ trợ chống brute force =====
        
        // Tăng số lần đăng nhập thất bại
        private void IncrementLoginAttempts(string username)
        {
            int attempts = 0;
            if (HttpContext.Session.GetInt32("LoginAttempts") != null)
            {
                attempts = HttpContext.Session.GetInt32("LoginAttempts").Value;
            }
            
            attempts++;
            HttpContext.Session.SetInt32("LoginAttempts", attempts);
            HttpContext.Session.SetString("LastFailedUsername", username);
            HttpContext.Session.SetString("LastFailedLoginTime", DateTime.UtcNow.ToString("o"));
            
            TempData["LoginAttempts"] = attempts;
        }
        
        // Kiểm tra xem tài khoản có bị khóa tạm thời không
        private bool IsAccountLocked()
        {
            if (HttpContext.Session.GetString("LastFailedLoginTime") == null || 
                HttpContext.Session.GetInt32("LoginAttempts") == null)
            {
                return false;
            }
            
            int attempts = HttpContext.Session.GetInt32("LoginAttempts").Value;
            if (attempts < MaxLoginAttempts)
            {
                return false;
            }
            
            DateTime lastFailedTime = DateTime.Parse(HttpContext.Session.GetString("LastFailedLoginTime"));
            TimeSpan timeSinceLastFailure = DateTime.UtcNow - lastFailedTime;
            
            return timeSinceLastFailure.TotalMinutes < LockoutDurationMinutes;
        }
        
        // Đặt thông tin khóa tài khoản để hiển thị cho người dùng
        private void SetLockoutInfo()
        {
            // Chỉ cần đặt TempData để hiển thị thông báo khóa tài khoản
            TempData["LockoutTime"] = DateTime.UtcNow.AddMinutes(LockoutDurationMinutes).ToString("o");
            
            // Lưu thông tin tài khoản bị khóa để có thể đăng nhập bằng tài khoản khác
            if (HttpContext.Session.GetString("LastFailedUsername") != null)
            {
                TempData["LockedUsername"] = HttpContext.Session.GetString("LastFailedUsername");
            }
        }
        
        // Tạo CAPTCHA
        private void GenerateCaptcha()
        {
            string captchaCode = GenerateRandomCode(6);
            HttpContext.Session.SetString("CaptchaCode", captchaCode);
            
            using (var bitmap = new Bitmap(180, 60))
            using (var g = Graphics.FromImage(bitmap))
            using (var memoryStream = new MemoryStream())
            {
                // Tạo hình ảnh CAPTCHA với nền và chữ rõ hơn
                g.Clear(Color.White);
                
                // Vẽ hình nền nhiễu nhẹ
                Random random = new Random();
                for (int i = 0; i < 30; i++)
                {
                    int x = random.Next(bitmap.Width);
                    int y = random.Next(bitmap.Height);
                    bitmap.SetPixel(x, y, Color.FromArgb(random.Next(0, 100), random.Next(0, 100), random.Next(0, 100)));
                }
                
                // Vẽ text với font to hơn và thêm khoảng cách giữa các ký tự
                using (var font = new Font("Arial", 20, FontStyle.Bold))
                {
                    // Vẽ từng ký tự với màu khác nhau để tăng độ rõ ràng
                    float posX = 10;
                    foreach (char c in captchaCode)
                    {
                        Color textColor = Color.FromArgb(
                            random.Next(0, 100), 
                            random.Next(0, 100), 
                            random.Next(100, 255));
                        
                        g.DrawString(
                            c.ToString(), 
                            font, 
                            new SolidBrush(textColor), 
                            posX, 
                            random.Next(5, 15)); // Độ cao ngẫu nhiên để tạo sự méo mó
                        
                        posX += random.Next(20, 25); // Khoảng cách giữa các ký tự
                    }
                }
                
                // Thêm một số đường kẻ nhiễu nhẹ
                for (int i = 0; i < 10; i++)
                {
                    int x1 = random.Next(bitmap.Width);
                    int y1 = random.Next(bitmap.Height);
                    int x2 = random.Next(bitmap.Width);
                    int y2 = random.Next(bitmap.Height);
                    g.DrawLine(new Pen(Color.FromArgb(random.Next(100, 255), random.Next(100, 255), random.Next(100, 255)), 1), x1, y1, x2, y2);
                }
                
                // Chuyển thành chuỗi Base64
                bitmap.Save(memoryStream, ImageFormat.Png);
                string base64String = Convert.ToBase64String(memoryStream.ToArray());
                TempData["CaptchaImage"] = $"<img src='data:image/png;base64,{base64String}' alt='CAPTCHA' style='width:100%; height:auto;' />";
            }
        }
        
        // Xác thực CAPTCHA
        private bool ValidateCaptcha(string userInput)
        {
            if (HttpContext.Session.GetString("CaptchaCode") == null)
            {
                return false;
            }
            
            string storedCaptcha = HttpContext.Session.GetString("CaptchaCode");
            return userInput.Equals(storedCaptcha, StringComparison.OrdinalIgnoreCase);
        }
        
        // Tạo mã ngẫu nhiên
        private string GenerateRandomCode(int length)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var random = new Random();
            var result = new StringBuilder(length);
            
            for (int i = 0; i < length; i++)
            {
                result.Append(chars[random.Next(chars.Length)]);
            }
            
            return result.ToString();
        }
        
        // Tạo token đặt lại mật khẩu
        private string GenerateResetToken()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}