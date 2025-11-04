using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Service;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using System.Security.Claims;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class MoMoController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;
        private readonly IHttpClientFactory _httpClientFactory;

        public MoMoController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreatePayment(decimal amount)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var orderId = Guid.NewGuid().ToString();
            var requestId = Guid.NewGuid().ToString();

            var client = _httpClientFactory.CreateClient();
            var payUrl = await MomoService.CreatePaymentRequest(client, amount, orderId, requestId);

            var momoPay = new MomoCreateModel
            {
                UserId = userId,
                OrderId = orderId,
                RequestId = requestId,
                Amount = amount,
                IsSuccess = false,
                Message = "Chờ xử lý"
            };

            _context.MomoCreates.Add(momoPay);
            await _context.SaveChangesAsync();

            return Redirect(payUrl.ToString());
        }

        [HttpGet]
        public async Task<IActionResult> MoMoCallback(
            string orderId, string requestId, string resultCode,
            string message, string transId, string payType)
        {
            var momoPay = _context.MomoCreates.FirstOrDefault(p => p.OrderId == orderId && p.RequestId == requestId);
            if (momoPay != null)
            {
                momoPay.TransId = transId;
                momoPay.PayType = payType;
                momoPay.Message = message;
                momoPay.IsSuccess = resultCode == "0";

                if (momoPay.IsSuccess)
                {
                    var user = await _context.Users.FindAsync(momoPay.UserId);
                    user.Coin += Math.Round(momoPay.Amount / 10000m * 109, 0);
                }

                await _context.SaveChangesAsync();
            }

            TempData["PaymentStatus"] = momoPay?.IsSuccess == true ? "✅ Nạp tiền thành công!" : "❌ Nạp tiền thất bại!";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> MoMoNotify([FromBody] JObject json)
        {
            string orderId = json["orderId"]?.ToString();
            string requestId = json["requestId"]?.ToString();
            string resultCode = json["resultCode"]?.ToString();
            string transId = json["transId"]?.ToString();
            string payType = json["payType"]?.ToString();
            string message = json["message"]?.ToString();

            var momoPay = _context.MomoCreates.FirstOrDefault(p => p.OrderId == orderId && p.RequestId == requestId);
            if (momoPay != null)
            {
                momoPay.TransId = transId;
                momoPay.PayType = payType;
                momoPay.Message = message;
                momoPay.IsSuccess = resultCode == "0";

                if (momoPay.IsSuccess)
                {
                    var user = await _context.Users.FindAsync(momoPay.UserId);
                    user.Coin += momoPay.Amount;
                }

                await _context.SaveChangesAsync();
            }

            return Ok(); // MoMo yêu cầu phải trả HTTP 200
        }

    }
}
