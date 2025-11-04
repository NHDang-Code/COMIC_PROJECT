using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Service
{
    public class MomoService
    {
        private const string PartnerCode = "MOMO_ATM_DEV";
        private const string AccessKey = "w9gEg8bjA2AM2Cvr";
        private const string SecretKey = "mD9QAVi4cm9N844jh5Y2tqjWaaJoGVFM";
        private const string Endpoint = "https://test-payment.momo.vn/v2/gateway/api/create";
        private const string RedirectUrl = "https://localhost:44347/MoMo/MoMoCallback";
        private const string IpnUrl = "https://localhost:44347/MoMo/MoMoNotify";

        public static string GenerateSignature(string rawData)
        {
            var encoding = new UTF8Encoding();
            byte[] keyByte = encoding.GetBytes(SecretKey);
            byte[] messageBytes = encoding.GetBytes(rawData);
            using var hmacsha256 = new HMACSHA256(keyByte);
            byte[] hashmessage = hmacsha256.ComputeHash(messageBytes);
            return BitConverter.ToString(hashmessage).Replace("-", "").ToLower();
        }

        public static async Task<string> CreatePaymentRequest(HttpClient client, decimal amount, string orderId, string requestId)
        {
            string requestType = "payWithATM";
            string orderInfo = "Nạp Xu DRAGONCOMIC";


            var rawData = $"accessKey={AccessKey}&amount={amount}&extraData=&ipnUrl={IpnUrl}&orderId={orderId}&orderInfo={orderInfo}&partnerCode={PartnerCode}&redirectUrl={RedirectUrl}&requestId={requestId}&requestType={requestType}";
            var signature = GenerateSignature(rawData);

            var paymentRequest = new
            {
                partnerCode = PartnerCode,
                accessKey = AccessKey,
                requestId,
                amount = amount.ToString(),
                orderId,
                orderInfo = orderInfo,
                redirectUrl = RedirectUrl,
                ipnUrl = IpnUrl,
                extraData = "",
                requestType = requestType,
                autoCapture = true,
                signature,
                lang = "vi"
            };

            var json = JsonConvert.SerializeObject(paymentRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync(Endpoint, content);
            var responseString = await response.Content.ReadAsStringAsync();
            dynamic result = JsonConvert.DeserializeObject(responseString);

            return result.payUrl;
        }
    }
}
