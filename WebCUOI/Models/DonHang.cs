// Trong WebCUOI.Models.DonHang.cs
using System; // Thêm dòng này nếu chưa có
using System.Collections.Generic; // Thêm dòng này nếu chưa có
using System.ComponentModel.DataAnnotations; // Thêm dòng này nếu chưa có
using System.ComponentModel.DataAnnotations.Schema;

namespace WebCUOI.Models
{
    public class DonHang
    {
        [Key] // Đảm bảo có Key cho ID
        public int ID { get; set; }

        public int KhachHangID { get; set; }

        [DataType(DataType.DateTime)] // Để đảm bảo định dạng DateTime
        public DateTime NgayDat { get; set; } = DateTime.Now; // Gán giá trị mặc định

        [Column(TypeName = "decimal(18, 2)")] // Định dạng decimal cho tiền tệ
        public decimal TongTien { get; set; }

        [StringLength(50)] // Giới hạn độ dài chuỗi
        public string TrangThai { get; set; } // Ví dụ: "Chờ Thanh Toán", "Đã Thanh Toán", "Thanh Toán Thất Bại"

        // === THUỘC TÍNH THÊM CHO VNPAY ===
        [StringLength(100)] // Độ dài phù hợp với mã giao dịch
        public string? VnpayTxnRef { get; set; } // Mã giao dịch của bạn gửi sang VNPAY (vnp_TxnRef - chính là ID đơn hàng của bạn)

        [StringLength(100)] // Độ dài phù hợp với mã giao dịch VNPAY
        public string? VnpayTransactionNo { get; set; } // Mã giao dịch tại VNPAY (vnp_TransactionNo)

        [DataType(DataType.DateTime)]
        public DateTime? PaymentDate { get; set; } // Thời gian thanh toán thành công từ VNPAY (có thể null nếu chưa thanh toán)
        // ===================================

        // Thêm các thuộc tính khác như DiaChiGiaoHang, SoDienThoai, GhiChu... (nên thêm vào đây)
        [StringLength(255)]
        public string? ShippingAddress { get; set; } // Địa chỉ giao hàng
        [StringLength(20)]
        public string? PhoneNumber { get; set; } // Số điện thoại liên hệ
        [StringLength(500)]
        public string? Notes { get; set; } // Ghi chú của khách hàng
        public DateTime? NgaySuDung { get; set; }





        // Các thuộc tính liên quan đến VNPAY



        // Navigation properties
        [ForeignKey("KhachHangID")]
        public virtual KhachHang KhachHang { get; set; } // Sử dụng 'virtual' để kích hoạt Lazy Loading (nếu cấu hình)

        // Đảm bảo có navigation property này để include trong query
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>(); // Khởi tạo để tránh null reference
    }
}