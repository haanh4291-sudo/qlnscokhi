using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/shifts")]
    [ApiController]
    [Authorize]
    public class ShiftsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private const string ViewRoles = "Admin,HR,CB,QD";

        public ShiftsApiController(ApplicationDbContext db) => _db = db;

        public class ShiftUpsertDto
        {
            public string Code { get; set; } = "";
            public string Name { get; set; } = "";
            public string StartTime { get; set; } = "";
            public string EndTime { get; set; } = "";
            public bool IsActive { get; set; } = true;
        }

        public class SetActiveDto
        {
            public bool IsActive { get; set; }
        }

        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var data = await _db.Shifts.AsNoTracking()
                .OrderByDescending(s => s.IsActive)
                .ThenBy(s => s.StartTime)
                .Select(s => new
                {
                    id = s.Id,
                    code = s.Code,
                    name = s.Name,
                    startTime = s.StartTime.ToString("HH:mm"),
                    endTime = s.EndTime.ToString("HH:mm"),
                    isActive = s.IsActive,
                    createdAt = s.CreatedAt
                })
                .ToListAsync();

            return Ok(new { ok = true, data });
        }

        [Authorize(Roles = ViewRoles)]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var s = await _db.Shifts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { ok = false, message = "Không tìm thấy ca làm." });

            return Ok(new
            {
                ok = true,
                data = new
                {
                    id = s.Id,
                    code = s.Code,
                    name = s.Name,
                    startTime = s.StartTime.ToString("HH:mm"),
                    endTime = s.EndTime.ToString("HH:mm"),
                    isActive = s.IsActive,
                    createdAt = s.CreatedAt
                }
            });
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ShiftUpsertDto dto)
        {
            var code = (dto.Code ?? "").Trim().ToUpper();
            var name = (dto.Name ?? "").Trim();

            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { ok = false, message = "Mã ca không được để trống." });

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên ca không được để trống." });

            if (!TimeOnly.TryParse(dto.StartTime, out var start))
                return BadRequest(new { ok = false, message = "StartTime không hợp lệ (vd: 08:00)." });

            if (!TimeOnly.TryParse(dto.EndTime, out var end))
                return BadRequest(new { ok = false, message = "EndTime không hợp lệ (vd: 17:00)." });

            if (start == end)
                return BadRequest(new { ok = false, message = "Giờ bắt đầu và kết thúc không được trùng nhau." });

            var codeExists = await _db.Shifts.AnyAsync(x => x.Code == code);
            if (codeExists)
                return BadRequest(new { ok = false, message = "Mã ca đã tồn tại." });

            var shift = new Shift
            {
                Code = code,
                Name = name,
                StartTime = start,
                EndTime = end,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Shifts.Add(shift);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã thêm ca làm.", data = new { id = shift.Id } });
        }

        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ShiftUpsertDto dto)
        {
            var shift = await _db.Shifts.FirstOrDefaultAsync(x => x.Id == id);
            if (shift == null) return NotFound(new { ok = false, message = "Không tìm thấy ca làm." });

            var code = (dto.Code ?? "").Trim().ToUpper();
            var name = (dto.Name ?? "").Trim();

            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { ok = false, message = "Mã ca không được để trống." });

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên ca không được để trống." });

            if (!TimeOnly.TryParse(dto.StartTime, out var start))
                return BadRequest(new { ok = false, message = "StartTime không hợp lệ (vd: 08:00)." });

            if (!TimeOnly.TryParse(dto.EndTime, out var end))
                return BadRequest(new { ok = false, message = "EndTime không hợp lệ (vd: 17:00)." });

            if (start == end)
                return BadRequest(new { ok = false, message = "Giờ bắt đầu và kết thúc không được trùng nhau." });

            var codeExists = await _db.Shifts.AnyAsync(x => x.Code == code && x.Id != id);
            if (codeExists)
                return BadRequest(new { ok = false, message = "Mã ca đã tồn tại." });

            shift.Code = code;
            shift.Name = name;
            shift.StartTime = start;
            shift.EndTime = end;
            shift.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã cập nhật ca làm." });
        }

        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}/set-active")]
        public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveDto dto)
        {
            var shift = await _db.Shifts.FirstOrDefaultAsync(x => x.Id == id);
            if (shift == null) return NotFound(new { ok = false, message = "Không tìm thấy ca làm." });

            shift.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = dto.IsActive ? "Đã mở lại ca làm." : "Đã ngừng ca làm.",
                data = new { id = shift.Id, isActive = shift.IsActive }
            });
        }

        [Authorize(Roles = "HR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> HardDelete(int id)
        {
            var shift = await _db.Shifts.FirstOrDefaultAsync(x => x.Id == id);
            if (shift == null) return NotFound(new { ok = false, message = "Không tìm thấy ca làm." });

            if (shift.IsActive)
                return BadRequest(new { ok = false, message = "Hãy ngừng ca trước khi xóa hẳn." });

            _db.Shifts.Remove(shift);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã xóa hẳn ca làm." });
        }
    }
}
