using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class FrameSellController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public FrameSellController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : null;
        }

        private IActionResult RedirectBackOrLogin()
        {
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
                return Redirect(referer);

            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var frames = await _context.Frames.ToListAsync();

            var userId = GetUserIdFromClaims();
            List<int> ownedFrames = new List<int>();
            int? selectedFrameId = null;

            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                ViewBag.UserCoin = user?.Coin ?? 0;

                ownedFrames = await _context.UserFrames
                    .Where(uf => uf.UserId == userId.Value)
                    .Select(uf => uf.FrameId)
                    .ToListAsync();

                selectedFrameId = user?.CurrentFrameId;
                ViewBag.UserOwnedFrames = ownedFrames;
            }

            var sortedFrames = frames
                .OrderByDescending(f => f.FrameId == selectedFrameId)
                .ThenByDescending(f => ownedFrames.Contains(f.FrameId))
                .ThenBy(f => f.IsFree ? 0 : 1)
                .ThenBy(f => f.Coin)
                .ToList();

            return View(sortedFrames);
        }

        [HttpPost]
        public async Task<IActionResult> PurchaseFrame(int frameId)
        {
            var userId = GetUserIdFromClaims();
            if (!userId.HasValue)
            {
                TempData["error"] = "Bạn cần đăng nhập để mua khung.";
                return RedirectBackOrLogin();
            }

            var user = await _context.Users.FindAsync(userId.Value);
            var frame = await _context.Frames.FindAsync(frameId);
            if (user == null || frame == null)
            {
                TempData["error"] = "Người dùng hoặc khung không tồn tại.";
                return RedirectToAction("Index", "ProfileUser");
            }

            if (frame.IsFree)
            {
                TempData["error"] = "Khung này miễn phí, không cần mua.";
                return RedirectToAction("Index", "ProfileUser");
            }

            if (user.Coin < frame.Coin)
            {
                TempData["error"] = "Bạn không đủ coin để mua khung này.";
                return RedirectToAction("Index", "ProfileUser");
            }

            user.Coin -= frame.Coin.Value;
            _context.UserFrames.Add(new UserFrameModel { UserId = user.UserId, FrameId = frame.FrameId });

            _context.PaymentHistories.Add(new PaymentHistoryModel
            {
                UserId = user.UserId,
                FrameId = frame.FrameId,
                Amount = frame.Coin.Value,
                PaymentType = "FramePurchase",
                Status = "Success",
                Description = $"Mua khung {frame.FrameName}"
            });

            await _context.SaveChangesAsync();

            TempData["success"] = "Bạn đã mua khung thành công!";
            return RedirectToAction("Index" , "ProfileUser");
        }

        [HttpPost]
        public async Task<IActionResult> SetCurrentFrame(int frameId)
        {
            var userId = GetUserIdFromClaims();
            if (!userId.HasValue) return Unauthorized("Bạn cần đăng nhập để thay đổi khung.");

            var user = await _context.Users.FindAsync(userId.Value);
            if (user == null) return NotFound("Người dùng không tồn tại.");

            bool ownsFrame = await _context.UserFrames.AnyAsync(uf => uf.UserId == user.UserId && uf.FrameId == frameId);
            if (!ownsFrame) return BadRequest("Bạn không sở hữu khung này.");

            user.CurrentFrameId = frameId;
            await _context.SaveChangesAsync();

            await UpdateUserClaims(user);

            TempData["success"] = "Sử dụng khung thành công";
            return RedirectToAction("Index" , "ProfileUser");
        }

        [HttpPost]
        public async Task<IActionResult> ClaimFreeFrame(int frameId)
        {
            var userId = GetUserIdFromClaims();
            if (!userId.HasValue)
                return Unauthorized("Bạn cần đăng nhập để nhận khung.");

            var user = await _context.Users.FindAsync(userId.Value);
            if (user == null)
                return NotFound("Người dùng không tồn tại.");

            var frame = await _context.Frames.FindAsync(frameId);
            if (frame == null)
                return NotFound("Khung không tồn tại.");

            if (!frame.IsFree)
                return BadRequest("Khung này không phải miễn phí.");

            bool alreadyOwned = await _context.UserFrames
                .AnyAsync(uf => uf.UserId == user.UserId && uf.FrameId == frame.FrameId);

            if (alreadyOwned)
                return BadRequest("Bạn đã sở hữu khung này.");

            _context.UserFrames.Add(new UserFrameModel
            {
                UserId = user.UserId,
                FrameId = frame.FrameId
            });

            await _context.SaveChangesAsync();

            TempData["success"] = "Nhận khung miễn phí thành công!";
            return RedirectToAction("Index", "ProfileUser");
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

    }
}
