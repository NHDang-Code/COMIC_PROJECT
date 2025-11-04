using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using Microsoft.AspNetCore.Mvc;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class NotificationController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public NotificationController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }


        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notify = await _context.Notifications.FindAsync(id);
            if (notify != null && !notify.IsRead)
            {
                notify.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return Ok();
        }
    }
}
