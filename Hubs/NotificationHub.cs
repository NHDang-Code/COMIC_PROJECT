using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Hubs
{
    public class NotificationHub :Hub
    {
        public async Task SendNotification(string message, string amountType)
        {
            await Clients.All.SendAsync("ReceiveNotification", message, amountType);
        }
    }
}
