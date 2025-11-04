using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Migrations;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class MomoPayController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public MomoPayController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        private int? GetLoggedInUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return null;
            }
            return userId;
        }

        public IActionResult Index()
        {
            
            var userId = GetLoggedInUserId();
            if (userId == null)
            { 
                TempData["error"] = "Bạn cần đăng nhập để dùng chức năng này!";
                return RedirectToAction("Login", "Account");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitPayment(decimal amount)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                TempData["error"] = "Bạn cần đăng nhập để nạp tiền!";
                return RedirectToAction("Index");
            }
            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null)
            {
                TempData["error"] = "Không tìm thấy người dùng!";
                return RedirectToAction("Index");
            }
            var transferContentRaw = $"NAP_Xu_{user.UserName}_Dragon_{userId}";
            var encodedContent = Uri.EscapeDataString(transferContentRaw);
            var bankSlug = "mbbank";
            var accountNo = "1303200328386";
            var qrUrl = $"https://img.vietqr.io/image/{bankSlug}-{accountNo}-compact.png"
                      + $"?amount={amount}&addInfo={encodedContent}";
            var momoPay = new MomoPayModel
            {
                UserId = userId,
                AmountMomo = amount,
                TransferContent = transferContentRaw,
                CreatedAt = DateTime.Now,
                IsApproved = false
            };
            _context.MomoPays.Add(momoPay);
            _context.SaveChanges();
            ViewBag.QRUrl = qrUrl;
            ViewBag.TransferContent = transferContentRaw;
            ViewBag.Amount = amount;
            return View("Index");
        }
    }
}
