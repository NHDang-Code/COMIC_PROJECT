using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class ProfileUserController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public ProfileUserController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;


            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";

                var referer = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(referer))
                {
                    return Redirect(referer);
                }
                else
                {
                    return RedirectToAction("Account", "Login");
                }
            }


            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }


            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.LevelType)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return NotFound();


            var levelMappings = await _context.LevelMappings
                .Where(lm => lm.LevelTypeId == user.LevelTypeId)
                .OrderBy(lm => lm.PointsRequired)
                .ToListAsync();


            var userLevelMapping = levelMappings
                .Where(lm => lm.PointsRequired <= user.Points)
                .OrderByDescending(lm => lm.PointsRequired)
                .FirstOrDefault();

            string displayName = userLevelMapping?.DisplayName ?? "Chưa xác định";


            var nextLevelMapping = levelMappings
                .Where(lm => lm.PointsRequired > user.Points)
                .OrderBy(lm => lm.PointsRequired)
                .FirstOrDefault();

            string nextLevelDisplayName = nextLevelMapping?.DisplayName ?? "Tối đa";


            double progressPercentage = 100;

            if (nextLevelMapping != null)
            {
                int currentLevelPoints = userLevelMapping?.PointsRequired ?? 0;
                int nextLevelPoints = nextLevelMapping.PointsRequired;


                if (nextLevelPoints > currentLevelPoints)
                {

                    progressPercentage = ((user.Points - currentLevelPoints) / (double)(nextLevelPoints - currentLevelPoints)) * 100;
                    progressPercentage = Math.Clamp(progressPercentage, 0, 100);
                }
                else
                {

                    progressPercentage = 100;
                }
            }

            string frameImage = null;

            var userFrame = await _context.UserFrames
                .FirstOrDefaultAsync(uf => uf.UserId == user.UserId && uf.FrameId == user.CurrentFrameId);

            if (userFrame != null)
            {
                var frame = await _context.Frames.FirstOrDefaultAsync(f => f.FrameId == userFrame.FrameId);
                if (frame != null && !string.IsNullOrEmpty(frame.FrameImage))
                {
                    frameImage = $"{frame.FrameImage}";
                }
            }

            var allFrames = await _context.Frames.ToListAsync();
            var ownedFrameIds = await _context.UserFrames
                .Where(uf => uf.UserId == user.UserId)
                .Select(uf => uf.FrameId)
                .ToListAsync();

            var sortedFrames = allFrames
                .OrderByDescending(f => f.FrameId == user.CurrentFrameId) 
                .ThenByDescending(f => ownedFrameIds.Contains(f.FrameId))
                .ThenBy(f => f.IsFree ? 0 : 1)                             
                .ThenBy(f => f.Coin)                                      
                .ToList();

            ViewBag.UserDisplayName = displayName;
            ViewBag.NextLevelDisplayName = nextLevelDisplayName;
            ViewBag.ProgressPercentage = progressPercentage.ToString("0.##", CultureInfo.InvariantCulture);
            ViewBag.FrameImage = frameImage;
            ViewBag.UserPoints = user.Points;
            ViewBag.LevelTypes = await _context.LevelTypes.ToListAsync();

            ViewBag.UserOwnedFrames = ownedFrameIds;
            ViewBag.UserCoin = user.Coin;
            ViewBag.AllFrames = sortedFrames;

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";

                var referer = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(referer))
                {
                    return Redirect(referer);
                }
                else
                {
                    return RedirectToAction("Account", "Login");
                }
            }

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }

            var user = await _context.Users.FindAsync(userId);

            if (user == null) return NotFound();

            var form = HttpContext.Request.Form;

            if (form.ContainsKey("UserName") && !string.IsNullOrWhiteSpace(form["UserName"]))
            {
                user.UserName = form["UserName"];
            }

            if (form.ContainsKey("LevelTypeId") && int.TryParse(form["LevelTypeId"], out int levelTypeId))
            {
                user.LevelTypeId = levelTypeId;
            }


            var files = HttpContext.Request.Form.Files;
            var userImageFile = files.FirstOrDefault(f => f.Name == "UserImage");
            if (userImageFile != null && userImageFile.Length > 0)
            {
                var userImageFileName = Guid.NewGuid().ToString() + Path.GetExtension(userImageFile.FileName);
                var userImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "media", "user_image", userImageFileName);

                using (var stream = new FileStream(userImagePath, FileMode.Create))
                {
                    await userImageFile.CopyToAsync(stream);
                    user.UserImage = "media/user_image/" + userImageFileName;
                }
            }


            var coverUserImageFile = files.FirstOrDefault(f => f.Name == "CoverUserImage");
            if (coverUserImageFile != null && coverUserImageFile.Length > 0)
            {
                var coverUserImageFileName = Guid.NewGuid().ToString() + Path.GetExtension(coverUserImageFile.FileName);
                var coverUserImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "media", "cover_image", coverUserImageFileName);

                using (var stream = new FileStream(coverUserImagePath, FileMode.Create))
                {
                    await coverUserImageFile.CopyToAsync(stream);
                    user.CoverUserImage = "media/cover_image/" + coverUserImageFileName;
                }
            }

            _context.Update(user);
            await UpdateUserClaims(user);
            await _context.SaveChangesAsync();

            TempData["success"] = "Cập nhật thông tin cá nhân thành công!";
            return RedirectToAction(nameof(Index));
        }

        private async Task UpdateUserClaims(UserModel user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Email, user.UserEmail),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Role, user.Role?.RoleName ?? "User"),
                new Claim("UserImage", user.UserImage ?? "media/user_image/logo_dragon.jpg"),
                new Claim("CurrentFrameId", user.CurrentFrameId?.ToString() ?? "0")
            };

            var identity = new ClaimsIdentity(claims, "UserScheme");

            await HttpContext.SignInAsync("UserScheme", new ClaimsPrincipal(identity));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";
                var referer = Request.Headers["Referer"].ToString();
                return !string.IsNullOrEmpty(referer)
                    ? Redirect(referer)
                    : RedirectToAction("Login", "Account");
            }

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }


        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";
                var referer = Request.Headers["Referer"].ToString();
                return !string.IsNullOrEmpty(referer)
                    ? Redirect(referer)
                    : RedirectToAction("Login", "Account");
            }

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null)
            {
                return NotFound();
            }


            if (user.Password != currentPassword)
            {
                TempData["error"] = "Mật khẩu hiện tại không chính xác!";
                return View(user);
            }


            if (newPassword != confirmPassword)
            {
                TempData["error"] = "Mật khẩu mới và xác nhận không khớp!";
                return View(user);
            }

            if (newPassword.Length < 6)
            {
                TempData["error"] = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                return View(user);
            }


            user.Password = newPassword;
            _context.SaveChanges();

            TempData["success"] = "Mật khẩu đã được thay đổi thành công!";
            return RedirectToAction("Index", "ProfileUser");
        }
    }
}
