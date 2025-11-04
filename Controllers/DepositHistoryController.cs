using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class DepositHistoryController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public DepositHistoryController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> MyTransactions()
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
                    return RedirectToAction("Index", "Home");
                }
            }

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }

            var momoTransactions = await _context.MomoPays
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

            return View(momoTransactions);
        }

    }
}
