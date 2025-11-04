using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.Extensions.Options;
using System.Net.Mail;
using System.Net;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Service
{
    public class EmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task SendOtpAsync(string toEmail, string otp)
        {
            var message = new MailMessage
            {
                From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                Subject = "Mã xác nhận khôi phục mật khẩu",
                Body = $"Xin chào,\n\nBạn vừa yêu cầu đặt lại mật khẩu.\nMã xác nhận của bạn là: {otp}\n\n" +
                       "Email này được gửi từ hệ thống hỗ trợ của Dragon Comic (người gửi: Admin).\n" +
                       "Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email này.",
                IsBodyHtml = false
            };
            message.To.Add(toEmail);

            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                Credentials = new NetworkCredential(_settings.SenderEmail, _settings.SenderPassword),
                EnableSsl = true
            };

            await smtp.SendMailAsync(message);
        }

    }
}
