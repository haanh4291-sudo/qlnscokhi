using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/employees")]
    [ApiController]
    public class EmployeesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        private const string ViewRoles = "Admin,HR,CB,QD";

        public EmployeesApiController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // =========================
        // DTOs
        // =========================
        public class EmployeeUpsertDto
        {
            public string UserId { get; set; } = "";
            public string FullName { get; set; } = "";
            public string? EmployeeCode { get; set; }
            public string? PhoneNumber { get; set; }
            public DateTime? DateOfBirth { get; set; }
            public string? AvatarPath { get; set; }
            public int? DepartmentId { get; set; }
            public int? PositionId { get; set; }
            public bool IsActive { get; set; } = true;
        }

        // ✅ DTO cho endpoint toggle active
        public class SetActiveDto
        {
            public bool IsActive { get; set; }
        }

        // =========================
        // 1) LIST (Admin/HR/CB/QD)
        // GET: /api/employees?q=&deptId=&posId=&active=
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> List(string? q, int? deptId, int? posId, bool? active)
        {
            q = (q ?? "").Trim();

            var query = _db.Employees.AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(e =>
                    e.FullName.Contains(q) ||
                    (e.EmployeeCode != null && e.EmployeeCode.Contains(q)) ||
                    (e.PhoneNumber != null && e.PhoneNumber.Contains(q)) ||
                    (e.User != null && e.User.Email != null && e.User.Email.Contains(q))
                );
            }

            if (deptId.HasValue) query = query.Where(e => e.DepartmentId == deptId.Value);
            if (posId.HasValue) query = query.Where(e => e.PositionId == posId.Value);
            if (active.HasValue) query = query.Where(e => e.IsActive == active.Value);

            var list = await query
                .OrderByDescending(e => e.IsActive)
                .ThenBy(e => e.FullName)
                .Select(e => new
                {
                    id = e.Id,
                    userId = e.UserId,
                    email = e.User != null ? (e.User.Email ?? e.User.UserName) : "",
                    fullName = e.FullName,
                    employeeCode = e.EmployeeCode,
                    phoneNumber = e.PhoneNumber,
                    dateOfBirth = e.DateOfBirth,
                    avatarPath = e.AvatarPath,
                    departmentId = e.DepartmentId,
                    departmentName = e.Department != null ? e.Department.Name : "",
                    positionId = e.PositionId,
                    positionName = e.Position != null ? e.Position.Name : "",
                    isActive = e.IsActive,
                    createdAt = e.CreatedAt
                })
                .ToListAsync();

            return Ok(new { ok = true, data = list });
        }

        // =========================
        // 2) DETAILS (Admin/HR/CB/QD)
        // GET: /api/employees/{id}
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var e = await _db.Employees.AsNoTracking()
                .Include(x => x.Department)
                .Include(x => x.Position)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (e == null) return NotFound(new { ok = false, message = "Không tìm thấy nhân viên." });

            return Ok(new
            {
                ok = true,
                data = new
                {
                    id = e.Id,
                    userId = e.UserId,
                    email = e.User != null ? (e.User.Email ?? e.User.UserName) : "",
                    fullName = e.FullName,
                    employeeCode = e.EmployeeCode,
                    phoneNumber = e.PhoneNumber,
                    dateOfBirth = e.DateOfBirth,
                    avatarPath = e.AvatarPath,
                    departmentId = e.DepartmentId,
                    departmentName = e.Department?.Name ?? "",
                    positionId = e.PositionId,
                    positionName = e.Position?.Name ?? "",
                    isActive = e.IsActive,
                    createdAt = e.CreatedAt
                }
            });
        }

        // =========================
        // 3) CREATE (HR only)
        // POST: /api/employees
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EmployeeUpsertDto dto)
        {
            dto.UserId = (dto.UserId ?? "").Trim();
            dto.FullName = (dto.FullName ?? "").Trim();
            dto.EmployeeCode = string.IsNullOrWhiteSpace(dto.EmployeeCode) ? null : dto.EmployeeCode.Trim();
            dto.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            dto.AvatarPath = string.IsNullOrWhiteSpace(dto.AvatarPath) ? null : dto.AvatarPath.Trim();

            if (string.IsNullOrWhiteSpace(dto.UserId))
                return BadRequest(new { ok = false, message = "Vui lòng chọn UserId." });

            if (string.IsNullOrWhiteSpace(dto.FullName))
                return BadRequest(new { ok = false, message = "Họ tên không được để trống." });

            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null)
                return BadRequest(new { ok = false, message = "User không tồn tại." });

            var already = await _db.Employees.AnyAsync(e => e.UserId == dto.UserId);
            if (already)
                return BadRequest(new { ok = false, message = "User này đã có hồ sơ nhân viên." });

            if (!string.IsNullOrWhiteSpace(dto.EmployeeCode))
            {
                var codeExists = await _db.Employees.AnyAsync(e => e.EmployeeCode == dto.EmployeeCode);
                if (codeExists)
                    return BadRequest(new { ok = false, message = "Mã nhân viên đã tồn tại." });
            }

            if (dto.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value && d.IsActive);
                if (!deptOk) return BadRequest(new { ok = false, message = "Phòng ban không hợp lệ hoặc đã ngừng." });
            }

            if (dto.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == dto.PositionId.Value && p.IsActive);
                if (!posOk) return BadRequest(new { ok = false, message = "Chức vụ không hợp lệ hoặc đã ngừng." });
            }

            var emp = new Employee
            {
                UserId = dto.UserId,
                FullName = dto.FullName,
                EmployeeCode = dto.EmployeeCode,
                PhoneNumber = dto.PhoneNumber,
                DateOfBirth = dto.DateOfBirth,
                AvatarPath = dto.AvatarPath,
                DepartmentId = dto.DepartmentId,
                PositionId = dto.PositionId,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Employees.Add(emp);
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã tạo hồ sơ nhân viên.", data = new { id = emp.Id } });
        }

        // =========================
        // 4) UPDATE (HR only)
        // PUT: /api/employees/{id}
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] EmployeeUpsertDto dto)
        {
            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (emp == null) return NotFound(new { ok = false, message = "Không tìm thấy nhân viên." });

            var fullName = (dto.FullName ?? "").Trim();
            var employeeCode = string.IsNullOrWhiteSpace(dto.EmployeeCode) ? null : dto.EmployeeCode.Trim();
            var phone = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            var avatar = string.IsNullOrWhiteSpace(dto.AvatarPath) ? null : dto.AvatarPath.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
                return BadRequest(new { ok = false, message = "Họ tên không được để trống." });

            if (!string.IsNullOrWhiteSpace(employeeCode))
            {
                var codeExists = await _db.Employees.AnyAsync(e => e.EmployeeCode == employeeCode && e.Id != emp.Id);
                if (codeExists)
                    return BadRequest(new { ok = false, message = "Mã nhân viên đã tồn tại." });
            }

            if (dto.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value && d.IsActive);
                if (!deptOk) return BadRequest(new { ok = false, message = "Phòng ban không hợp lệ hoặc đã ngừng." });
            }

            if (dto.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == dto.PositionId.Value && p.IsActive);
                if (!posOk) return BadRequest(new { ok = false, message = "Chức vụ không hợp lệ hoặc đã ngừng." });
            }

            emp.FullName = fullName;
            emp.EmployeeCode = employeeCode;
            emp.PhoneNumber = phone;
            emp.DateOfBirth = dto.DateOfBirth;
            emp.AvatarPath = avatar;
            emp.DepartmentId = dto.DepartmentId;
            emp.PositionId = dto.PositionId;
            emp.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã cập nhật hồ sơ nhân viên." });
        }

        // =========================
        // ✅ 5) SET ACTIVE (HR only) - CÁCH B
        // PUT: /api/employees/{id}/set-active
        // body: { isActive: true/false }
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPut("{id:int}/set-active")]
        public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveDto dto)
        {
            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (emp == null) return NotFound(new { ok = false, message = "Không tìm thấy nhân viên." });

            emp.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = dto.IsActive ? "Đã mở hoạt động." : "Đã ngừng hoạt động.",
                data = new { id = emp.Id, isActive = emp.IsActive }
            });
        }

        // =========================
        // 6) DEACTIVATE (HR only) - giữ lại nếu bạn còn dùng chỗ khác
        // POST: /api/employees/{id}/deactivate
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost("{id:int}/deactivate")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var emp = await _db.Employees.FindAsync(id);
            if (emp == null) return NotFound(new { ok = false, message = "Không tìm thấy nhân viên." });

            if (!emp.IsActive)
                return Ok(new { ok = true, message = "Hồ sơ đã ở trạng thái NGỪNG." });

            emp.IsActive = false;
            await _db.SaveChangesAsync();

            return Ok(new { ok = true, message = "Đã ngừng hoạt động hồ sơ (IsActive=false)." });
        }

        // =========================
        // 7) LOOKUPS (HR & others who can view)
        // GET: /api/employees/lookups
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet("lookups")]
        public async Task<IActionResult> Lookups()
        {
            var depts = await _db.Departments.AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Name)
                .Select(d => new { id = d.Id, name = d.Name })
                .ToListAsync();

            var poss = await _db.Positions.AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new { id = p.Id, name = p.Name })
                .ToListAsync();

            return Ok(new { ok = true, data = new { departments = depts, positions = poss } });
        }
    }
}