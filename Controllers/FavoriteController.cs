using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class FavoriteController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public FavoriteController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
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

            var favoriteComics = await _context.Favorites
                .Where(f => f.UserId == userId)
                .Include(f => f.Comic)
                    .ThenInclude(c => c.Chapters)
                .Select(f => new ComicChapterViewModel
                {
                    Comic = f.Comic,
                    LatestChapter = f.Comic.Chapters
                        .OrderByDescending(ch => ch.ChapterNumber)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return View(favoriteComics);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteFavorite(int comicId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Json(new { success = false, message = "Chưa đăng nhập." });
            }

            var favorite = await _context.Favorites
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ComicId == comicId);

            if (favorite != null)
            {
                _context.Favorites.Remove(favorite);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy truyện trong danh sách yêu thích." });
        }



    }
}
