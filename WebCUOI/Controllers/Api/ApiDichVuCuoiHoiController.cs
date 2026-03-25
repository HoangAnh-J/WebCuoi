using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebCUOI.Data;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class DichVuCuoiHoiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DichVuCuoiHoiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /api/dichvucuoihoi
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.DichVuCuoiHoi
                .Select(dv => new
                {
                    dv.ID,
                    dv.TenDichVu,
                    dv.MoTa,
                    dv.GiaDichVu,
                    dv.HinhAnhURL
                })
                .ToListAsync();

            return Ok(list);
        }

        // GET: /api/dichvucuoihoi/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _context.DichVuCuoiHoi
                .Where(dv => dv.ID == id)
                .Select(dv => new
                {
                    dv.ID,
                    dv.TenDichVu,
                    dv.MoTa,
                    dv.GiaDichVu,
                    dv.HinhAnhURL
                })
                .FirstOrDefaultAsync();

            if (item == null) return NotFound();

            return Ok(item);
        }
    }
}
