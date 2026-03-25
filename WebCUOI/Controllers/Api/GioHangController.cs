using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using WebCUOI.Models;

namespace WebCUOI.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class GioHangController : ControllerBase
    {
        // Mô phỏng giỏ hàng: Lưu trữ trong bộ nhớ (static)
        // Trong ứng dụng thực tế, bạn sẽ dùng Session hoặc Database để lưu trữ giỏ hàng cho từng người dùng.
        private static List<GioHangItem> _gioHangItems = new List<GioHangItem>();
        private static int _nextId = 1; // ID tự tăng cho mục giỏ hàng

        // GET: /api/giohang
        [HttpGet]
        public ActionResult<IEnumerable<GioHangItem>> GetGioHang()
        {
            return Ok(_gioHangItems);
        }

        // POST: /api/giohang
        // Thêm một mục mới vào giỏ hàng
        [HttpPost]
        public ActionResult<GioHangItem> AddToGioHang([FromBody] GioHangItem newItem)
        {
            if (newItem == null)
            {
                return BadRequest("Dữ liệu giỏ hàng không hợp lệ.");
            }

            // Gán ID mới và thêm vào danh sách
            newItem.ID = _nextId++;
            _gioHangItems.Add(newItem);

            // Trả về mục đã tạo với mã trạng thái 201 Created
            return CreatedAtAction(nameof(GetGioHang), newItem);
        }

        // PUT: /api/giohang/{id}
        // Cập nhật số lượng, kích cỡ, hoặc ngày thuê của một mục
        [HttpPut("{id}")]
        public IActionResult UpdateGioHangItem(int id, [FromBody] GioHangItem updatedItem)
        {
            var item = _gioHangItems.FirstOrDefault(i => i.ID == id);

            if (item == null)
            {
                return NotFound($"Không tìm thấy mục giỏ hàng với ID: {id}");
            }

            // Cập nhật các thuộc tính (Chỉ cập nhật những gì cần thiết)
            item.Quantity = updatedItem.Quantity;
            item.KichCo = updatedItem.KichCo;
            item.NgayBatDauThue = updatedItem.NgayBatDauThue;
            item.NgayKetThucThue = updatedItem.NgayKetThucThue;
            // KHÔNG cập nhật ID, ProductId, ProductType, Price, ImageURL

            return NoContent(); // 204 No Content
        }

        // DELETE: /api/giohang/{id}
        // Xóa một mục khỏi giỏ hàng
        [HttpDelete("{id}")]
        public IActionResult DeleteGioHangItem(int id)
        {
            var itemToRemove = _gioHangItems.FirstOrDefault(i => i.ID == id);

            if (itemToRemove == null)
            {
                return NotFound($"Không tìm thấy mục giỏ hàng với ID: {id}");
            }

            _gioHangItems.Remove(itemToRemove);

            return NoContent(); // 204 No Content
        }
    }
}