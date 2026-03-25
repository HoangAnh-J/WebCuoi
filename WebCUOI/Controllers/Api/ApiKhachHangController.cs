using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebCUOI.Data;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class KhachHangController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public KhachHangController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /api/khachhang
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.KhachHang
                .Select(kh => new
                {
                    kh.ID,
                    kh.TenKhachHang,
                    kh.Email,
                    kh.SoDienThoai,
                    kh.DiaChi
                })
                .ToListAsync();

            return Ok(list);
        }

        // GET: /api/khachhang/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _context.KhachHang
                .Where(kh => kh.ID == id)
                .Select(kh => new
                {
                    kh.ID,
                    kh.TenKhachHang,
                    kh.Email,
                    kh.SoDienThoai,
                    kh.DiaChi
                })
                .FirstOrDefaultAsync();

            if (item == null) return NotFound();

            return Ok(item);
        }
    }
}
