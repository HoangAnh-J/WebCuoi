using Microsoft.Extensions.Configuration; // Để đọc cấu hình từ appsettings.json
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using WebCUOI.Models; // Đảm bảo đúng namespace cho PaymentRequestModel và VnPaymentResponseModel
using WebCUOI.VNPAY; // Đảm bảo đúng namespace cho VnpayLibrary (là file bạn đã cung cấp)

namespace WebCUOI.Services
{
    public class VnPayService : IVnPayService
    {
        private readonly IConfiguration _configuration;

        public VnPayService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string CreatePaymentUrl(PaymentRequestModel model, HttpContext context)
        {
            // Instantiate your VnpayLibrary
            VnpayLibrary vnpay = new VnpayLibrary();

            // Lấy IP khách hàng
            string ipAddress = vnpay.GetIpAddress(context);

            // Add required parameters (ensure each is added only ONCE)
            vnpay.AddRequestData("vnp_Version", "2.1.0"); // Hoặc version hiện tại của VNPAY
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", _configuration["Vnpay:TmnCode"]);
            vnpay.AddRequestData("vnp_Amount", (model.Amount * 100).ToString()); // Số tiền phải nhân 100
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss")); // Hoặc model.CreateDate

            // Dòng này là vnp_ReturnUrl, chỉ thêm MỘT LẦN ở đây
            vnpay.AddRequestData("vnp_ReturnUrl", model.ReturnUrl); // <-- Nguồn gốc chính của ReturnUrl

            vnpay.AddRequestData("vnp_TxnRef", model.OrderId.ToString());
            vnpay.AddRequestData("vnp_OrderInfo", model.OrderDescription);
            vnpay.AddRequestData("vnp_IpAddr", ipAddress); // Sử dụng IP lấy được
            vnpay.AddRequestData("vnp_Locale", model.Language);

            // Thêm BankCode nếu có
            if (!string.IsNullOrEmpty(model.BankCode))
            {
                vnpay.AddRequestData("vnp_BankCode", model.BankCode);
            }

            // ... Thêm các tham số tùy chọn khác nếu cần

            // Lấy URL VNPAY và HashSecret từ appsettings.json
            string vnpUrl = _configuration["Vnpay:Url"];
            string hashSecret = _configuration["Vnpay:HashSecret"];

            string paymentUrl = vnpay.CreateRequestUrl(vnpUrl, hashSecret);

            return paymentUrl;
        }

        public VnPaymentResponseModel ProcessVnPayReturn(IQueryCollection queryString)
        {
            VnpayLibrary vnpay = new VnpayLibrary();

            // Lấy hashSecret từ cấu hình
            string hashSecret = _configuration["Vnpay:HashSecret"];

            foreach (string key in queryString.Keys)
            {
                vnpay.AddResponseData(key, queryString[key]);
            }

            // Lấy các tham số trả về
            long orderId = Convert.ToInt64(vnpay.GetResponseData("vnp_TxnRef"));
            long vnp_Amount = Convert.ToInt64(vnpay.GetResponseData("vnp_Amount")) / 100;
            string vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
            string vnp_TransactionNo = vnpay.GetResponseData("vnp_TransactionNo");
            string vnp_BankCode = vnpay.GetResponseData("vnp_BankCode");
            string vnp_PayDate = vnpay.GetResponseData("vnp_PayDate");
            string vnp_OrderInfo = vnpay.GetResponseData("vnp_OrderInfo");
            string vnp_TmnCode = vnpay.GetResponseData("vnp_TmnCode");
            string vnp_CardType = vnpay.GetResponseData("vnp_CardType");
            string vnp_SecureHash = vnpay.GetResponseData("vnp_SecureHash");

            bool checkSignature = vnpay.ValidateSignature(hashSecret, vnp_SecureHash);

            return new VnPaymentResponseModel
            {
                OrderId = orderId,
                Amount = vnp_Amount,
                ResponseCode = vnp_ResponseCode,
                TransactionNo = vnp_TransactionNo,
                BankCode = vnp_BankCode,
                PayDate = vnp_PayDate,
                OrderInfo = vnp_OrderInfo,
                TmnCode = vnp_TmnCode,
                CardType = vnp_CardType,
                SecureHash = vnp_SecureHash,
                IsSuccess = checkSignature && vnp_ResponseCode == "00" // "00" là mã thành công từ VNPAY
            };
        }
    }
}