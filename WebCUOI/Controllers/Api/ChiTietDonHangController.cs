using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebCUOI.Data;
using WebCUOI.Models;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChiTietDonHangController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ChiTietDonHangController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ✅ Lấy tất cả chi tiết đơn hàng
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.ChiTietDonHangs
                .Include(ct => ct.AoCuoi)
                .Include(ct => ct.DichVuCuoiHoi)
                .Include(ct => ct.DonHang)
                .Select(ct => new
                {
                    ct.ID,
                    ct.DonHangID,
                    ct.TenSanPham,
                    ct.LoaiSanPham,
                    ct.KichCo,
                    ct.NgayBatDauThue,
                    ct.NgayKetThucThue,
                    ct.SoLuong,
                    ct.Gia,
                    ct.ThanhTien,
                    AoCuoi = ct.AoCuoi != null ? new
                    {
                        ct.AoCuoi.ID,
                        ct.AoCuoi.TenAoCuoi,
                        ct.AoCuoi.GiaThue
                    } : null,
                    DichVu = ct.DichVuCuoiHoi != null ? new
                    {
                        ct.DichVuCuoiHoi.ID,
                        ct.DichVuCuoiHoi.TenDichVu,
                        ct.DichVuCuoiHoi.GiaDichVu
                    } : null
                })
                .ToListAsync();

            return Ok(list);
        }

        // ✅ Lấy chi tiết đơn hàng theo DonHangID
        [HttpGet("donhang/{donHangId}")]
        public async Task<IActionResult> GetByDonHangId(int donHangId)
        {
            var chiTiet = await _context.ChiTietDonHangs
                .Include(ct => ct.AoCuoi)
                .Include(ct => ct.DichVuCuoiHoi)
                .Where(ct => ct.DonHangID == donHangId)
                .Select(ct => new
                {
                    ct.ID,
                    ct.DonHangID,
                    ct.TenSanPham,
                    ct.LoaiSanPham,
                    ct.KichCo,
                    ct.NgayBatDauThue,
                    ct.NgayKetThucThue,
                    ct.SoLuong,
                    ct.Gia,
                    ct.ThanhTien
                })
                .ToListAsync();

            return Ok(chiTiet);
        }

        // ✅ API thêm chi tiết đơn hàng (Flutter gọi)
        [HttpPost("them")]
        public async Task<IActionResult> ThemChiTiet([FromBody] ChiTietDonHang model)
        {
            if (model == null)
                return BadRequest("❌ Dữ liệu gửi lên rỗng hoặc không hợp lệ.");

            try
            {
                // ✅ Kiểm tra đơn hàng có tồn tại không
                var donHang = await _context.DonHang.FindAsync(model.DonHangID);
                if (donHang == null)
                    return NotFound($"❌ Không tìm thấy đơn hàng có ID = {model.DonHangID}");

                // ❌ KHÔNG cần gán ThanhTien (vì property tự tính)
                // model.ThanhTien = model.SoLuong * model.Gia;

                // ✅ Ghi log debug
                Console.WriteLine($"🛰️ Nhận chi tiết đơn hàng mới:");
                Console.WriteLine($"  DonHangID: {model.DonHangID}");
                Console.WriteLine($"  TenSanPham: {model.TenSanPham}");
                Console.WriteLine($"  LoaiSanPham: {model.LoaiSanPham}");
                Console.WriteLine($"  AoCuoiID: {model.AoCuoiID}");
                Console.WriteLine($"  DichVuCuoiHoiID: {model.DichVuCuoiHoiID}");
                Console.WriteLine($"  SoLuong: {model.SoLuong}");
                Console.WriteLine($"  Gia: {model.Gia}");
                Console.WriteLine($"  ThanhTien (auto): {model.ThanhTien}");

                _context.ChiTietDonHangs.Add(model);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetByDonHangId),
                    new { donHangId = model.DonHangID },
                    new
                    {
                        Message = "✅ Thêm chi tiết đơn hàng thành công",
                        model.ID,
                        model.TenSanPham,
                        model.ThanhTien
                    });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔥 Lỗi khi thêm chi tiết đơn hàng: {ex.Message}");
                return StatusCode(500, $"Lỗi server: {ex.Message}");
            }
        }
    }
}
