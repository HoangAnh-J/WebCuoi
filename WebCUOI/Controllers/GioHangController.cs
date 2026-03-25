using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using WebCUOI.Data;
using WebCUOI.Models;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization; // Thêm để dùng [Authorize]
using Microsoft.Extensions.Options; // Thêm để inject IOptions<VnpayConfig>
                                    // Thêm để dùng VnpayConfig
using WebCUOI.VNPAY; // Thêm để dùng VnpayLibrary
using System.Security.Claims; // Thêm để lấy UserId
using System; // Thêm để dùng DateTime

namespace WebCUOI.Controllers
{
    // Yêu cầu đăng nhập cho toàn bộ controller Giỏ hàng (hoặc chỉ các action cần thiết)
    [Authorize]
    public class GioHangController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly VnpayConfig _vnpayConfig; // Inject VnpayConfig
        private readonly VnpayLibrary _vnpayLibrary; // Inject VnpayLibrary
        private readonly ILogger<GioHangController> _logger; // Thêm logger để debug

        public GioHangController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IOptions<VnpayConfig> vnpayConfig, // Inject VnpayConfig qua IOptions
            VnpayLibrary vnpayLibrary,
            ILogger<GioHangController> logger) // Inject logger
        {
            _context = context;
            _userManager = userManager;
            _vnpayConfig = vnpayConfig.Value; // Lấy giá trị từ IOptions
            _vnpayLibrary = vnpayLibrary;
            _logger = logger;
        }

        // GET: GioHang/Index
        public IActionResult Index()
        {
            List<GioHangItem> gioHang = GetGioHang();
            return View(gioHang);
        }

        private List<GioHangItem> GetGioHang()
        {
            var sessionGioHang = HttpContext.Session.GetString("GioHang");
            if (sessionGioHang == null)
            {
                return new List<GioHangItem>();
            }
            return JsonSerializer.Deserialize<List<GioHangItem>>(sessionGioHang);
        }

        private void SaveGioHang(List<GioHangItem> gioHang)
        {
            HttpContext.Session.SetString("GioHang", JsonSerializer.Serialize(gioHang));
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, string productType, DateTime? ngayBatDauThue, DateTime? ngayKetThucThue, string kichCo)
        {
            List<GioHangItem> gioHang = GetGioHang();
            GioHangItem newItem = null;

            if (productType == "AoCuoi")
            {
                var aoCuoi = await _context.AoCuoi.FirstOrDefaultAsync(a => a.ID == productId);
                if (aoCuoi != null)
                {
                    // Kiểm tra xem sản phẩm đã có trong giỏ hàng chưa (dựa trên ProductId, Type, và Kích cỡ/Ngày thuê)
                    var existingItem = gioHang.FirstOrDefault(item =>
                        item.ProductId == productId &&
                        item.ProductType == productType &&
                        item.KichCo == kichCo &&
                        item.NgayBatDauThue == ngayBatDauThue &&
                        item.NgayKetThucThue == ngayKetThucThue);

                    if (existingItem != null)
                    {
                        existingItem.Quantity += 1; // Tăng số lượng nếu đã có
                    }
                    else
                    {
                        newItem = new GioHangItem
                        {
                            ID = gioHang.Count > 0 ? gioHang.Max(x => x.ID) + 1 : 1,
                            ProductId = aoCuoi.ID,
                            ProductName = aoCuoi.TenAoCuoi,
                            ProductType = "AoCuoi",
                            Price = aoCuoi.GiaThue,
                            ImageURL = aoCuoi.HinhAnhURL,
                            Quantity = 1,
                            NgayBatDauThue = ngayBatDauThue,
                            NgayKetThucThue = ngayKetThucThue,
                            KichCo = kichCo
                        };
                        gioHang.Add(newItem);
                    }
                }
            }
            else if (productType == "DichVuCuoiHoi")
            {
                var dichVu = await _context.DichVuCuoiHoi.FirstOrDefaultAsync(d => d.ID == productId);
                if (dichVu != null)
                {
                    // Dịch vụ thường không cần tăng số lượng, chỉ thêm mới nếu chưa có
                    var existingItem = gioHang.FirstOrDefault(item =>
                        item.ProductId == productId &&
                        item.ProductType == productType);

                    if (existingItem == null) // Chỉ thêm nếu chưa có
                    {
                        newItem = new GioHangItem
                        {
                            ID = gioHang.Count > 0 ? gioHang.Max(x => x.ID) + 1 : 1,
                            ProductId = dichVu.ID,
                            ProductName = dichVu.TenDichVu,
                            ProductType = "DichVuCuoiHoi",
                            Price = dichVu.GiaDichVu,
                            ImageURL = dichVu.HinhAnhURL,
                            Quantity = 1,
                            NgayBatDauThue = ngayBatDauThue,
                            NgayKetThucThue = null, // Dịch vụ thường không có ngày kết thúc thuê
                            KichCo = null // Dịch vụ không có kích cỡ
                        };
                        gioHang.Add(newItem);
                    }
                    else
                    {
                        // Nếu dịch vụ đã có trong giỏ, có thể không làm gì hoặc thông báo
                        TempData["InfoMessage"] = $"Dịch vụ '{dichVu.TenDichVu}' đã có trong giỏ hàng.";
                    }
                }
            }
            SaveGioHang(gioHang);
            TempData["SuccessMessage"] = "Đã thêm sản phẩm vào giỏ hàng!";

            return RedirectToAction("Index");
        }


        [HttpPost]
        public IActionResult RemoveFromCart(int id)
        {
            List<GioHangItem> gioHang = GetGioHang();
            var itemToRemove = gioHang.FirstOrDefault(item => item.ID == id);
            if (itemToRemove != null)
            {
                gioHang.Remove(itemToRemove);
                SaveGioHang(gioHang);
                TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            }
            return RedirectToAction("Index");
        }

        // Action để hiển thị trang Checkout (trước khi thanh toán)
        [HttpGet]
        public IActionResult Checkout()
        {
            var gioHang = GetGioHang();
            if (gioHang == null || !gioHang.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống. Vui lòng thêm sản phẩm để thanh toán.";
                return RedirectToAction("Index");
            }
            // Truyền giỏ hàng sang view để hiển thị thông tin xác nhận
            return View(gioHang);
        }

        // Action xử lý thanh toán VNPAY (sau khi người dùng nhấn nút "Thanh toán VNPAY" trên trang Checkout)
        [HttpPost]
        [ValidateAntiForgeryToken] // Nên có để chống CSRF
        public async Task<IActionResult> CreateVnpayPayment()
        {
            var gioHang = GetGioHang();

            if (gioHang == null || !gioHang.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống. Vui lòng thêm sản phẩm.";
                return RedirectToAction("Index");
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để đặt hàng.";
                return RedirectToPage("/Account/Login", new { area = "Identity" }); // Chuyển hướng đến trang đăng nhập Identity
            }

            var khachHang = await _context.KhachHang.FirstOrDefaultAsync(k => k.Email == currentUser.Email);
            if (khachHang == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin khách hàng liên kết. Vui lòng liên hệ hỗ trợ.";
                return RedirectToAction("Index");
            }

            // Tính tổng tiền cần thanh toán
            // VNPAY yêu cầu số tiền là Long (đã nhân 100). VD: 100.000 VND -> 10000000
            long orderTotalAmount = (long)gioHang.Sum(item => item.Price * item.Quantity);
            long vnpayAmount = orderTotalAmount * 100;

            // 1. Tạo một bản ghi DonHang mới với trạng thái "Chờ Thanh Toán"
            var newDonHang = new DonHang
            {
                KhachHangID = khachHang.ID,
                NgayDat = DateTime.Now,
                TongTien = orderTotalAmount, // Lưu tổng tiền thực tế
                TrangThai = "Chờ Thanh Toán", // Trạng thái ban đầu
                // VnpayTxnRef và VnpayTransactionNo sẽ được cập nhật sau khi VNPAY trả về kết quả
            };

            _context.DonHang.Add(newDonHang);
            await _context.SaveChangesAsync(); // Lưu DonHang để có ID cho VNPAY

            // 2. Tạo các bản ghi ChiTietDonHang
            foreach (var item in gioHang)
            {
                var chiTiet = new ChiTietDonHang
                {
                    DonHangID = newDonHang.ID,
                    TenSanPham = item.ProductName,
                    LoaiSanPham = item.ProductType,
                    SoLuong = item.Quantity,
                    Gia = item.Price,
                    KichCo = item.KichCo,
                    NgayBatDauThue = item.NgayBatDauThue,
                    NgayKetThucThue = item.NgayKetThucThue
                };

                // Gán đúng ID sản phẩm/dịch vụ vào thuộc tính tương ứng
                if (item.ProductType == "AoCuoi")
                {
                    chiTiet.AoCuoiID = item.ProductId;
                }
                else if (item.ProductType == "DichVuCuoiHoi")
                {
                    chiTiet.DichVuCuoiHoiID = item.ProductId;
                }
                _context.ChiTietDonHangs.Add(chiTiet);
            }
            await _context.SaveChangesAsync(); // Lưu ChiTietDonHang

            // === Bắt đầu tạo request VNPAY ===
            string vnp_Version = "2.1.0";
            string vnp_Command = "pay";
            string vnp_TmnCode = _vnpayConfig.TmnCode;
            string vnp_Amount = vnpayAmount.ToString();
            string vnp_CreateDate = DateTime.Now.ToString("yyyyMMddHHmmss");
            string vnp_CurrCode = "VND";
            string vnp_IpAddr = _vnpayLibrary.GetIpAddress(HttpContext);
            string vnp_Locale = "vn";
            string vnp_OrderInfo = $"Thanh toan don hang {newDonHang.ID} tai WebCUOI";
            string vnp_OrderType = "other"; // Hoặc "billpayment", "fashion", ...
            string vnp_ReturnUrl = _vnpayConfig.ReturnUrl;
            string vnp_TxnRef = newDonHang.ID.ToString(); // Mã đơn hàng của bạn để VNPAY gửi về

            _vnpayLibrary.AddRequestData("vnp_Version", vnp_Version);
            _vnpayLibrary.AddRequestData("vnp_Command", vnp_Command);
            _vnpayLibrary.AddRequestData("vnp_TmnCode", vnp_TmnCode);
            _vnpayLibrary.AddRequestData("vnp_Amount", vnp_Amount);
            _vnpayLibrary.AddRequestData("vnp_CreateDate", vnp_CreateDate);
            _vnpayLibrary.AddRequestData("vnp_CurrCode", vnp_CurrCode);
            _vnpayLibrary.AddRequestData("vnp_IpAddr", vnp_IpAddr);
            _vnpayLibrary.AddRequestData("vnp_Locale", vnp_Locale);
            _vnpayLibrary.AddRequestData("vnp_OrderInfo", vnp_OrderInfo);
            _vnpayLibrary.AddRequestData("vnp_OrderType", vnp_OrderType);
            _vnpayLibrary.AddRequestData("vnp_ReturnUrl", vnp_ReturnUrl);
            _vnpayLibrary.AddRequestData("vnp_TxnRef", vnp_TxnRef);

            string paymentUrl = _vnpayLibrary.CreateRequestUrl(_vnpayConfig.BaseUrl, _vnpayConfig.HashSecret);

            _logger.LogInformation($"VNPAY Redirect URL: {paymentUrl}");

            return Redirect(paymentUrl);
        }


        // Action để xử lý kết quả trả về từ VNPAY (Callback URL)
        [HttpGet]
        [AllowAnonymous] // VNPAY gọi về nên không cần đăng nhập
        public async Task<IActionResult> VnpayReturn()
        {
            if (HttpContext.Request.Query.Count == 0)
            {
                TempData["ErrorMessage"] = "Truy cập không hợp lệ.";
                return RedirectToAction("Index", "Home");
            }

            var vnpayData = Request.Query;
            var vnpay = new VnpayLibrary();

            foreach (string s in vnpayData.Keys)
            {
                if (!string.IsNullOrEmpty(s) && s.StartsWith("vnp_"))
                {
                    vnpay.AddResponseData(s, vnpayData[s]);
                }
            }

            string vnp_SecureHash = vnpayData["vnp_SecureHash"];
            string vnp_TxnRef = vnpayData["vnp_TxnRef"]; // Mã đơn hàng của bạn
            string vnp_ResponseCode = vnpayData["vnp_ResponseCode"];
            string vnp_TransactionStatus = vnpayData["vnp_TransactionStatus"];
            string vnp_Amount = vnpayData["vnp_Amount"]; // Số tiền VNPAY trả về (đã nhân 100)
            string vnp_TransactionNo = vnpayData["vnp_TransactionNo"]; // Mã giao dịch tại VNPAY
            string vnp_PayDate = vnpayData["vnp_PayDate"]; // Thời gian thanh toán

            // Log tất cả các tham số trả về từ VNPAY để debug
            _logger.LogInformation($"VNPAY Return - TxnRef: {vnp_TxnRef}, ResponseCode: {vnp_ResponseCode}, Status: {vnp_TransactionStatus}, Amount: {vnp_Amount}, SecureHash: {vnp_SecureHash}");


            // Xác thực chữ ký
            bool isValidSignature = _vnpayLibrary.ValidateSignature(_vnpayConfig.HashSecret, vnp_SecureHash);

            if (isValidSignature)
            {
                int orderId = 0;
                if (!int.TryParse(vnp_TxnRef, out orderId))
                {
                    TempData["ErrorMessage"] = "Lỗi: Mã đơn hàng không hợp lệ từ VNPAY.";
                    _logger.LogError($"VNPAY Return: Mã đơn hàng không hợp lệ (vnp_TxnRef: {vnp_TxnRef})");
                    return View("VnpayReturnResult");
                }

                var order = await _context.DonHang.FindAsync(orderId);

                if (order != null)
                {
                    // So sánh số tiền (VNPAY trả về đã nhân 100, và số tiền trong DB cũng đã nhân 100)
                    // (long)order.TongTien * 100 là số tiền của bạn lưu trong DB đã nhân 100
                    if (Convert.ToInt64(vnp_Amount) == order.TongTien * 100) // So sánh số tiền nguyên gốc đã nhân 100
                    {
                        if (vnp_ResponseCode == "00" && vnp_TransactionStatus == "00")
                        {
                            // Thanh toán thành công
                            order.TrangThai = "Đã Thanh Toán";
                            order.VnpayTxnRef = vnp_TxnRef; // Mã đơn hàng của bạn
                            order.VnpayTransactionNo = vnp_TransactionNo; // Mã giao dịch tại VNPAY
                            order.PaymentDate = DateTime.ParseExact(vnp_PayDate, "yyyyMMddHHmmss", null);

                            // Xóa giỏ hàng sau khi thanh toán thành công
                            HttpContext.Session.Remove("GioHang");
                            TempData["SuccessMessage"] = $"Đơn hàng {order.ID} đã được thanh toán thành công! Mã giao dịch VNPAY: {vnp_TransactionNo}";
                            _logger.LogInformation($"VNPAY: Đơn hàng {order.ID} thanh toán thành công. Mã VNPAY: {vnp_TransactionNo}");
                        }
                        else
                        {
                            // Thanh toán không thành công hoặc giao dịch bị lỗi (tùy theo mã lỗi VNPAY)
                            order.TrangThai = "Thanh Toán Thất Bại";
                            order.VnpayTxnRef = vnp_TxnRef;
                            order.VnpayTransactionNo = vnp_TransactionNo;
                            TempData["ErrorMessage"] = $"Thanh toán không thành công cho đơn hàng {order.ID}. Mã lỗi VNPAY: {vnp_ResponseCode} - Trạng thái: {vnp_TransactionStatus}.";
                            _logger.LogWarning($"VNPAY: Đơn hàng {order.ID} thanh toán thất bại. Mã lỗi: {vnp_ResponseCode}, Trạng thái: {vnp_TransactionStatus}");
                        }
                    }
                    else
                    {
                        // Sai số tiền (có thể là lỗi hoặc cố ý chỉnh sửa)
                        order.TrangThai = "Lỗi Số Tiền";
                        TempData["ErrorMessage"] = "Lỗi bảo mật: Số tiền thanh toán không khớp!";
                        _logger.LogError($"VNPAY: Sai số tiền cho đơn hàng {orderId}. VNPAY: {vnp_Amount}, Hệ thống: {order.TongTien * 100}");
                    }
                    await _context.SaveChangesAsync();
                }
                else
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đơn hàng tương ứng.";
                    _logger.LogError($"VNPAY: Không tìm thấy đơn hàng với mã TxnRef: {vnp_TxnRef}");
                }
            }
            else
            {
                // Chữ ký không hợp lệ (nghi ngờ tấn công)
                TempData["ErrorMessage"] = "Lỗi bảo mật: Chữ ký không hợp lệ từ VNPAY!";
                _logger.LogError($"VNPAY: Chữ ký không hợp lệ cho phản hồi đơn hàng {vnp_TxnRef}. Input Hash: {vnp_SecureHash}");
            }

            // Chuyển hướng đến trang kết quả (chỉ hiển thị thông báo, không xử lý logic trong View)
            return View("VnpayReturnResult");
        }


        // Action cho Thống kê (giữ nguyên nếu muốn nhưng nên chuyển sang đọc từ DB)
        // **KHUYẾN NGHỊ:** Thay vì lưu thống kê vào Session, em nên đọc thống kê trực tiếp từ DB
        // bằng cách đếm các DonHang và ChiTietDonHang. Điều này đảm bảo dữ liệu luôn chính xác và bền vững.
        [AllowAnonymous] // Thống kê thường có thể xem công khai hoặc có vai trò riêng
        public IActionResult ThongKe()
        {
            // Để đọc từ DB, bạn sẽ làm như sau (cần thêm DbContext vào Controller)
            // ViewBag.TongTien = _context.DonHang.Sum(dh => dh.TongTien);
            // ViewBag.TongAoCuoi = _context.ChiTietDonHangs.Where(ct => ct.LoaiSanPham == "AoCuoi").Sum(ct => ct.SoLuong);
            // ...

            ViewBag.TongTien = HttpContext.Session.GetString("ThongKe_TongTien");
            ViewBag.TongAoCuoi = HttpContext.Session.GetInt32("ThongKe_TongAoCuoi");
            ViewBag.TongDichVu = HttpContext.Session.GetInt32("ThongKe_TongDichVu");
            ViewBag.TongMatHang = HttpContext.Session.GetInt32("ThongKe_TongMatHang");

            return View();
        }

        public async Task<IActionResult> LichSuMuaHang()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                // Nếu người dùng chưa đăng nhập, chuyển hướng đến trang đăng nhập Identity
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var khachHang = await _context.KhachHang.FirstOrDefaultAsync(kh => kh.Email == user.Email);

            if (khachHang == null)
            {
                ViewBag.ErrorMessage = "Không tìm thấy thông tin khách hàng liên kết với tài khoản của bạn. Vui lòng liên hệ hỗ trợ.";
                return View(new List<WebCUOI.Models.DonHang>());
            }

            // Lấy các đơn hàng của khách hàng, ĐẢM BẢO CÓ .Include()
            var donHangs = await _context.DonHang
                                        .Where(dh => dh.KhachHangID == khachHang.ID)
                                        .Include(dh => dh.ChiTietDonHangs) // Kèm theo chi tiết đơn hàng
                                        .OrderByDescending(dh => dh.NgayDat)
                                        .ToListAsync();

            return View(donHangs);
        }
    }
}