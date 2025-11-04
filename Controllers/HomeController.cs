using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        private readonly DbContextOptions<K21CNT2_NguyenHaiDang_2110900067_DATNContext> _viewCtxOptions;

        public HomeController(ILogger<HomeController> logger, K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
            _logger = logger;

            var optionsBuilder = new DbContextOptionsBuilder<K21CNT2_NguyenHaiDang_2110900067_DATNContext>()
            .UseSqlServer(_context.Database.GetDbConnection().ConnectionString);
            _viewCtxOptions = optionsBuilder.Options;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var comicChapters = await _context.Comics
                .Include(c => c.Chapters) // load thêm danh sách ch??ng (load các d? li?u liên quan)
                .OrderByDescending(c => c.CreatedDate)
                .Select(c => new ComicChapterViewModel
                {
                    Comic = c,
                    LatestChapter = c.Chapters
                        .OrderByDescending(ch => ch.CreatedAt)
                        .FirstOrDefault()
                })
                .Take(18)
                .ToListAsync();

            var hotComics = await _context.Comics
                .Include(c => c.Chapters)
                .Where(c => c.Views >= 500)
                .OrderByDescending(c => c.Views)
                .Select(c => new ComicChapterViewModel
                {
                    Comic = c,
                    LatestChapter = c.Chapters
                    .OrderByDescending(ch => ch.CreatedAt)
                    .FirstOrDefault()
                    
                })
                .Take(10)
                .ToListAsync();

            ViewBag.HotComics = hotComics;

            return View(comicChapters);
        }

        
        [HttpGet]
        public async Task<IActionResult> Details(int? id, int page = 1)
        {
            // N?u không có id ???c truy?n vào ? tr? v? 404
            if (id == null) return NotFound();

            // T?ng s? l??t xem truy?n
            await IncrementViewCountAsync(id.Value);

            // Truy v?n truy?n kèm các thông tin liên quan:
            // - ComicGenres ? Genre
            // - Chapters
            // - TranslationTeam
            var comic = await _context.Comics
                .Include(c => c.ComicGenres).ThenInclude(sg => sg.Genre)
                .Include(c => c.Chapters)
                .Include(c => c.TranslationTeam)
                .FirstOrDefaultAsync(c => c.ComicId == id);

            // N?u không t?n t?i ? tr? v? 404
            if (comic == null) return NotFound();

            // S?p x?p danh sách ch??ng t? m?i nh?t ??n c? nh?t
            comic.Chapters = comic.Chapters
                .OrderByDescending(ch => ch.CreatedAt)
                .ToList();

            // Thi?t l?p phân trang cho bình lu?n cha
            const int pageSize = 5;

            // T?ng s? bình lu?n cha (ParentCommentId == null)
            int totalParentComments = await _context.Comments
                .CountAsync(c => c.ComicId == id && c.ParentCommentId == null);

            // Truy?n thông tin phân trang v? View
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalParentComments / pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.ComicId = comic.ComicId;

            // L?y danh sách bình lu?n cha + replies cho trang hi?n t?i
            var parentComments = await _context.Comments
                .AsNoTracking()
                .Where(c => c.ComicId == id && c.ParentCommentId == null)
                .Include(c => c.User)
                    .ThenInclude(u => u.CurrentFrame) // avatar ho?c khung
                .Include(c => c.Replies)
                    .ThenInclude(r => r.User)
                    .ThenInclude(u => u.CurrentFrame)
                .Include(c => c.Replies)
                    .ThenInclude(r => r.RepliedToUser)
                .OrderByDescending(c => c.CreateAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Gán danh sách bình lu?n vào truy?n
            comic.Comments = parentComments;

            // L?y danh sách c?p b?c ?? tính hi?n th? c?p ?? ng??i dùng
            var levelMappings = await _context.LevelMappings.OrderBy(lm => lm.PointsRequired).ToListAsync();

            // T?o t? ?i?n l?u tên c?p ?? theo UserId
            var userDisplayNames = new Dictionary<int, string>();

            // Gán c?p ?? ng??i dùng cho ng??i vi?t bình lu?n và tr? l?i
            foreach (var parent in parentComments)
            {
                if (parent.User != null)
                {
                    userDisplayNames[parent.User.UserId] =
                        GetLevelDisplayName(parent.User.LevelTypeId ?? 0, parent.User.Points, levelMappings);
                }

                foreach (var reply in parent.Replies)
                {
                    if (reply.User != null && !userDisplayNames.ContainsKey(reply.User.UserId))
                    {
                        userDisplayNames[reply.User.UserId] =
                            GetLevelDisplayName(reply.User.LevelTypeId ?? 0, reply.User.Points, levelMappings);
                    }
                }
            }

            // Truy?n c?p ?? ng??i dùng v? view
            ViewBag.UserDisplayNames = userDisplayNames;

            // L?y thông tin user hi?n t?i t? Claims
            string userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = null;
            if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out var parsedUser))
                userId = parsedUser;

            // Ki?m tra ng??i dùng ?ã theo dõi truy?n ch?a
            ViewBag.IsFollowed = userId.HasValue &&
                await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ComicId == id);

            // T?ng s? l??t theo dõi
            ViewBag.TotalFollows = await _context.Favorites.CountAsync(f => f.ComicId == id);

            // Ki?m tra ng??i dùng ?ã thích truy?n ch?a
            ViewBag.IsLiked = userId.HasValue &&
                await _context.Likes.AnyAsync(f => f.UserId == userId && f.ComicId == id);

            // T?ng s? l??t thích
            ViewBag.TotalLikes = await _context.Likes.CountAsync(f => f.ComicId == id);

            // Xác ??nh tr?ng thái m?i ch??ng:
            // - Ch??ng mi?n phí (IsPaid == false)
            // - Ch??ng ?ã mua
            var chapterPurchase = new Dictionary<int, bool>();
            var chapterFree = new Dictionary<int, bool>();
            foreach (var ch in comic.Chapters)
            {
                // N?u ch??ng mi?n phí
                chapterFree[ch.ChapterId] = !ch.IsPaid;

                // N?u ng??i dùng ?ã ??ng nh?p ? ki?m tra ch??ng ?ã mua ch?a
                chapterPurchase[ch.ChapterId] = userId.HasValue &&
                    await _context.PaymentHistories.AnyAsync(p =>
                        p.UserId == userId &&
                        p.ChapterId == ch.ChapterId &&
                        p.Status == "Success");
            }

            // Truy?n tr?ng thái ch??ng v? View
            ViewBag.ChapterFreeStatus = chapterFree;
            ViewBag.ChapterPurchaseStatus = chapterPurchase;

            // N?u có TempData["error"] (ví d? khi ch?a ??ng nh?p) ? hi?n th? modal ??ng nh?p
            ViewBag.ShowLoginModal = TempData["error"] != null;

            // Ki?m tra ng??i dùng ?ã b?t ??u ??c truy?n này ch?a (có history)
            ViewBag.HasStartedReading = userId.HasValue &&
                await _context.Histories.AnyAsync(h => h.UserId == userId && h.ComicId == id);

            // Tr? v? view cùng model là ??i t??ng Comic
            return View(comic);
        }

        // Hàm t?ng s? l??t xem cho m?t truy?n c? th?, ch? t?ng n?u ch?a có cookie "?ã xem"
        private async Task IncrementViewCountAsync(int comicId)
        {
            // ??t tên cookie theo ??nh d?ng "Viewed_Comic_{comicId}"
            string cookieKey = $"Viewed_Comic_{comicId}";

            // N?u cookie ?ã t?n t?i ? ng??i dùng ?ã xem truy?n này g?n ?ây ? không t?ng view
            if (Request.Cookies[cookieKey] != null) return;

            // T?o context m?i ?? thao tác riêng bi?t (dùng c?u hình khác _viewCtxOptions)
            using var viewCtx = new K21CNT2_NguyenHaiDang_2110900067_DATNContext(_viewCtxOptions);

            // T?o m?t ??i t??ng t?m ch? ch?a ComicId (không c?n truy v?n toàn b? d? li?u)
            var tmp = new ComicModel { ComicId = comicId };

            // G?n ??i t??ng vào DbContext ?? theo dõi
            viewCtx.Comics.Attach(tmp);

            // Truy v?n s? l??t xem hi?n t?i t? context chính (_context)
            var oldViews = await _context.Comics
                .Where(c => c.ComicId == comicId)
                .Select(c => c.Views)
                .FirstAsync();

            // T?ng l??t xem lên 1
            tmp.Views = oldViews + 1;

            // ?ánh d?u ch? c?p nh?t tr??ng Views
            viewCtx.Entry(tmp).Property(c => c.Views).IsModified = true;

            // L?u thay ??i vào database
            await viewCtx.SaveChangesAsync();

            // ??t cookie ?? gi?i h?n vi?c t?ng view trong 10 phút
            Response.Cookies.Append(cookieKey, "true", new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddMinutes(10), // H?t h?n sau 10 phút
                HttpOnly = true, // Không truy c?p ???c qua JavaScript
                SameSite = SameSiteMode.Lax, // Ng?n CSRF c? b?n
                Secure = true // Ch? g?i cookie qua HTTPS
            });
        }


        // Tr? v? tên c?p ?? hi?n th? c?a ng??i dùng d?a vào lo?i c?p ?? và ?i?m hi?n t?i
        private string GetLevelDisplayName(int levelTypeId, int points, List<LevelMappingModel> levelMappings)
        {
            // Tìm c?p ?? phù h?p: ?úng lo?i, ?i?m ??t yêu c?u (l?y c?p cao nh?t phù h?p)
            var lm = levelMappings
                .Where(m => m.LevelTypeId == levelTypeId && points >= m.PointsRequired)
                .LastOrDefault();

            // Tr? v? tên c?p ?? n?u có, ng??c l?i tr? chu?i r?ng
            return lm?.DisplayName ?? " ";
        }

        [HttpGet]
        public async Task<IActionResult> ByAuthor(string author)
        {
            if (string.IsNullOrWhiteSpace(author))
                return NotFound();

            var comics = await _context.Comics
            .Where(c => c.ComicAuthor == author)
            .Include(c => c.Chapters)
            .Select(c => new ComicChapterViewModel
            {
                Comic = c,
                LatestChapter = c.Chapters
                    .OrderByDescending(ch => ch.ChapterNumber)
                    .FirstOrDefault()
            })
            .ToListAsync();

            ViewBag.Author = author;
            return View("ByAuthor", comics);
        }


        [HttpPost]
        public async Task<IActionResult> Follow(int comicId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var existingFavorite = await _context.Favorites
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ComicId == comicId);

            if (existingFavorite != null)
            {
                _context.Favorites.Remove(existingFavorite);
            }
            else
            {
                _context.Favorites.Add(new FavoriteModel
                {
                    UserId = userId,
                    ComicId = comicId,
                    AddedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = comicId });
        }

        [HttpGet]
        public async Task<IActionResult> ReadFromStart(int comicId)
        {
            var firstChapter = await _context.Chapters
                .Where(ch => ch.ComicId == comicId)
                .OrderBy(ch => ch.CreatedAt)
                .FirstOrDefaultAsync();

            if (firstChapter == null)
            {
                TempData["error"] = "Truy?n hi?n ch?a có ch??ng nào.";
                return RedirectToAction("Details", "Home", new { id = comicId });
            }

            return RedirectToAction("Index", "Chapter", new { id = firstChapter.ChapterId });
        }



        [HttpGet]
        public async Task<IActionResult> ContinueReading(int comicId)
        {
            int? userId = null;

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int parsedUserId))
            {
                userId = parsedUserId;
            }

            if (userId == null)
                return Unauthorized();

            var lastRead = await _context.Histories
                .Where(h => h.UserId == userId && h.ComicId == comicId)
                .OrderByDescending(h => h.LastReadAt)
                .FirstOrDefaultAsync();

            if (lastRead != null)
            {
                return RedirectToAction("Index", "Chapter", new { id = lastRead.ChapterId, scrollY = lastRead.ScrollY  });
            }
            else
            {
                return await ReadFromStart(comicId);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Like(int comicId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var existingLike = await _context.Likes
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ComicId == comicId);

            if (existingLike != null)
            {
                _context.Likes.Remove(existingLike);
            }
            else
            {
                _context.Likes.Add(new LikeModel
                {
                    UserId = userId,
                    ComicId = comicId,
                    LikeAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = comicId });
        }

    }
}
