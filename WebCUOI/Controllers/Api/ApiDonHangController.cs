using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebCUOI.Data;
using WebCUOI.Models;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class DonHangController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DonHangController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ✅ Lấy danh sách đơn hàng
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.DonHang
                .Include(dh => dh.ChiTietDonHangs)
                .Select(dh => new
                {
                    dh.ID,
                    dh.NgayDat,
                    dh.TongTien,
                    dh.TrangThai,
                    ChiTiet = dh.ChiTietDonHangs.Select(ct => new
                    {
                        ct.ID,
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
                        } : null,
                        ct.SoLuong,
                        ct.ThanhTien
                    })
                })
                .ToListAsync();

            return Ok(list);
        }

        // ✅ Lấy chi tiết đơn hàng theo ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var donhang = await _context.DonHang
                .Include(dh => dh.ChiTietDonHangs)
                .Where(dh => dh.ID == id)
                .Select(dh => new
                {
                    dh.ID,
                    dh.NgayDat,
                    dh.TongTien,
                    dh.TrangThai,
                    ChiTiet = dh.ChiTietDonHangs.Select(ct => new
                    {
                        ct.ID,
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
                        } : null,
                        ct.SoLuong,
                        ct.ThanhTien
                    })
                })
                .FirstOrDefaultAsync();

            if (donhang == null)
                return NotFound();

            return Ok(donhang);
        }

        // ✅ API tạo đơn hàng mới (dành cho Flutter)
        [HttpPost("tao")]
        public async Task<IActionResult> TaoDonHang([FromBody] DonHang model)
        {
            if (model == null)
                return BadRequest("Dữ liệu không hợp lệ.");

            model.NgayDat = DateTime.Now;
            model.TrangThai = "Chờ xử lý";

            _context.DonHang.Add(model);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Đơn hàng đã được tạo thành công",
                model.ID,
                model.TongTien
            });
        }
    }
}
