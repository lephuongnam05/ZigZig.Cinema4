using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;
using ZigZig.Cinema.Models.ViewModels;
using ZigZig.Cinema.Services;
using BCrypt.Net;

namespace ZigZig.Cinema.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public AccountController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ================= 1. ĐĂNG KÝ KHÁCH HÀNG (REGISTER) =================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng");
                    return View(model);
                }

                // Kiểm tra hợp lệ ngày tháng năm
                if (!DateTime.TryParse($"{model.Year}-{model.Month:D2}-{model.Day:D2}", out _))
                {
                    ModelState.AddModelError("", "Ngày tháng năm sinh không hợp lệ!");
                    return View(model);
                }

                // Lấy RoleID cho Customer
                var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Customer");
                int roleId = customerRole != null ? customerRole.RoleId : 1;

                var user = new User
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                    PhoneNumber = model.PhoneNumber,
                    DateOfBirth = model.DateOfBirth,
                    Gender = model.Gender,
                    RoleId = roleId,
                    CreatedAt = DateTime.Now
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Lưu Session đăng nhập (đồng bộ cả UserID và UserId)
                HttpContext.Session.SetInt32("UserID", user.UserId);
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", "Customer");
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserPhone", user.PhoneNumber ?? "Chưa cập nhật");
                HttpContext.Session.SetString("UserDob", user.DateOfBirth?.ToString("dd/MM/yyyy") ?? "Chưa cập nhật");

                return RedirectToAction("Index", "Home");
            }
            return View(model);
        }

        // ================= 2. ĐĂNG NHẬP (LOGIN) =================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == model.Email);

                if (user != null && (user.PasswordHash == model.Password || BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash)))
                {
                    HttpContext.Session.SetInt32("UserID", user.UserId);
                    HttpContext.Session.SetInt32("UserId", user.UserId);
                    HttpContext.Session.SetString("UserName", user.FullName);
                    HttpContext.Session.SetString("UserRole", user.Role?.RoleName ?? "Customer");
                    HttpContext.Session.SetString("UserEmail", user.Email);
                    HttpContext.Session.SetString("UserPhone", user.PhoneNumber ?? "Chưa cập nhật");
                    HttpContext.Session.SetString("UserDob", user.DateOfBirth?.ToString("dd/MM/yyyy") ?? "Chưa cập nhật");

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        // ================= 3. ĐĂNG XUẤT (LOGOUT) =================
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // ================= 4. QUÊN MẬT KHẨU - BƯỚC 1: NHẬP EMAIL =================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (user == null)
                {
                    ModelState.AddModelError("Email", "Email này không tồn tại trong hệ thống");
                    return View(model);
                }

                string otp = new Random().Next(100000, 999999).ToString();

                HttpContext.Session.SetString("ResetOtp", otp);
                HttpContext.Session.SetString("ResetEmail", model.Email);
                HttpContext.Session.SetString("OtpExpiry", DateTime.Now.AddMinutes(5).ToString());

                string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f8f9fa;'>
                        <h2 style='color: #e50914;'>Mã Xác Nhận Đặt Lại Mật Khẩu - ZigZag Cinema</h2>
                        <p>Xin chào <b>{user.FullName}</b>,</p>
                        <p>Mã OTP để xác minh yêu cầu đặt lại mật khẩu của bạn là:</p>
                        <div style='background-color: #ffffff; padding: 15px; border-radius: 8px; text-align: center; width: 200px; font-size: 24px; font-weight: bold; color: #e50914; border: 1px solid #e50914;'>
                            {otp}
                        </div>
                        <p style='margin-top: 15px;'>Mã này có hiệu lực trong <b>5 phút</b>. Vui lòng không chia sẻ mã này cho bất kỳ ai.</p>
                    </div>";

                await _emailService.SendEmailAsync(model.Email, "Mã OTP Đặt lại mật khẩu - ZigZag Cinema", emailBody);

                return RedirectToAction("VerifyOtp");
            }
            return View(model);
        }

        // ================= 5. QUÊN MẬT KHẨU - BƯỚC 2: XÁC NHẬN OTP =================
        [HttpGet]
        public IActionResult VerifyOtp()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("ForgotPassword");
            }

            return View(new VerifyOtpViewModel { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(VerifyOtpViewModel model)
        {
            if (ModelState.IsValid)
            {
                var sessionOtp = HttpContext.Session.GetString("ResetOtp");
                var expiryStr = HttpContext.Session.GetString("OtpExpiry");

                if (string.IsNullOrEmpty(sessionOtp) || string.IsNullOrEmpty(expiryStr) || DateTime.Now > DateTime.Parse(expiryStr))
                {
                    ModelState.AddModelError("OtpCode", "Mã OTP đã hết hạn. Vui lòng yêu cầu gửi lại mã mới.");
                    return View(model);
                }

                if (model.OtpCode != sessionOtp)
                {
                    ModelState.AddModelError("OtpCode", "Mã OTP không chính xác. Vui lòng kiểm tra lại.");
                    return View(model);
                }

                HttpContext.Session.SetString("OtpVerified", "true");
                return RedirectToAction("ResetPassword");
            }
            return View(model);
        }

        // ================= 6. QUÊN MẬT KHẨU - BƯỚC 3: ĐẶT LẠI MẬT KHẨU MỚI =================
        [HttpGet]
        public IActionResult ResetPassword()
        {
            var isVerified = HttpContext.Session.GetString("OtpVerified");
            var email = HttpContext.Session.GetString("ResetEmail");

            if (isVerified != "true" || string.IsNullOrEmpty(email))
            {
                return RedirectToAction("ForgotPassword");
            }

            return View(new ResetPasswordViewModel { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (user != null)
                {
                    user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
                    await _context.SaveChangesAsync();

                    HttpContext.Session.Remove("ResetOtp");
                    HttpContext.Session.Remove("ResetEmail");
                    HttpContext.Session.Remove("OtpExpiry");
                    HttpContext.Session.Remove("OtpVerified");

                    TempData["SuccessMessage"] = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("Login");
                }
            }
            return View(model);
        }

        // ================= 7. ĐĂNG KÝ QUẢN TRỊ VIÊN (REGISTER ADMIN) =================
        [HttpGet]
        public IActionResult RegisterAdmin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAdmin(RegisterAdminViewModel model)
        {
            if (model.AdminSecretKey != "namcuto123")
            {
                ModelState.AddModelError("AdminSecretKey", "Mã xác thực Admin không chính xác!");
                return View(model);
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra hợp lệ ngày tháng năm
                if (!DateTime.TryParse($"{model.Year}-{model.Month:D2}-{model.Day:D2}", out _))
                {
                    ModelState.AddModelError("", "Ngày tháng năm sinh không hợp lệ!");
                    return View(model);
                }

                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng!");
                    return View(model);
                }

                var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Admin");
                int roleId = adminRole != null ? adminRole.RoleId : 2;

                var adminUser = new User
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                    PhoneNumber = model.PhoneNumber,
                    DateOfBirth = model.DateOfBirth,
                    Gender = model.Gender,
                    IdentityCard = model.IdentityCard,
                    Address = model.Address,
                    RoleId = roleId,
                    CreatedAt = DateTime.Now
                };

                _context.Users.Add(adminUser);
                await _context.SaveChangesAsync();

                HttpContext.Session.SetInt32("UserID", adminUser.UserId);
                HttpContext.Session.SetInt32("UserId", adminUser.UserId);
                HttpContext.Session.SetString("UserName", adminUser.FullName);
                HttpContext.Session.SetString("UserRole", "Admin");
                HttpContext.Session.SetString("UserEmail", adminUser.Email);
                HttpContext.Session.SetString("UserPhone", adminUser.PhoneNumber);
                HttpContext.Session.SetString("UserDob", adminUser.DateOfBirth?.ToString("dd/MM/yyyy") ?? "");

                return RedirectToAction("Movies", "Admin");
            }

            return View(model);
        }
    }
}