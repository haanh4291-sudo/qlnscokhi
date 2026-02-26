using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/positions")]
    [ApiController]
    [Authorize] // cần đăng nhập
    public class PositionsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private const string ViewRoles = "Admin,HR,CB,QD";

        public PositionsApiController(ApplicationDbContext db) => _db = db;

        public class PositionUpsertDto
        {
            public string Name { get; set; } = "";
            public string? Description { get; set; }
            public bool IsActive { get; set; } = true;
        }

        public class SetActiveDto
        {
            public bool IsActive { get; set; }
        }

        // GET: /api/positions
        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var data = await _db.Positions.AsNoTracking()
                .OrderByDescending(p => p.IsActive)
                .ThenBy(p => p.Name)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    description = p.Description,
                    isActive = p.IsActive,
                    createdAt = p.CreatedAt
                })
                .ToListAsync();

            return Ok(new { ok = true, data });
        }

        // GET: /api/positions/{id}
        [Authorize(Roles = ViewRoles)]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Positions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound(new { ok = false, message = "Không tìm thấy chức vụ." });

            var employeeCount = await _db.Employees.CountAsync(e => e.PositionId == id);

            return Ok(new
            {
                ok = true,
                data = new
                {
                    id = p.Id,
                    name = p.Name,
                    description = p.Description,
                    isActive = p.IsActive,
                    createdAt = p.CreatedAt,
                    employeeCount
                }
            });
        }

        // POST: /api/positions  (HR)
        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PositionUpsertDto dto)
        {
            var name = (dto.Name ?? "").Trim();
            var desc = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên chức vụ không được để trống." });

            var exists = await _db.Positions.AnyAsync(p => p.Name == name);
            if (exists)
                return BadRequest(new { ok = false, message = "Tên chức vụ đã tồn tại." });

            var pos = new Position
            {
                Name = name,
                Description = desc,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Positions.Add(pos);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã thêm chức vụ.", data = new { id = pos.Id } });
        }

        // PUT: /api/positions/{id} (HR)
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] PositionUpsertDto dto)
        {
            var pos = await _db.Positions.FirstOrDefaultAsync(p => p.Id == id);
            if (pos == null) return NotFound(new { ok = false, message = "Không tìm thấy chức vụ." });

            var name = (dto.Name ?? "").Trim();
            var desc = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên chức vụ không được để trống." });

            var exists = await _db.Positions.AnyAsync(p => p.Name == name && p.Id != id);
            if (exists)
                return BadRequest(new { ok = false, message = "Tên chức vụ đã tồn tại." });

            pos.Name = name;
            pos.Description = desc;
            pos.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã cập nhật chức vụ." });
        }

        // PUT: /api/positions/{id}/set-active (HR)  => ngừng/mở lại
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}/set-active")]
        public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveDto dto)
        {
            var pos = await _db.Positions.FirstOrDefaultAsync(p => p.Id == id);
            if (pos == null) return NotFound(new { ok = false, message = "Không tìm thấy chức vụ." });

            // nếu ngừng thì chặn khi đang có employee dùng
            if (dto.IsActive == false)
            {
                var used = await _db.Employees.AnyAsync(e => e.PositionId == id);
                if (used)
                    return BadRequest(new { ok = false, message = "Không thể ngừng vì đang có nhân viên thuộc chức vụ này." });
            }

            pos.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = dto.IsActive ? "Đã mở lại chức vụ." : "Đã ngừng chức vụ.",
                data = new { id = pos.Id, isActive = pos.IsActive }
            });
        }

        // DELETE: /api/positions/{id} (HR)  => xóa hẳn
        // Chỉ cho xóa khi đã NGỪNG và không bị employee dùng
        [Authorize(Roles = "HR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> HardDelete(int id)
        {
            var pos = await _db.Positions.FirstOrDefaultAsync(p => p.Id == id);
            if (pos == null) return NotFound(new { ok = false, message = "Không tìm thấy chức vụ." });

            if (pos.IsActive)
                return BadRequest(new { ok = false, message = "Hãy NGỪNG chức vụ trước khi xóa hẳn." });

            var used = await _db.Employees.AnyAsync(e => e.PositionId == id);
            if (used)
                return BadRequest(new { ok = false, message = "Không thể xóa vì đang có nhân viên thuộc chức vụ này." });

            _db.Positions.Remove(pos);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã xóa hẳn chức vụ." });
        }
    }
}