using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/admin-users")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminUsersApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminUsersApiController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // =========================
        // DTOs
        // =========================
        public class UpsertEmployeeDto
        {
            public string FullName { get; set; } = "";
            public string? EmployeeCode { get; set; }
            public int? DepartmentId { get; set; }
            public int? PositionId { get; set; }
            public bool IsActive { get; set; } = true;
        }

        public class SetRoleDto
        {
            public string Role { get; set; } = "NV";
        }

        public class ResetPasswordDto
        {
            public string NewPassword { get; set; } = "";
        }

        // ===== Lock DTO giống AdminLockVm =====
        public class LockDto
        {
            public string UserId { get; set; } = "";
            public string Mode { get; set; } = "days";  // minutes|hours|days|until|unlock
            public int? Duration { get; set; }          // minutes/hours/days
            public DateTime? LockUntil { get; set; }    // until (local time)
        }

        // ===== Create user DTO (Email + Password + Role + map Employee) =====
        public class CreateUserDto
        {
            public string Email { get; set; } = "";
            public string Password { get; set; } = "";
            public string Role { get; set; } = "NV";

            // map Employee
            public string FullName { get; set; } = "";
            public string? EmployeeCode { get; set; }
            public int? DepartmentId { get; set; }
            public int? PositionId { get; set; }
            public bool IsActive { get; set; } = true;
        }

        // =========================
        // Helpers
        // =========================
        private static bool IsLocked(DateTimeOffset? lockoutEndUtc)
            => lockoutEndUtc.HasValue && lockoutEndUtc.Value > DateTimeOffset.UtcNow;

        // =========================
        // 0) CREATE USER (NEW)
        // =========================
        // POST: /api/admin-users
        // body: { email, password, role, fullName, employeeCode?, departmentId?, positionId?, isActive }
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
        {
            dto.Email = (dto.Email ?? "").Trim();
            dto.Password = dto.Password ?? "";
            dto.Role = (dto.Role ?? "NV").Trim();

            if (string.IsNullOrWhiteSpace(dto.Email))
                return BadRequest(new { ok = false, message = "Email không được rỗng." });

            if (string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest(new { ok = false, message = "Password không được rỗng." });

            var allowedRoles = new[] { "Admin", "HR", "CB", "QD", "NV" };
            if (!allowedRoles.Contains(dto.Role))
                return BadRequest(new { ok = false, message = "Role không hợp lệ." });

            // email exists?
            var existed = await _userManager.FindByEmailAsync(dto.Email);
            if (existed != null)
                return BadRequest(new { ok = false, message = "Email đã tồn tại." });

            // validate department/position nếu có
            if (dto.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value);
                if (!deptOk) return BadRequest(new { ok = false, message = "Phòng ban không hợp lệ." });
            }
            if (dto.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == dto.PositionId.Value);
                if (!posOk) return BadRequest(new { ok = false, message = "Chức vụ không hợp lệ." });
            }

            // EmployeeCode unique
            if (!string.IsNullOrWhiteSpace(dto.EmployeeCode))
            {
                var code = dto.EmployeeCode.Trim();
                var existsCode = await _db.Employees.AnyAsync(e => e.EmployeeCode == code);
                if (existsCode) return BadRequest(new { ok = false, message = "Mã nhân viên đã tồn tại." });
            }

            // Create Identity user
            var user = new IdentityUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                EmailConfirmed = true,     //  nếu muốn xác thực email thì để false
                LockoutEnabled = true
            };

            var createRes = await _userManager.CreateAsync(user, dto.Password);
            if (!createRes.Succeeded)
            {
                return BadRequest(new
                {
                    ok = false,
                    message = string.Join(" | ", createRes.Errors.Select(e => e.Description))
                });
            }

            // Ensure role exists in DB (IdentityRole)
            // Nếu bạn chắc chắn đã seed role thì đoạn check này chỉ để báo lỗi rõ hơn
            var roleExists = await _db.Roles.AnyAsync(r => r.Name == dto.Role);
            if (!roleExists)
            {
                // rollback user vừa tạo để khỏi "rác"
                await _userManager.DeleteAsync(user);
                return BadRequest(new { ok = false, message = $"Role '{dto.Role}' chưa tồn tại. Hãy seed role trước." });
            }

            // Add role
            var addRoleRes = await _userManager.AddToRoleAsync(user, dto.Role);
            if (!addRoleRes.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return BadRequest(new
                {
                    ok = false,
                    message = "Tạo user ok nhưng gán role thất bại: " +
                              string.Join(" | ", addRoleRes.Errors.Select(e => e.Description))
                });
            }

            // Create Employee mapping
            var emp = new Employee
            {
                UserId = user.Id,
                FullName = (dto.FullName ?? "").Trim(),
                EmployeeCode = string.IsNullOrWhiteSpace(dto.EmployeeCode) ? null : dto.EmployeeCode.Trim(),
                DepartmentId = dto.DepartmentId,
                PositionId = dto.PositionId,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Employees.Add(emp);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = "Đã tạo user.",
                data = new
                {
                    id = user.Id,
                    email = user.Email,
                    role = dto.Role
                }
            });
        }

        // =========================
        // 1) LIST USERS
        // =========================
        // GET: /api/admin-users
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var users = await _userManager.Users.AsNoTracking()
                .OrderBy(x => x.Email)
                .ToListAsync();

            var data = new List<object>();

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                var emp = await _db.Employees.AsNoTracking()
                    .Include(e => e.Department)
                    .Include(e => e.Position)
                    .FirstOrDefaultAsync(e => e.UserId == u.Id);

                var lockoutEnd = await _userManager.GetLockoutEndDateAsync(u);
                var isLockedOut = IsLocked(lockoutEnd);

                data.Add(new
                {
                    id = u.Id,
                    email = u.Email ?? u.UserName ?? "",
                    roles = roles,
                    fullName = emp?.FullName ?? "",
                    employeeCode = emp?.EmployeeCode ?? "",
                    departmentName = emp?.Department?.Name ?? "",
                    positionName = emp?.Position?.Name ?? "",
                    isActive = emp?.IsActive ?? true,
                    isLockedOut,
                    lockoutEndLocal = isLockedOut ? lockoutEnd!.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : null
                });
            }

            return Ok(new { ok = true, data });
        }

        // =========================
        // 2) DETAILS
        // =========================
        // GET: /api/admin-users/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            var roles = await _userManager.GetRolesAsync(user);
            var emp = await _db.Employees.AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .FirstOrDefaultAsync(e => e.UserId == id);

            var lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
            var isLockedOut = IsLocked(lockoutEnd);

            return Ok(new
            {
                ok = true,
                data = new
                {
                    userId = user.Id,
                    email = user.Email ?? user.UserName ?? "",
                    emailConfirmed = user.EmailConfirmed,
                    roles = roles,

                    fullName = emp?.FullName ?? "",
                    employeeCode = emp?.EmployeeCode,
                    departmentId = emp?.DepartmentId,
                    departmentName = emp?.Department?.Name ?? "",
                    positionId = emp?.PositionId,
                    positionName = emp?.Position?.Name ?? "",
                    isActive = emp?.IsActive ?? true,

                    isLockedOut,
                    lockoutEndLocal = isLockedOut ? lockoutEnd!.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : null
                }
            });
        }

        // =========================
        // 3) UPDATE EMPLOYEE
        // =========================
        // PUT: /api/admin-users/{id}/employee
        [HttpPut("{id}/employee")]
        public async Task<IActionResult> UpdateEmployee(string id, [FromBody] UpsertEmployeeDto dto)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            // validate department/position nếu có
            if (dto.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value);
                if (!deptOk) return BadRequest(new { ok = false, message = "Phòng ban không hợp lệ." });
            }
            if (dto.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == dto.PositionId.Value);
                if (!posOk) return BadRequest(new { ok = false, message = "Chức vụ không hợp lệ." });
            }

            // EmployeeCode unique
            if (!string.IsNullOrWhiteSpace(dto.EmployeeCode))
            {
                var code = dto.EmployeeCode.Trim();
                var exists = await _db.Employees.AnyAsync(e => e.EmployeeCode == code && e.UserId != id);
                if (exists) return BadRequest(new { ok = false, message = "Mã nhân viên đã tồn tại." });
            }

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == id);
            if (emp == null)
            {
                emp = new Employee
                {
                    UserId = id,
                    CreatedAt = DateTime.UtcNow
                };
                _db.Employees.Add(emp);
            }

            emp.FullName = (dto.FullName ?? "").Trim();
            emp.EmployeeCode = string.IsNullOrWhiteSpace(dto.EmployeeCode) ? null : dto.EmployeeCode.Trim();
            emp.DepartmentId = dto.DepartmentId;
            emp.PositionId = dto.PositionId;
            emp.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã cập nhật nhân viên." });
        }

        // =========================
        // 4) SET ROLE
        // =========================
        // PUT: /api/admin-users/{id}/role
        [HttpPut("{id}/role")]
        public async Task<IActionResult> SetRole(string id, [FromBody] SetRoleDto dto)
        {
            var allowed = new[] { "Admin", "HR", "CB", "QD", "NV" };
            var role = (dto.Role ?? "").Trim();

            if (!allowed.Contains(role))
                return BadRequest(new { ok = false, message = "Role không hợp lệ." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            var current = await _userManager.GetRolesAsync(user);

            var removeRes = await _userManager.RemoveFromRolesAsync(user, current);
            if (!removeRes.Succeeded)
                return BadRequest(new { ok = false, message = "Không gỡ được role cũ." });

            var addRes = await _userManager.AddToRoleAsync(user, role);
            if (!addRes.Succeeded)
                return BadRequest(new { ok = false, message = "Không gán được role mới." });

            return Ok(new { ok = true, message = $"Đã gán role: {role}" });
        }

        // =========================
        // 5) RESET PASSWORD
        // =========================
        // POST: /api/admin-users/{id}/reset-password
        [HttpPost("{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(string id, [FromBody] ResetPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.NewPassword))
                return BadRequest(new { ok = false, message = "Mật khẩu mới không được rỗng." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var res = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);

            if (!res.Succeeded)
                return BadRequest(new
                {
                    ok = false,
                    message = string.Join(" | ", res.Errors.Select(e => e.Description))
                });

            return Ok(new { ok = true, message = "Đã reset mật khẩu." });
        }

        // =========================
        // 6) DELETE USER
        // =========================
        // DELETE: /api/admin-users/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == id);
            if (emp != null) _db.Employees.Remove(emp);

            var delRes = await _userManager.DeleteAsync(user);
            if (!delRes.Succeeded)
                return BadRequest(new { ok = false, message = "Xóa user thất bại." });

            await _db.SaveChangesAsync();
            return Ok(new { ok = true, message = "Đã xóa user." });
        }

        // =========================
        // 7) LOCK/UNLOCK
        // =========================
        // POST: /api/admin-users/lock
        [HttpPost("lock")]
        public async Task<IActionResult> Lock([FromBody] LockDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.UserId))
                return BadRequest(new { ok = false, message = "UserId không hợp lệ." });

            var mode = (dto.Mode ?? "").Trim().ToLowerInvariant();
            var allowed = new[] { "minutes", "hours", "days", "until", "unlock" };
            if (!allowed.Contains(mode))
                return BadRequest(new { ok = false, message = "Mode không hợp lệ." });

            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null) return NotFound(new { ok = false, message = "User không tồn tại." });

            if (!user.LockoutEnabled)
            {
                user.LockoutEnabled = true;
                await _userManager.UpdateAsync(user);
            }

            DateTimeOffset? lockoutEndUtc = null;

            if (mode == "unlock")
            {
                lockoutEndUtc = null;
            }
            else if (mode == "until")
            {
                if (!dto.LockUntil.HasValue)
                    return BadRequest(new { ok = false, message = "Vui lòng chọn LockUntil." });

                var local = DateTime.SpecifyKind(dto.LockUntil.Value, DateTimeKind.Local);
                var utc = local.ToUniversalTime();
                lockoutEndUtc = new DateTimeOffset(utc);

                if (lockoutEndUtc <= DateTimeOffset.UtcNow)
                    return BadRequest(new { ok = false, message = "Thời điểm khóa phải ở tương lai." });
            }
            else
            {
                if (!dto.Duration.HasValue || dto.Duration.Value < 1)
                    return BadRequest(new { ok = false, message = "Duration phải >= 1." });

                var dur = dto.Duration.Value;
                if (dur > 3650)
                    return BadRequest(new { ok = false, message = "Duration quá lớn (tối đa 3650)." });

                var nowUtc = DateTimeOffset.UtcNow;

                lockoutEndUtc = mode switch
                {
                    "minutes" => nowUtc.AddMinutes(dur),
                    "hours" => nowUtc.AddHours(dur),
                    "days" => nowUtc.AddDays(dur),
                    _ => nowUtc.AddDays(dur)
                };
            }

            var res = await _userManager.SetLockoutEndDateAsync(user, lockoutEndUtc);
            if (!res.Succeeded)
                return BadRequest(new
                {
                    ok = false,
                    message = string.Join(" | ", res.Errors.Select(e => e.Description))
                });

            var newEnd = await _userManager.GetLockoutEndDateAsync(user);
            var isLockedOut = IsLocked(newEnd);

            return Ok(new
            {
                ok = true,
                message = mode == "unlock" ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.",
                data = new
                {
                    isLockedOut,
                    lockoutEndLocal = isLockedOut ? newEnd!.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : null
                }
            });
        }
    }
}
