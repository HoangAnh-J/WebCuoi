using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebCUOI.Data;
using WebCUOI.Models;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class AoCuoiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AoCuoiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /api/aocuoi
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.AoCuoi
                .Select(ac => new
                {
                    ac.ID,
                    ac.TenAoCuoi,
                    ac.GiaThue,
                    ac.MoTa,
                    ac.HinhAnhURL
                })
                .ToListAsync();

            return Ok(list);
        }

        // GET: /api/aocuoi/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _context.AoCuoi
                .Where(ac => ac.ID == id)
                .Select(ac => new
                {
                    ac.ID,
                    ac.TenAoCuoi,
                    ac.GiaThue,
                    ac.MoTa,
                    ac.HinhAnhURL
                })
                .FirstOrDefaultAsync();

            if (item == null) return NotFound();

            return Ok(item);
        }
    }
}
