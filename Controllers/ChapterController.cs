using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{

    public class ChapterController : Controller
    {
        private readonly ILogger<ChapterController> _logger;
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public ChapterController(ILogger<ChapterController> logger, K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _logger = logger;
            _context = context;
        }

        // Action hiển thị nội dung một chương truyện
        public IActionResult Index(int id)
        {
            // Truy vấn chương theo ID, kèm theo thông tin truyện và ảnh chương
            var chapters = _context.Chapters
                .Include(c => c.Comic)
                .Include(c => c.ChapterImages)
                .FirstOrDefault(c => c.ChapterId == id);

            // Nếu không tìm thấy chương, trả về 404
            if (chapters == null)
            {
                return NotFound();
            }

            // Kiểm tra chương có yêu cầu thanh toán hay không
            bool requirePayment = chapters.IsPaid;

            // Nếu chương có phí mà chưa đặt giá, gán mặc định 20 coin
            if (requirePayment && chapters.Coin == 0)
            {
                chapters.Coin = 20;
            }

            // Biến kiểm tra người dùng đã mua chương này chưa
            bool hasPurchased = false;

            // Lấy ID người dùng hiện tại từ Claim
            int? userId = null;
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int parsedUserId))
            {
                userId = parsedUserId;
            }

            // Nếu chương yêu cầu thanh toán và người dùng đã đăng nhập
            if (requirePayment && userId.HasValue)
            {
                // Kiểm tra trong bảng PaymentHistories xem người dùng đã mua chương chưa
                hasPurchased = _context.PaymentHistories
                    .Any(p => p.UserId == userId.Value && p.ChapterId == id && p.Status == "Success");
            }

            // Nếu người dùng đã đăng nhập và có ComicId
            if (userId.HasValue && chapters.ComicId.HasValue)
            {
                // Tìm lịch sử đọc truyện của người dùng này
                var existingHistory = _context.Histories
                    .FirstOrDefault(h => h.UserId == userId.Value && h.ComicId == chapters.ComicId);

                if (existingHistory != null)
                {
                    // Tìm chương có số thứ tự lớn nhất (mới nhất)
                    var maxChapter = _context.Chapters
                        .Where(c => c.ComicId == chapters.ComicId)
                        .OrderByDescending(c => c.ChapterNumber)
                        .FirstOrDefault();

                    // Nếu người dùng đang đọc chương cuối cùng trở đi, cập nhật ChapterId trong lịch sử
                    if (maxChapter != null && chapters.ChapterNumber >= maxChapter.ChapterNumber)
                    {
                        existingHistory.ChapterId = id;
                    }

                    // Cập nhật thời gian đọc gần nhất
                    existingHistory.LastReadAt = DateTime.Now;
                }
                else
                {
                    // Nếu chưa có lịch sử đọc, tạo mới
                    _context.Histories.Add(new HistoryModel
                    {
                        UserId = userId.Value,
                        ComicId = chapters.ComicId.Value,
                        ChapterId = id,
                        LastReadAt = DateTime.Now
                    });
                }

                // Kiểm tra truyện này có được người dùng theo dõi không
                ViewBag.IsFollowed = _context.Favorites
                    .Any(f => f.UserId == userId.Value && f.ComicId == chapters.ComicId.Value);

                // Lưu thay đổi vào cơ sở dữ liệu
                _context.SaveChanges();

                // Nếu đã có lịch sử → lưu scrollY (vị trí cuộn trang trước đó nếu có)
                var scrollPosition = existingHistory?.ScrollY ?? 0;
                ViewBag.ScrollY = scrollPosition;
            }
            else
            {
                // Nếu chưa đăng nhập → không có theo dõi
                ViewBag.IsFollowed = false;
            }

            // Nếu chương yêu cầu thanh toán mà chưa mua → View sẽ xử lý yêu cầu thanh toán
            ViewBag.RequirePayment = requirePayment && !hasPurchased;

            // Lấy danh sách toàn bộ chương trong cùng bộ truyện
            List<ChapterModel> chapterList = _context.Chapters
                .Where(c => c.ComicId == chapters.ComicId)
                .OrderBy(c => c.ChapterNumber)
                .ToList();

            // Gửi danh sách chương về View
            ViewBag.Chapters = chapterList;

            // Lấy chương trước và chương sau để hiển thị điều hướng
            ViewBag.PreviousChapter = chapterList.LastOrDefault(c => c.ChapterNumber < chapters.ChapterNumber);
            ViewBag.NextChapter = chapterList.FirstOrDefault(c => c.ChapterNumber > chapters.ChapterNumber);

            // Nếu không yêu cầu thanh toán (đã mua hoặc miễn phí), xử lý ảnh chương
            if (!ViewBag.RequirePayment)
            {
                List<string> imageUrls = new List<string>();

                // Duyệt qua từng bản ghi ảnh của chương
                foreach (var image in chapters.ChapterImages)
                {
                    if (!string.IsNullOrEmpty(image.ImageUrls))
                    {
                        // Chuyển chuỗi JSON về danh sách URL ảnh
                        var images = JsonSerializer.Deserialize<List<string>>(image.ImageUrls);
                        if (images != null)
                        {
                            imageUrls.AddRange(images);
                        }
                    }

                    // Gửi danh sách ảnh sang View
                    ViewBag.ImageUrls = imageUrls;
                }
            }
            else
            {
                // Nếu chưa thanh toán thì không gửi ảnh
                ViewBag.ImageUrls = new List<string>();
            }

            // Trả về View, truyền đối tượng chapter để hiển thị
            return View(chapters);
        }


        [HttpPost]
        public IActionResult IncreasePoints()
        {
            int? userId = null;

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var parsedUserId))
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập để nhận điểm." });
            }
            userId = parsedUserId;

            var user = _context.Users.Find(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Người dùng không tồn tại." });
            }

            user.Points += 30;
            _context.SaveChanges();

            return Json(new { success = true, message = "Bạn đã nhận được 30 điểm!" });
        }

        [HttpPost]
        public IActionResult PurchaseChapter(int id)
        {
            
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";
                return RedirectToAction("Index", new { id });
            }

           
            var chapter = _context.Chapters.Find(id);
            if (chapter == null)
            {
                TempData["error"] = "Chương không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            
            var user = _context.Users.Find(userId);
            if (user == null || user.Coin < chapter.Coin.GetValueOrDefault())
            {
                TempData["error"] = "Bạn không đủ Coin để mua chương này!";
                return RedirectToAction("Index", new { id });
            }

            var hasPurchased = _context.PaymentHistories
                .Any(p => p.UserId == userId && p.ChapterId == id && p.Status == "Success");

            if (hasPurchased)
            {
                TempData["success"] = "Bạn đã mua chương này rồi!";
                return RedirectToAction("Index", new { id });
            }

            var coinAmount = chapter.Coin.Value;
            user.Coin -= coinAmount;

            var comic = _context.Comics.Find(chapter.ComicId);
            int? teamId = null;

            if (comic != null && comic.TeamId.HasValue)
            {
                teamId = comic.TeamId;

                var team = _context.TranslationTeams.Find(teamId);
                if (team != null)
                {
                    team.TotalEarnings += coinAmount;
                }
            }

    
            _context.PaymentHistories.Add(new PaymentHistoryModel
            {
                UserId = userId,
                ChapterId = chapter.ChapterId,
                Amount = coinAmount,
                PaymentType = "ChapterUnlock",
                Status = "Success",
                PaymentDate = DateTime.UtcNow,
                Description = $"Mở khóa chương {chapter.ChapterNumber}",
                TeamId = teamId
            });

            _context.SaveChanges();

            TempData["success"] = "Mua chương thành công!";
            return RedirectToAction("Index", new { id });
        }

        [HttpPost]
        public IActionResult SaveScrollPosition(int chapterId, int scrollY)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                var history = _context.Histories
                    .FirstOrDefault(h => h.UserId == userId && h.ChapterId == chapterId);

                if (history != null)
                {
                    history.ScrollY = scrollY;
                }
                else
                {
                    _context.Histories.Add(new HistoryModel
                    {
                        UserId = userId,
                        ChapterId = chapterId,
                        ScrollY = scrollY,
                        LastReadAt = DateTime.Now
                    });
                }

                _context.SaveChanges();
            }
            return Ok();
        }


    }
}
