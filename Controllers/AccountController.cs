using K21CNT2_NguyenHaiDang_2110900067_DATN.Constants;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Service;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class AccountController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        private readonly IOptions<EmailSettings> _emailOptions;

        public AccountController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context, IOptions<EmailSettings> emailOptions)
        {
            _context = context;
            _emailOptions = emailOptions;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(UserRegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            bool emailExists = await _context.Users.AnyAsync(u => u.UserEmail == model.UserEmail);
            if (emailExists)
            {
                TempData["error"] = "Email đã được sử dụng.";
                return View(model);
            }

            var user = new UserModel
            {
                UserName = model.UserName,
                UserEmail = model.UserEmail,
                Password = model.Password,
                RoleId = RoleConstants.User,
                IsLocked = false,
                Coin = 0,
                Points = 1000
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["success"] = "Đăng ký thành công. Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(UserLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model); //Kiểm tra tính hợp lệ mà người dùng nhập vào form

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserEmail.ToLower() == model.Email.ToLower());

            if (user == null)
            {
                TempData["error"] = "Email hoặc mật khẩu không chính xác.";
                return View(model);
            }

            // Kiểm tra trạng thái khóa tạm thời
            if (user.IsLocked && user.LockoutEndTime.HasValue && user.LockoutEndTime.Value > DateTime.Now)
            {
                var remaining = user.LockoutEndTime.Value - DateTime.Now;
                TempData["error"] = $"Tài khoản bị khóa. Vui lòng thử lại sau {remaining.Minutes:D2}:{remaining.Seconds:D2} phút.";
                return View(model);
            }

            // Nếu tài khoản đã hết thời gian khóa, mở khóa lại
            if (user.IsLocked && user.LockoutEndTime.HasValue && user.LockoutEndTime.Value <= DateTime.Now)
            {
                user.IsLocked = false;
                user.LockoutEndTime = null;
                await _context.SaveChangesAsync();
            }

            if (user.Password != model.Password)
            {
                // Ghi nhận sai lần đầu trong TempData (hoặc Session nếu cần)
                string attemptKey = "LoginFailedAttempts_" + model.Email;
                int failedAttempts = HttpContext.Session.GetInt32(attemptKey) ?? 0;
                failedAttempts++;

                if (failedAttempts >= 3)
                {
                    user.IsLocked = true;
                    user.LockoutEndTime = DateTime.Now.AddMinutes(3);
                    HttpContext.Session.Remove(attemptKey);

                    TempData["error"] = "Tài khoản đã bị khóa trong 3 phút vì nhập sai quá nhiều.";
                }
                else
                {
                    HttpContext.Session.SetInt32(attemptKey, failedAttempts);
                    TempData["error"] = $"Email hoặc mật khẩu không đúng. ({failedAttempts}/3 lần)";
                }

                await _context.SaveChangesAsync();
                return View(model);
            }

            // Đăng nhập đúng → reset mọi thứ
            user.IsLocked = false;
            user.LockoutEndTime = null;
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("LoginFailedAttempts_" + model.Email);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Email, user.UserEmail),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Role, user.Role.RoleName),
                new Claim("UserImage", user.UserImage ?? "media/user_image/logo_dragon.jpg"),
                new Claim("CurrentFrameId", user.CurrentFrameId?.ToString() ?? "0")
            };

            var claimsIdentity = new ClaimsIdentity(claims, "UserScheme");
            await HttpContext.SignInAsync("UserScheme", new ClaimsPrincipal(claimsIdentity));

            TempData["success"] = "Đăng nhập thành công!";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserEmail == email);
            if (user == null)
            {
                TempData["error"] = "Email không tồn tại.";
                return View();
            }

            var otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("OTP_" + email, otp);
            HttpContext.Session.SetString("ResetEmail", email);
            HttpContext.Session.SetString("OTP_Time_" + email, DateTime.UtcNow.ToString("o")); 
            HttpContext.Session.SetInt32("OTP_Attempt_" + email, 0);
            var emailService = new EmailService(_emailOptions);
            await emailService.SendOtpAsync(email, otp);

            TempData["success"] = "Mã xác nhận đã được gửi đến email.";
            return RedirectToAction("ResetPassword");
        }
            
        [HttpGet]
        public IActionResult ResetPassword()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (email == null) return RedirectToAction("ForgotPassword");

            return View(new ForgotPasswordViewModel { Email = email });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var email = model.Email;
            var otpStored = HttpContext.Session.GetString("OTP_" + email);
            var createdAtStr = HttpContext.Session.GetString("OTP_Time_" + email);
            var attempts = HttpContext.Session.GetInt32("OTP_Attempt_" + email) ?? 0;

            if (otpStored == null || createdAtStr == null)
            {
                TempData["error"] = "Mã xác nhận không tồn tại hoặc đã hết hạn.";
                return RedirectToAction("ForgotPassword");
            }

            // Kiểm tra hết hạn 180 giây
            var createdAt = DateTime.Parse(createdAtStr);
            if ((DateTime.Now - createdAt).TotalSeconds > 180)
            {
                HttpContext.Session.Remove("OTP_" + email);
                HttpContext.Session.Remove("OTP_Time_" + email);
                TempData["error"] = "Mã xác nhận đã hết hạn. Vui lòng yêu cầu lại.";
                return RedirectToAction("ForgotPassword");
            }

            // Kiểm tra sai mã
            if (otpStored != model.Otp)
            {
                attempts++;
                HttpContext.Session.SetInt32("OTP_Attempt_" + email, attempts);

                if (attempts >= 5)
                {
                    var userToLock = await _context.Users.FirstOrDefaultAsync(u => u.UserEmail == email);
                    if (userToLock != null)
                    {
                        userToLock.IsLocked = true; 
                        userToLock.LockoutEndTime = DateTime.Now.AddMinutes(3);// Ghi thời gian khóa
                        await _context.SaveChangesAsync();
                    }

                    HttpContext.Session.Remove("OTP_" + email);
                    HttpContext.Session.Remove("OTP_Time_" + email);
                    HttpContext.Session.Remove("OTP_Attempt_" + email);
                    TempData["error"] = "Bạn đã nhập sai quá nhiều lần. Tài khoản bị khóa trong 3 phút.";
                    return RedirectToAction("Login");
                }

                TempData["error"] = $"Mã xác nhận không đúng. Bạn còn {5 - attempts} lần thử.";
                return View(model);
            }

            // Nếu đúng mã: đổi mật khẩu
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserEmail == email);
            if (user == null)
            {
                TempData["error"] = "Không tìm thấy người dùng.";
                return RedirectToAction("Login");
            }

            user.Password = model.NewPassword;
            await _context.SaveChangesAsync();

            // Dọn session
            HttpContext.Session.Remove("OTP_" + email);
            HttpContext.Session.Remove("OTP_Time_" + email);
            HttpContext.Session.Remove("OTP_Attempt_" + email);
            HttpContext.Session.Remove("ResetEmail");

            TempData["success"] = "Mật khẩu đã được cập nhật.";
            return RedirectToAction("Login");
        }


        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("UserScheme");
            TempData["success"] = "Đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

    }
}
