using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class TopUsersController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public TopUsersController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var levelMappings = _context.LevelMappings.ToList();

            
            var topUsersByPoints = _context.Users
                .Include(u => u.CurrentFrame)
                .OrderByDescending(u => u.Points)
                .Take(5)
                .ToList();

            var userDisplayNames = new Dictionary<int, string>();
            foreach (var user in topUsersByPoints)
            {
                int levelTypeId = user.LevelTypeId ?? 0;
                int points = user.Points;
                userDisplayNames[user.UserId] = GetLevelDisplayName(levelTypeId, points, levelMappings);
            }


            var topUsersBySpentCoins = _context.MomoPays
                .Where(m => m.IsApproved) // chỉ lấy giao dịch đã duyệt
                .GroupBy(m => m.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    TotalSpent = g.Sum(m => m.AmountMomo)
                })
                .OrderByDescending(g => g.TotalSpent)
                .Take(5)
                .Join(
                    _context.Users.Include(u => u.CurrentFrame),
                    momo => momo.UserId,
                    user => user.UserId,
                    (momo, user) => new
                    {
                        User = user,
                        Points = user.Points,
                        UserImage = user.UserImage,
                        FrameImage = user.CurrentFrameId != null ? user.CurrentFrame.FrameImage : null,
                        TotalSpent = momo.TotalSpent
                    }
                )
                .ToList();

            // Cập nhật hiển thị cấp độ dựa trên điểm và loại cấp độ của user
            foreach (var user in topUsersBySpentCoins)
            {
                int levelTypeId = user.User.LevelTypeId ?? 0;
                int points = user.User.Points;
                userDisplayNames[user.User.UserId] = GetLevelDisplayName(levelTypeId, points, levelMappings);
            }


            ViewBag.TopUsersByPoints = topUsersByPoints;
            ViewBag.TopUsersBySpentCoins = topUsersBySpentCoins;
            ViewBag.UserDisplayNames = userDisplayNames;

            return View();
        }
        
        private string GetLevelDisplayName(int levelTypeId, int points, List<LevelMappingModel> levelMappings)
        {
            var level = levelMappings
                .Where(lm => lm.LevelTypeId == levelTypeId && points >= lm.PointsRequired)
                .OrderByDescending(lm => lm.PointsRequired)
                .FirstOrDefault();

            return level?.DisplayName ?? "";
        }
    }
}
