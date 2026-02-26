using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers
{
    
    [Authorize]
    public class DepartmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public DepartmentsController(ApplicationDbContext db) => _db = db;

        // =========================
        // INDEX (All logged-in)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _db.Departments
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .ToListAsync();

            return View(list);
        }

        // =========================
        // DETAILS (All logged-in)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var dept = await _db.Departments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dept == null) return NotFound();

            ViewBag.EmployeeCount = await _db.Employees.CountAsync(e => e.DepartmentId == id);

            return View(dept);
        }

        // =========================
        // CREATE (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public IActionResult Create()
            => View(new Department { IsActive = true });

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department input)
        {
            if (!ModelState.IsValid) return View(input);

            input.Name = (input.Name ?? "").Trim();
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                ModelState.AddModelError(nameof(Department.Name), "Tên phòng ban không được để trống.");
                return View(input);
            }

            var exists = await _db.Departments.AnyAsync(d => d.Name == input.Name);
            if (exists)
            {
                ModelState.AddModelError(nameof(Department.Name), "Tên phòng ban đã tồn tại.");
                return View(input);
            }

            input.CreatedAt = DateTime.UtcNow;

            _db.Departments.Add(input);
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã thêm phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var dept = await _db.Departments.FindAsync(id);
            if (dept == null) return NotFound();
            return View(dept);
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Department input)
        {
            if (!ModelState.IsValid) return View(input);

            var dept = await _db.Departments.FindAsync(input.Id);
            if (dept == null) return NotFound();

            var name = (input.Name ?? "").Trim();
            var desc = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError(nameof(Department.Name), "Tên phòng ban không được để trống.");
                return View(input);
            }

            var exists = await _db.Departments.AnyAsync(d => d.Name == name && d.Id != input.Id);
            if (exists)
            {
                ModelState.AddModelError(nameof(Department.Name), "Tên phòng ban đã tồn tại.");
                return View(input);
            }

            dept.Name = name;
            dept.Description = desc;
            dept.IsActive = input.IsActive;

            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã cập nhật phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE (HR only) - Confirm page
        // (Thực chất là "Ngừng" = soft delete)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var dept = await _db.Departments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dept == null) return NotFound();

            ViewBag.EmployeeCount = await _db.Employees.CountAsync(e => e.DepartmentId == id);

            return View(dept);
        }

        // =========================
        // DELETE (HR only) - POST
        // ✅ XÓA MỀM: IsActive=false
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var dept = await _db.Departments.FindAsync(id);
            if (dept == null) return NotFound();

            var used = await _db.Employees.AnyAsync(e => e.DepartmentId == id);
            if (used)
            {
                TempData["err"] = "Không thể ngừng phòng ban vì đang có nhân viên thuộc phòng ban này. Hãy chuyển nhân viên sang phòng ban khác trước.";
                return RedirectToAction(nameof(Index));
            }

            if (!dept.IsActive)
            {
                TempData["ok"] = "Phòng ban đã ở trạng thái NGỪNG.";
                return RedirectToAction(nameof(Index));
            }

            dept.IsActive = false;
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã chuyển phòng ban sang trạng thái NGỪNG (IsActive = false).";
            return RedirectToAction(nameof(Index));
        }
    }
}
