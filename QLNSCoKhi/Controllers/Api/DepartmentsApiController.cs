using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/departments")]
    [ApiController]
    [Authorize] // cần đăng nhập
    public class DepartmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        // “cấp cao hơn NV” được xem danh sách/chi tiết
        private const string ViewRoles = "Admin,HR,CB,QD";

        public DepartmentsApiController(ApplicationDbContext db) => _db = db;

        // =========================
        // DTOs
        // =========================
        public class DepartmentUpsertDto
        {
            public string Code { get; set; } = "";
            public string Name { get; set; } = "";
            public string? Description { get; set; }
            public bool IsActive { get; set; } = true;
        }

        public class SetActiveDto
        {
            public bool IsActive { get; set; }
        }

        // =========================
        // GET: /api/departments
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var data = await _db.Departments.AsNoTracking()
                .OrderByDescending(d => d.IsActive)
                .ThenBy(d => d.Code)
                .Select(d => new
                {
                    id = d.Id,
                    code = d.Code,
                    name = d.Name,
                    description = d.Description,
                    isActive = d.IsActive,
                    createdAt = d.CreatedAt
                })
                .ToListAsync();

            return Ok(new { ok = true, data });
        }

        // =========================
        // GET: /api/departments/{id}
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var d = await _db.Departments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (d == null) return NotFound(new { ok = false, message = "Không tìm thấy phòng ban." });

            var employeeCount = await _db.Employees.CountAsync(e => e.DepartmentId == id);

            return Ok(new
            {
                ok = true,
                data = new
                {
                    id = d.Id,
                    code = d.Code,
                    name = d.Name,
                    description = d.Description,
                    isActive = d.IsActive,
                    createdAt = d.CreatedAt,
                    employeeCount
                }
            });
        }

        // =========================
        // POST: /api/departments  (HR)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DepartmentUpsertDto dto)
        {
            var code = (dto.Code ?? "").Trim().ToUpper();
            var name = (dto.Name ?? "").Trim();
            var desc = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { ok = false, message = "Mã phòng ban không được để trống." });

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên phòng ban không được để trống." });

            var codeExists = await _db.Departments.AnyAsync(x => x.Code == code);
            if (codeExists)
                return BadRequest(new { ok = false, message = "Mã phòng ban đã tồn tại." });

            var nameExists = await _db.Departments.AnyAsync(x => x.Name == name);
            if (nameExists)
                return BadRequest(new { ok = false, message = "Tên phòng ban đã tồn tại." });

            var dept = new Department
            {
                Code = code,
                Name = name,
                Description = desc,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Departments.Add(dept);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã thêm phòng ban.", data = new { id = dept.Id } });
        }

        // =========================
        // PUT: /api/departments/{id} (HR)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] DepartmentUpsertDto dto)
        {
            var dept = await _db.Departments.FirstOrDefaultAsync(x => x.Id == id);
            if (dept == null) return NotFound(new { ok = false, message = "Không tìm thấy phòng ban." });

            var code = (dto.Code ?? "").Trim().ToUpper();
            var name = (dto.Name ?? "").Trim();
            var desc = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { ok = false, message = "Mã phòng ban không được để trống." });

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { ok = false, message = "Tên phòng ban không được để trống." });

            var codeExists = await _db.Departments.AnyAsync(x => x.Code == code && x.Id != id);
            if (codeExists)
                return BadRequest(new { ok = false, message = "Mã phòng ban đã tồn tại." });

            var nameExists = await _db.Departments.AnyAsync(x => x.Name == name && x.Id != id);
            if (nameExists)
                return BadRequest(new { ok = false, message = "Tên phòng ban đã tồn tại." });

            // Nếu chuyển từ Active -> Inactive, phải check đang có nhân viên không
            if (dept.IsActive && dto.IsActive == false)
            {
                var used = await _db.Employees.AnyAsync(e => e.DepartmentId == id);
                if (used)
                    return BadRequest(new { ok = false, message = "Không thể ngừng vì đang có nhân viên thuộc phòng ban này." });
            }

            dept.Code = code;
            dept.Name = name;
            dept.Description = desc;
            dept.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã cập nhật phòng ban." });
        }

        // =========================
        // PUT: /api/departments/{id}/set-active (HR) => ngừng/mở lại
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}/set-active")]
        public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveDto dto)
        {
            var dept = await _db.Departments.FirstOrDefaultAsync(x => x.Id == id);
            if (dept == null) return NotFound(new { ok = false, message = "Không tìm thấy phòng ban." });

            // nếu ngừng thì chặn khi đang có employee dùng
            if (dto.IsActive == false)
            {
                var used = await _db.Employees.AnyAsync(e => e.DepartmentId == id);
                if (used)
                    return BadRequest(new { ok = false, message = "Không thể ngừng vì đang có nhân viên thuộc phòng ban này." });
            }

            dept.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = dto.IsActive ? "Đã mở lại phòng ban." : "Đã ngừng phòng ban.",
                data = new { id = dept.Id, isActive = dept.IsActive }
            });
        }

        // =========================
        // DELETE: /api/departments/{id} (HR) => xóa hẳn
        // =========================
        [Authorize(Roles = "HR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> HardDelete(int id)
        {
            var dept = await _db.Departments.FirstOrDefaultAsync(x => x.Id == id);
            if (dept == null) return NotFound(new { ok = false, message = "Không tìm thấy phòng ban." });

            if (dept.IsActive)
                return BadRequest(new { ok = false, message = "Hãy NGỪNG phòng ban trước khi xóa hẳn." });

            var used = await _db.Employees.AnyAsync(e => e.DepartmentId == id);
            if (used)
                return BadRequest(new { ok = false, message = "Không thể xóa vì đang có nhân viên thuộc phòng ban này." });

            _db.Departments.Remove(dept);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã xóa hẳn phòng ban." });
        }
    }
}