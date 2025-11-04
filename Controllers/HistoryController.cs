using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class HistoryController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public HistoryController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";
                var referer = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(referer))
                    return Redirect(referer);
                else
                    return RedirectToAction("Account", "Login");
            }

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Dữ liệu không hợp lệ.");
            }

            var historyComic = await _context.Histories
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.LastReadAt)
                .Include(h => h.Comic)
                .Include(h => h.Chapter)
                .Select(h => new LastReadViewModel
                {
                    Comic = h.Comic,
                    LatestChapter = h.Chapter,
                    ScrollY = h.ScrollY.HasValue ? h.ScrollY.Value : 0
                })
                .ToListAsync();

            if (historyComic.Any())
            {
                ViewData["ScrollY"] = historyComic.FirstOrDefault()?.ScrollY;
            }

            return View(historyComic);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteHistory(int comicId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Json(new { success = false, message = "Chưa đăng nhập." });
            }

            var history = await _context.Histories
                .FirstOrDefaultAsync(h => h.UserId == userId && h.ComicId == comicId);

            if (history != null)
            {
                _context.Histories.Remove(history);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy lịch sử đọc tương ứng." });
        }

    }
}
