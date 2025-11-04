using K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.ViewModels;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Hubs;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

using System.Linq;
using System.Threading.Tasks;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin")]
    public class CheckMomoPayController : Controller
    {
        private K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;
        public CheckMomoPayController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }


        public async Task<IActionResult> Pending(string search, int page = 1)
        {
            int pageSize = 8;          
            var query = _context.MomoPays.Include(m => m.User).AsQueryable();            
            query = query.OrderByDescending(m => m.CreatedAt);           
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(m => m.User.UserName.Contains(search) || m.TransferContent.Contains(search));
            }          
            int totalPayments = await query.CountAsync();           
            var pendingPayments = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();         
            var paginate = new Paginate(totalPayments, page, pageSize);         
            var viewModel = new PendingPaymentsViewModel
            {
                MomoPays = pendingPayments,
                Paginate = paginate,
                SearchTerm = search
            };           
            return View(viewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePayment(int paymentId)
        {
            var payment = await _context.MomoPays.FindAsync(paymentId);

            if (payment == null)
            {
                TempData["error"] = "Thanh toán không tồn tại!";
                return RedirectToAction("Pending");
            }            
            var coinsToAdd = (int)(payment.AmountMomo / 10000 * 109);        
            var userId = payment.UserId;         
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                TempData["error"] = "Người dùng không tồn tại!";
                return RedirectToAction("Pending");
            }
            user.Coin += coinsToAdd;
            payment.IsApproved = true;
            payment.ApprovedAt = DateTime.Now;
            var notification = new NotificationModel
            {
                UserId = user.UserId,
                Title = "Nạp tiền thành công",
                Content = $"Bạn đã nạp {payment.AmountMomo:N0}vnđ và được cộng {coinsToAdd} xu vào tài khoản.",
                Link = "/lich-su-nap",
                Type = "payment",
                MomoId = payment.MomoId,
                CreatedAt = DateTime.Now
            };
            _context.Notifications.Add(notification);
            try
            {
                await _context.SaveChangesAsync();
                TempData["success"] = $"Thanh toán đã được duyệt và {coinsToAdd} coin đã được cộng cho người dùng!";

                decimal amount = payment.AmountMomo;
                string message = amount switch
                {
                    500_000 => $"<img src='/media/icons/siuu.gif'> <b>🔥 Chúc mừng {user.UserName} đã nạp 500.000 VNĐ 🎉 <img src='/media/icons/bu.gif'> <b>",
                    1_000_000 => $"<img src='/media/icons/siuu.gif'> <b>💎 Chúc mừng {user.UserName} đã nạp 1.000.000 – quá đẳng cấp! 💎💎💎 <img src='/media/icons/bu.gif'> <b>",
                    2_000_000 => $"<img src='/media/icons/siuu.gif'> <b>🚀 Chúc mừng {user.UserName} đã đẩy tài khoản lên một tầm cao với 2.000.000 VNĐ! 🚀🚀🚀 - quá chất chơi <img src='/media/icons/bu.gif'> <b>",
                    5_000_000 => $"<img src='/media/icons/siuu.gif'> <b>🌟 Chúc mừng {user.UserName} chính thức góp mặt top đại gia với 5.000.000 VNĐ! 🌟🌟🌟 - quá đỉnh cao <img src='/media/icons/bu.gif'> <b>",
                    10_000_000 => $"<img src='/media/icons/siuu.gif'> <b>👑 Chúc mừng {user.UserName} đã trở thành SIÊU CẤP ĐẠI GIA với gói nạp 10.000.000 VNĐ! 🔥🔥🔥 - siuuuu <img src='/media/icons/bu.gif'> <b>",
                    _ => null
                };

                if (message != null)
                {
                    await _hubContext.Clients.All.SendAsync("ReceiveNotification", message, "siuuuu");
                }
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Lỗi duyệt thanh toán: {ex.Message}";
            }

            return RedirectToAction("Pending");
        }

    }
}
