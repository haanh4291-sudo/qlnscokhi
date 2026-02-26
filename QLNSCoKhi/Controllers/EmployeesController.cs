using System;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers
{
    // ✅ HR quản trị hồ sơ nhân viên
    // ✅ Admin/CB/QD chỉ xem (Index/Details)
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        // “cấp cao hơn NV” được xem danh sách/chi tiết
        private const string ViewRoles = "Admin,HR,CB,QD";

        public EmployeesController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // =========================
        // INDEX (Admin/HR/CB/QD) - Search/Filter
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> Index(string? q, int? deptId, int? posId, bool? active)
        {
            q = (q ?? "").Trim();

            var query = _db.Employees
                .AsNoTracking()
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
                .ToListAsync();

            await LoadDropdowns(deptId, posId);

            ViewBag.Q = q;
            ViewBag.Active = active;
            ViewBag.DeptId = deptId;
            ViewBag.PosId = posId;

            return View(list);
        }

        // =========================
        // DETAILS (Admin/HR/CB/QD)
        // =========================
        [Authorize(Roles = ViewRoles)]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var emp = await _db.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (emp == null) return NotFound();

            return View(emp);
        }

        // =========================
        // CREATE (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            await LoadUsersDropdown(selectedUserId: null);

            return View(new Employee
            {
                IsActive = true
            });
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee input)
        {
            await LoadDropdowns(input.DepartmentId, input.PositionId);
            await LoadUsersDropdown(selectedUserId: input.UserId);

            if (!ModelState.IsValid) return View(input);

            input.UserId = (input.UserId ?? "").Trim();
            input.FullName = (input.FullName ?? "").Trim();
            input.EmployeeCode = string.IsNullOrWhiteSpace(input.EmployeeCode) ? null : input.EmployeeCode.Trim();
            input.PhoneNumber = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();
            input.AvatarPath = string.IsNullOrWhiteSpace(input.AvatarPath) ? null : input.AvatarPath.Trim();

            if (string.IsNullOrWhiteSpace(input.UserId))
            {
                ModelState.AddModelError(nameof(Employee.UserId), "Vui lòng chọn User.");
                return View(input);
            }

            if (string.IsNullOrWhiteSpace(input.FullName))
            {
                ModelState.AddModelError(nameof(Employee.FullName), "Họ tên không được để trống.");
                return View(input);
            }

            var user = await _userManager.FindByIdAsync(input.UserId);
            if (user == null)
            {
                ModelState.AddModelError(nameof(Employee.UserId), "User không tồn tại.");
                return View(input);
            }

            var already = await _db.Employees.AnyAsync(e => e.UserId == input.UserId);
            if (already)
            {
                ModelState.AddModelError(nameof(Employee.UserId), "User này đã có hồ sơ nhân viên.");
                return View(input);
            }

            if (!string.IsNullOrWhiteSpace(input.EmployeeCode))
            {
                var codeExists = await _db.Employees.AnyAsync(e => e.EmployeeCode == input.EmployeeCode);
                if (codeExists)
                {
                    ModelState.AddModelError(nameof(Employee.EmployeeCode), "Mã nhân viên đã tồn tại.");
                    return View(input);
                }
            }

            if (input.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == input.DepartmentId.Value && d.IsActive);
                if (!deptOk)
                {
                    ModelState.AddModelError(nameof(Employee.DepartmentId), "Phòng ban không hợp lệ hoặc đã ngừng.");
                    return View(input);
                }
            }

            if (input.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == input.PositionId.Value && p.IsActive);
                if (!posOk)
                {
                    ModelState.AddModelError(nameof(Employee.PositionId), "Chức vụ không hợp lệ hoặc đã ngừng.");
                    return View(input);
                }
            }

            input.CreatedAt = DateTime.UtcNow;

            _db.Employees.Add(input);
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã tạo hồ sơ nhân viên.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var emp = await _db.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            await LoadDropdowns(emp.DepartmentId, emp.PositionId);

            var user = await _userManager.FindByIdAsync(emp.UserId);
            ViewBag.UserEmail = user?.Email ?? user?.UserName ?? "";

            return View(emp);
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Employee input)
        {
            await LoadDropdowns(input.DepartmentId, input.PositionId);

            if (!ModelState.IsValid) return View(input);

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.Id == input.Id);
            if (emp == null) return NotFound();

            var fullName = (input.FullName ?? "").Trim();
            var employeeCode = string.IsNullOrWhiteSpace(input.EmployeeCode) ? null : input.EmployeeCode.Trim();
            var phone = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();
            var avatar = string.IsNullOrWhiteSpace(input.AvatarPath) ? null : input.AvatarPath.Trim();
            var dob = input.DateOfBirth;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ModelState.AddModelError(nameof(Employee.FullName), "Họ tên không được để trống.");
                return View(input);
            }

            if (!string.IsNullOrWhiteSpace(employeeCode))
            {
                var codeExists = await _db.Employees.AnyAsync(e => e.EmployeeCode == employeeCode && e.Id != emp.Id);
                if (codeExists)
                {
                    ModelState.AddModelError(nameof(Employee.EmployeeCode), "Mã nhân viên đã tồn tại.");
                    return View(input);
                }
            }

            if (input.DepartmentId.HasValue)
            {
                var deptOk = await _db.Departments.AnyAsync(d => d.Id == input.DepartmentId.Value && d.IsActive);
                if (!deptOk)
                {
                    ModelState.AddModelError(nameof(Employee.DepartmentId), "Phòng ban không hợp lệ hoặc đã ngừng.");
                    return View(input);
                }
            }

            if (input.PositionId.HasValue)
            {
                var posOk = await _db.Positions.AnyAsync(p => p.Id == input.PositionId.Value && p.IsActive);
                if (!posOk)
                {
                    ModelState.AddModelError(nameof(Employee.PositionId), "Chức vụ không hợp lệ hoặc đã ngừng.");
                    return View(input);
                }
            }

            emp.FullName = fullName;
            emp.EmployeeCode = employeeCode;
            emp.PhoneNumber = phone;
            emp.DateOfBirth = dob;
            emp.AvatarPath = avatar;
            emp.DepartmentId = input.DepartmentId;
            emp.PositionId = input.PositionId;
            emp.IsActive = input.IsActive;

            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã cập nhật hồ sơ nhân viên.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DEACTIVATE (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var emp = await _db.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            if (!emp.IsActive)
            {
                TempData["ok"] = "Hồ sơ đã ở trạng thái NGỪNG.";
                return RedirectToAction(nameof(Index));
            }

            emp.IsActive = false;
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã ngừng hoạt động hồ sơ (IsActive=false).";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // ✅ UPLOAD AVATAR (User tự upload avatar của mình)
        // POST: /Employees/UploadMyAvatar
        // =========================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMyAvatar(IFormFile avatar, string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
            if (emp == null)
            {
                TempData["err"] = "Bạn chưa có hồ sơ nhân viên để cập nhật avatar.";
                return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
            }

            if (avatar == null || avatar.Length == 0)
            {
                TempData["err"] = "Vui lòng chọn ảnh.";
                return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
            }

            const long maxBytes = 2 * 1024 * 1024; // 2MB
            if (avatar.Length > maxBytes)
            {
                TempData["err"] = "Ảnh quá lớn (tối đa 2MB).";
                return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
            }

            var ext = Path.GetExtension(avatar.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(ext))
            {
                TempData["err"] = "Chỉ hỗ trợ ảnh .jpg/.jpeg/.png/.webp";
                return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
            }

            // wwwroot/uploads/avatars
            var webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var folder = Path.Combine(webRoot, "uploads", "avatars");
            Directory.CreateDirectory(folder);

            var fileName = $"{userId}_{DateTime.UtcNow:yyyyMMddHHmmssfff}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            using (var fs = new FileStream(fullPath, FileMode.Create))
            {
                await avatar.CopyToAsync(fs);
            }

            // xóa ảnh cũ
            if (!string.IsNullOrWhiteSpace(emp.AvatarPath))
            {
                var oldRel = emp.AvatarPath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString());
                var oldFull = Path.Combine(webRoot, oldRel);
                if (System.IO.File.Exists(oldFull))
                {
                    try { System.IO.File.Delete(oldFull); } catch { }
                }
            }

            emp.AvatarPath = $"/uploads/avatars/{fileName}";
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã cập nhật avatar.";
            return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
        }

        // =========================
        // ✅ REMOVE AVATAR (User tự xoá avatar)
        // POST: /Employees/RemoveMyAvatar
        // =========================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMyAvatar(string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
            if (emp == null)
            {
                TempData["err"] = "Bạn chưa có hồ sơ nhân viên.";
                return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
            }

            if (!string.IsNullOrWhiteSpace(emp.AvatarPath))
            {
                var webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var oldRel = emp.AvatarPath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString());
                var oldFull = Path.Combine(webRoot, oldRel);
                if (System.IO.File.Exists(oldFull))
                {
                    try { System.IO.File.Delete(oldFull); } catch { }
                }
            }

            emp.AvatarPath = null;
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã xóa avatar.";
            return Redirect(returnUrl ?? Url.Action("Index", "Home")!);
        }

        // =========================
        // HELPERS
        // =========================
        private async Task LoadDropdowns(int? deptSelected = null, int? posSelected = null)
        {
            var depts = await _db.Departments
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Name)
                .ToListAsync();

            var poss = await _db.Positions
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.DepartmentId = new SelectList(depts, "Id", "Name", deptSelected);
            ViewBag.PositionId = new SelectList(poss, "Id", "Name", posSelected);
        }

        private async Task LoadUsersDropdown(string? selectedUserId)
        {
            var usedUserIds = await _db.Employees
                .AsNoTracking()
                .Select(e => e.UserId)
                .ToListAsync();

            var usersNoEmployee = await _userManager.Users
                .AsNoTracking()
                .Where(u => !usedUserIds.Contains(u.Id))
                .OrderBy(u => u.Email)
                .Take(300)
                .ToListAsync();

            ViewBag.Users = new SelectList(usersNoEmployee, "Id", "Email", selectedUserId);
        }
    }
}