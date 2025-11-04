using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels
{
    public class NotificationViewModel
    {
        public List<NotificationModel> Notifications { get; set; } = new();
        public int UnreadCount { get; set; }
    }
}
