using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin")]
    public class DashboardController : Controller
    {
        private K21CNT2_NguyenHaiDang_2110900067_DATNContext  _context;
        public DashboardController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        public async Task<ActionResult> Index()
        {
            
            int totalComics = await _context.Comics.CountAsync();
            int totalChapters = await _context.Chapters.CountAsync();
            int totalViews = await _context.Comics.SumAsync(c => c.Views);

            ViewData["TotalComics"] = totalComics;
            ViewData["TotalChapters"] = totalChapters;
            ViewData["TotalViews"] = totalViews;


            decimal totalMomoSpending = await _context.MomoPays
                .Where(m => m.IsApproved)
                .SumAsync(m => (decimal?)m.AmountMomo) ?? 0m;

            int totalXu = (int)(totalMomoSpending / 92);

            
            string formattedAmount = totalMomoSpending.ToString("N0", new CultureInfo("vi-VN"));

           
            ViewData["TotalMomoAmountFormatted"] = formattedAmount;
            ViewData["TotalMomoXu"] = totalXu.ToString("N0", new CultureInfo("vi-VN"));



            int totalChapterPurchases = await _context.PaymentHistories
                .Where(p => p.Status == "Success" && p.ChapterId.HasValue)
                .CountAsync();
            ViewData["TotalChapterPurchases"] = totalChapterPurchases;


            int totalFramePurchases = await _context.PaymentHistories
                .Where(p => p.Status == "Success" && p.FrameId.HasValue)
                .CountAsync();
            ViewData["TotalFramePurchases"] = totalFramePurchases;

            var since = DateTime.UtcNow.AddHours(-24);
            ViewData["NewUsers"] = await _context.Users
                .Where(u => u.CreatedAt >= since)
                .CountAsync();

            DateTime today = DateTime.Today;
            int delta = today.DayOfWeek == DayOfWeek.Sunday
                        ? -6
                        : DayOfWeek.Monday - today.DayOfWeek;
            DateTime weekStart = today.AddDays(delta);

            var spendingRaw = await _context.PaymentHistories
                .Where(p => p.Status == "Success"
                            && p.PaymentDate >= weekStart
                            && p.PaymentDate < weekStart.AddDays(7))
                .ToListAsync();

            var spendingInWeek = spendingRaw
                .GroupBy(p => p.PaymentDate.DayOfWeek)
                .Select(g => new
                {
                    DayOfWeek = g.Key,
                    TotalAmount = g.Sum(p => p.Amount)
                })
                .ToList();

            var weekData = Enumerable.Range(1, 7).Select(i =>
            {
                var day = (DayOfWeek)(i % 7);
                return new
                {
                    Name = GetVietnameseDayName(day),
                    Total = spendingInWeek
                                .FirstOrDefault(d => d.DayOfWeek == day)?
                                .TotalAmount ?? 0
                };
            }).ToList();

            var recentMomoPayments = await _context.MomoPays
                .Where(m => m.IsApproved)
                .OrderByDescending(m => m.ApprovedAt)
                .Take(3)
                .Include(m => m.User) 
                .ToListAsync();


            var momoIncomeRaw = await _context.MomoPays
                .Where(p => p.IsApproved && p.ApprovedAt >= weekStart && p.ApprovedAt < weekStart.AddDays(7))
                .ToListAsync();

            decimal pointRate = 109m / 10000m;

            var momoIncomeInWeek = momoIncomeRaw
                .GroupBy(p => p.ApprovedAt.DayOfWeek)
                .Select(g => new
                {
                    DayOfWeek = g.Key,
                    TotalAmount = g.Sum(p => p.AmountMomo) * pointRate
                })
                .ToList();

            var momoIncomeData = Enumerable.Range(1, 7).Select(i =>
            {
                var day = (DayOfWeek)(i % 7);
                return new
                {
                    Name = GetVietnameseDayName(day),
                    Total = momoIncomeInWeek.FirstOrDefault(d => d.DayOfWeek == day)?.TotalAmount ?? 0
                };
            }).ToList();

            ViewData["WeeklyMomoIncome"] = momoIncomeData;


            ViewData["RecentMomoPayments"] = recentMomoPayments;

            ViewData["WeeklySpending"] = weekData;

            return View();
        }

        private string GetVietnameseDayName(DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Monday => "Thứ 2",
                DayOfWeek.Tuesday => "Thứ 3",
                DayOfWeek.Wednesday => "Thứ 4",
                DayOfWeek.Thursday => "Thứ 5",
                DayOfWeek.Friday => "Thứ 6",
                DayOfWeek.Saturday => "Thứ 7",
                DayOfWeek.Sunday => "CN",
                _ => "Không xác định"
            };
        }



    }
}
