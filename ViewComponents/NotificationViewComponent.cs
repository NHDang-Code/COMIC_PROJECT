using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;

public class NotificationViewComponent : ViewComponent
{
    private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

    public NotificationViewComponent(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!User.Identity.IsAuthenticated)
            return View("Default", new NotificationViewModel());

        int userId = int.Parse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");

        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .ToListAsync();

        var model = new NotificationViewModel
        {
            Notifications = notifications,
            UnreadCount = notifications.Count(n => !n.IsRead)
        };

        return View("Default", model);
    }
}
