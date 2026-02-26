using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;
using QLNSCoKhi.ViewModels.AdminUsers;

namespace QLNSCoKhi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        private static readonly string[] AllowedRoles = { "Admin", "HR", "CB", "QD", "NV" };

        public AdminUsersController(
            ApplicationDbContext db,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _db = db;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // =========================
        // INDEX
        // =========================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await EnsureRolesSeeded();

            var users = await _userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.Email)
                .ToListAsync();

            var vm = new List<AdminUserListVm>();

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);

                var emp = await _db.Employees
                    .AsNoTracking()
                    .Include(e => e.Department)
                    .Include(e => e.Position)
                    .FirstOrDefaultAsync(e => e.UserId == u.Id);

                // ✅ trạng thái khóa
                var lockoutEnd = await _userManager.GetLockoutEndDateAsync(u);
                var isLockedOut = lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow;

                vm.Add(new AdminUserListVm
                {
                    Id = u.Id,
                    Email = u.Email ?? u.UserName ?? "",
                    EmailConfirmed = u.EmailConfirmed,
                    Roles = roles,

                    FullName = emp?.FullName ?? "",
                    DepartmentName = emp?.Department?.Name ?? "",
                    PositionName = emp?.Position?.Name ?? "",

                    IsLockedOut = isLockedOut,
                    LockoutEndLocal = isLockedOut
                        ? lockoutEnd!.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm")
                        : null
                });
            }

            return View(vm);
        }

        // =========================
        // DETAILS
        // =========================
        [HttpGet]
        public async Task<IActionResult> Details(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            var emp = await _db.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .FirstOrDefaultAsync(e => e.UserId == userId);

            var lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
            var locked = lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow;

            var vm = new AdminUserDetailsVm
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? "",
                EmailConfirmed = user.EmailConfirmed,
                RoleText = string.Join(", ", roles),

                FullName = emp?.FullName ?? "",
                EmployeeCode = emp?.EmployeeCode,
                DepartmentName = emp?.Department?.Name ?? "",
                PositionName = emp?.Position?.Name ?? "",
                IsActive = emp?.IsActive ?? true,

                IsLockedOut = locked,
                LockoutEnd = lockoutEnd
            };

            return View(vm);
        }

        // =========================
        // CREATE (GET)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await EnsureRolesSeeded();
            await LoadDropdowns();

            return View(new AdminUserCreateVm
            {
                IsActive = true,
                SelectedRole = "NV"
            });
        }

        // =========================
        // CREATE (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUserCreateVm input)
        {
            await EnsureRolesSeeded();
            await LoadDropdowns();

            if (!ModelState.IsValid) return View(input);

            var email = (input.Email ?? "").Trim().ToLowerInvariant();

            var existing = await _userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                ModelState.AddModelError("", "Email đã tồn tại.");
                return View(input);
            }

            if (!string.IsNullOrWhiteSpace(input.EmployeeCode))
            {
                var code = input.EmployeeCode.Trim();
                var codeExists = await _db.Employees.AnyAsync(e => e.EmployeeCode == code);
                if (codeExists)
                {
                    ModelState.AddModelError(nameof(input.EmployeeCode), "Mã nhân viên đã tồn tại.");
                    return View(input);
                }
            }

            var roleToAssign = (input.SelectedRole ?? "").Trim();
            if (string.IsNullOrWhiteSpace(roleToAssign))
            {
                ModelState.AddModelError(nameof(input.SelectedRole), "Vui lòng chọn role.");
                return View(input);
            }
            if (!AllowedRoles.Contains(roleToAssign))
            {
                ModelState.AddModelError(nameof(input.SelectedRole), "Role không hợp lệ.");
                return View(input);
            }

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            using var tx = await _db.Database.BeginTransactionAsync();

            try
            {
                var createRes = await _userManager.CreateAsync(user, input.Password);
                if (!createRes.Succeeded)
                {
                    foreach (var e in createRes.Errors)
                        ModelState.AddModelError("", e.Description);
                    return View(input);
                }

                var addRoleRes = await _userManager.AddToRoleAsync(user, roleToAssign);
                if (!addRoleRes.Succeeded)
                {
                    foreach (var e in addRoleRes.Errors)
                        ModelState.AddModelError("", e.Description);

                    await _userManager.DeleteAsync(user);
                    return View(input);
                }

                var emp = new Employee
                {
                    UserId = user.Id,
                    FullName = input.FullName.Trim(),
                    EmployeeCode = string.IsNullOrWhiteSpace(input.EmployeeCode) ? null : input.EmployeeCode.Trim(),
                    DepartmentId = input.DepartmentId,
                    PositionId = input.PositionId,
                    IsActive = input.IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Employees.Add(emp);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["ok"] = $"Đã tạo user {email}, role {roleToAssign}.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await tx.RollbackAsync();

                var created = await _userManager.FindByEmailAsync(email);
                if (created != null) await _userManager.DeleteAsync(created);

                ModelState.AddModelError("", "Có lỗi xảy ra khi tạo user. Vui lòng thử lại.");
                return View(input);
            }
        }

        // =========================
        // EDIT EMPLOYEE (GET)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Edit(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            await LoadDropdowns();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
            if (emp == null)
            {
                emp = new Employee
                {
                    UserId = userId,
                    FullName = user.Email ?? user.UserName ?? "",
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                _db.Employees.Add(emp);
                await _db.SaveChangesAsync();
            }

            var vm = new AdminUserEditVm
            {
                UserId = userId,
                Email = user.Email ?? user.UserName ?? "",
                FullName = emp.FullName,
                EmployeeCode = emp.EmployeeCode,
                DepartmentId = emp.DepartmentId,
                PositionId = emp.PositionId,
                IsActive = emp.IsActive
            };

            return View(vm);
        }

        // =========================
        // EDIT EMPLOYEE (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminUserEditVm input)
        {
            await LoadDropdowns();

            if (!ModelState.IsValid) return View(input);

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == input.UserId);
            if (emp == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(input.EmployeeCode))
            {
                var code = input.EmployeeCode.Trim();
                var exists = await _db.Employees.AnyAsync(e => e.EmployeeCode == code && e.UserId != input.UserId);
                if (exists)
                {
                    ModelState.AddModelError(nameof(input.EmployeeCode), "Mã nhân viên đã tồn tại.");
                    return View(input);
                }
            }

            emp.FullName = input.FullName.Trim();
            emp.EmployeeCode = string.IsNullOrWhiteSpace(input.EmployeeCode) ? null : input.EmployeeCode.Trim();
            emp.DepartmentId = input.DepartmentId;
            emp.PositionId = input.PositionId;
            emp.IsActive = input.IsActive;

            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã cập nhật thông tin nhân viên.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT ROLE (GET)
        // =========================
        [HttpGet]
        public async Task<IActionResult> EditRole(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            await EnsureRolesSeeded();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);

            var vm = new AdminEditRoleVm
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? "",
                SelectedRole = currentRoles.FirstOrDefault() ?? "NV",
                AllRoles = AllowedRoles.ToList()
            };

            return View(vm);
        }

        // =========================
        // EDIT ROLE (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(AdminEditRoleVm input)
        {
            await EnsureRolesSeeded();

            if (!ModelState.IsValid)
            {
                input.AllRoles = AllowedRoles.ToList();
                return View(input);
            }

            if (!AllowedRoles.Contains(input.SelectedRole))
            {
                ModelState.AddModelError("", "Role không hợp lệ.");
                input.AllRoles = AllowedRoles.ToList();
                return View(input);
            }

            var user = await _userManager.FindByIdAsync(input.UserId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);

            var removeRes = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeRes.Succeeded)
            {
                foreach (var e in removeRes.Errors)
                    ModelState.AddModelError("", e.Description);

                input.AllRoles = AllowedRoles.ToList();
                return View(input);
            }

            var addRes = await _userManager.AddToRoleAsync(user, input.SelectedRole);
            if (!addRes.Succeeded)
            {
                foreach (var e in addRes.Errors)
                    ModelState.AddModelError("", e.Description);

                input.AllRoles = AllowedRoles.ToList();
                return View(input);
            }

            TempData["ok"] = $"Đã cập nhật role cho {user.Email} → {input.SelectedRole}.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // RESET PASSWORD (GET)
        // =========================
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var vm = new AdminResetPasswordVm
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? ""
            };

            return View(vm);
        }

        // =========================
        // RESET PASSWORD (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AdminResetPasswordVm input)
        {
            if (!ModelState.IsValid) return View(input);

            var user = await _userManager.FindByIdAsync(input.UserId);
            if (user == null) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var res = await _userManager.ResetPasswordAsync(user, token, input.NewPassword);

            if (!res.Succeeded)
            {
                foreach (var e in res.Errors)
                    ModelState.AddModelError("", e.Description);

                return View(input);
            }

            TempData["ok"] = $"Đã reset mật khẩu cho {user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // LOCK (GET) - chọn thời gian
        // =========================
        [HttpGet]
        public async Task<IActionResult> Lock(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            // chặn tự khóa
            var currentUserId = _userManager.GetUserId(User);
            if (!string.IsNullOrWhiteSpace(currentUserId) && currentUserId == userId)
            {
                TempData["err"] = "Không thể khóa chính tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            await _userManager.SetLockoutEnabledAsync(user, true);

            var lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
            DateTime? lockUntilLocal = lockoutEnd?.ToLocalTime().DateTime;

            var vm = new AdminLockVm
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? "",
                Mode = (lockUntilLocal.HasValue && lockUntilLocal.Value > DateTime.Now) ? "until" : "days",
                Duration = 7,
                LockUntil = lockUntilLocal
            };

            return View(vm);
        }

        // =========================
        // LOCK (POST) - theo Mode/Duration/LockUntil
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(AdminLockVm input)
        {
            if (string.IsNullOrWhiteSpace(input.UserId)) return NotFound();

            // chặn tự khóa
            var currentUserId = _userManager.GetUserId(User);
            if (!string.IsNullOrWhiteSpace(currentUserId) && currentUserId == input.UserId)
            {
                TempData["err"] = "Không thể khóa chính tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(input.UserId);
            if (user == null) return NotFound();

            await _userManager.SetLockoutEnabledAsync(user, true);

            var mode = (input.Mode ?? "days").Trim().ToLowerInvariant();

            // ===== MỞ KHÓA =====
            if (mode == "unlock")
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["ok"] = $"Đã MỞ KHÓA: {user.Email ?? user.UserName}.";
                return RedirectToAction(nameof(Index));
            }

            DateTimeOffset lockEndUtc;

            // ===== KHÓA ĐẾN THỜI ĐIỂM CỤ THỂ =====
            if (mode == "until")
            {
                if (!input.LockUntil.HasValue)
                {
                    ModelState.AddModelError(nameof(input.LockUntil), "Vui lòng chọn thời gian khóa đến.");
                    input.Email = user.Email ?? user.UserName ?? "";
                    return View(input);
                }

                var local = DateTime.SpecifyKind(input.LockUntil.Value, DateTimeKind.Local);
                lockEndUtc = new DateTimeOffset(local).ToUniversalTime();

                if (lockEndUtc <= DateTimeOffset.UtcNow.AddMinutes(1))
                {
                    ModelState.AddModelError(nameof(input.LockUntil), "Thời gian khóa phải lớn hơn hiện tại.");
                    input.Email = user.Email ?? user.UserName ?? "";
                    return View(input);
                }
            }
            else
            {
                // ===== KHÓA THEO THỜI LƯỢNG =====
                if (!input.Duration.HasValue || input.Duration.Value < 1)
                {
                    ModelState.AddModelError(nameof(input.Duration), "Vui lòng nhập thời lượng >= 1.");
                    input.Email = user.Email ?? user.UserName ?? "";
                    return View(input);
                }

                var d = input.Duration.Value;

                lockEndUtc = mode switch
                {
                    "minutes" => DateTimeOffset.UtcNow.AddMinutes(d),
                    "hours" => DateTimeOffset.UtcNow.AddHours(d),
                    "days" => DateTimeOffset.UtcNow.AddDays(d),
                    _ => DateTimeOffset.UtcNow.AddDays(d)
                };
            }

            await _userManager.SetLockoutEndDateAsync(user, lockEndUtc);

            TempData["ok"] = $"Đã KHÓA: {user.Email ?? user.UserName} đến {lockEndUtc.ToLocalTime():dd/MM/yyyy HH:mm}.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE (GET confirm)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Delete(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            // chặn xóa chính mình
            var currentUserId = _userManager.GetUserId(User);
            if (!string.IsNullOrWhiteSpace(currentUserId) && currentUserId == userId)
            {
                TempData["err"] = "Không thể xóa chính tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Admin"))
            {
                TempData["err"] = "Không cho phép xóa tài khoản Admin.";
                return RedirectToAction(nameof(Index));
            }

            var emp = await _db.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .FirstOrDefaultAsync(e => e.UserId == userId);

            ViewBag.UserId = userId;
            ViewBag.Email = user.Email ?? user.UserName ?? "";
            ViewBag.FullName = emp?.FullName ?? "";
            ViewBag.Department = emp?.Department?.Name ?? "";
            ViewBag.Position = emp?.Position?.Name ?? "";
            ViewBag.RoleText = string.Join(", ", roles);

            return View();
        }

        // =========================
        // DELETE (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            // chặn xóa chính mình
            var currentUserId = _userManager.GetUserId(User);
            if (!string.IsNullOrWhiteSpace(currentUserId) && currentUserId == userId)
            {
                TempData["err"] = "Không thể xóa chính tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Admin"))
            {
                TempData["err"] = "Không cho phép xóa tài khoản Admin.";
                return RedirectToAction(nameof(Index));
            }

            using var tx = await _db.Database.BeginTransactionAsync();

            try
            {
                var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
                if (emp != null)
                {
                    _db.Employees.Remove(emp);
                    await _db.SaveChangesAsync();
                }

                var delRes = await _userManager.DeleteAsync(user);
                if (!delRes.Succeeded)
                {
                    await tx.RollbackAsync();
                    TempData["err"] = "Xóa user thất bại.";
                    return RedirectToAction(nameof(Delete), new { userId });
                }

                await tx.CommitAsync();

                TempData["ok"] = $"Đã xóa user: {user.Email ?? user.UserName}.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await tx.RollbackAsync();
                TempData["err"] = "Xóa thất bại (có thể do dữ liệu liên kết). Hãy dùng Khóa thay vì xóa.";
                return RedirectToAction(nameof(Index));
            }
        }

        // =========================
        // HELPERS
        // =========================
        private async Task LoadDropdowns()
        {
            var depts = await _db.Departments
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Name)
                .ToListAsync();

            var positions = await _db.Positions
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.DepartmentId = new SelectList(depts, "Id", "Name");
            ViewBag.PositionId = new SelectList(positions, "Id", "Name");
            ViewBag.Roles = new SelectList(AllowedRoles);
        }

        private async Task EnsureRolesSeeded()
        {
            foreach (var r in AllowedRoles)
            {
                if (!await _roleManager.RoleExistsAsync(r))
                    await _roleManager.CreateAsync(new IdentityRole(r));
            }
        }
    }
}
