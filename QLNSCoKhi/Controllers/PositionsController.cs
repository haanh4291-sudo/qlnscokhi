using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Controllers
{
    // ai cũng xem được danh sách và chi tiết chức vụ, nhưng chỉ HR mới được tạo/sửa/ngừng/mở lại/xóa hẳn
    [Authorize]
    public class PositionsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PositionsController(ApplicationDbContext db) => _db = db;

        // =========================
        // INDEX (Auth)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _db.Positions
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync();

            return View(list);
        }

        // =========================
        // DETAILS (Auth)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var pos = await _db.Positions
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (pos == null) return NotFound();

            ViewBag.EmployeeCount = await _db.Employees.CountAsync(e => e.PositionId == id);

            return View(pos);
        }

        // =========================
        // CREATE (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public IActionResult Create()
            => View(new Position { IsActive = true });

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Position input)
        {
            if (!ModelState.IsValid) return View(input);

            input.Name = (input.Name ?? "").Trim();
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                ModelState.AddModelError(nameof(Position.Name), "Tên chức vụ không được để trống.");
                return View(input);
            }

            var exists = await _db.Positions.AnyAsync(p => p.Name == input.Name);
            if (exists)
            {
                ModelState.AddModelError(nameof(Position.Name), "Tên chức vụ đã tồn tại.");
                return View(input);
            }

            input.CreatedAt = DateTime.UtcNow;

            _db.Positions.Add(input);
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã thêm chức vụ.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT (HR only)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var pos = await _db.Positions.FindAsync(id);
            if (pos == null) return NotFound();
            return View(pos);
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Position input)
        {
            if (!ModelState.IsValid) return View(input);

            var pos = await _db.Positions.FindAsync(input.Id);
            if (pos == null) return NotFound();

            var name = (input.Name ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError(nameof(Position.Name), "Tên chức vụ không được để trống.");
                return View(input);
            }

            var exists = await _db.Positions.AnyAsync(p => p.Name == name && p.Id != input.Id);
            if (exists)
            {
                ModelState.AddModelError(nameof(Position.Name), "Tên chức vụ đã tồn tại.");
                return View(input);
            }

            pos.Name = name;
            pos.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
            pos.IsActive = input.IsActive;

            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã cập nhật chức vụ.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE (HR only) - Confirm page
        // (Ở dự án bạn: Delete = NGỪNG)
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var pos = await _db.Positions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pos == null) return NotFound();

            ViewBag.EmployeeCount = await _db.Employees.CountAsync(e => e.PositionId == id);

            return View(pos);
        }

        // =========================
        // DELETE (HR only) - POST
        // ✅ NGỪNG (soft delete): IsActive=false
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pos = await _db.Positions.FindAsync(id);
            if (pos == null) return NotFound();

            // chặn ngừng nếu đang có nhân viên thuộc chức vụ
            var used = await _db.Employees.AnyAsync(e => e.PositionId == id);
            if (used)
            {
                TempData["err"] = "Không thể ngừng chức vụ vì đang có nhân viên thuộc chức vụ này. Hãy chuyển nhân viên sang chức vụ khác trước.";
                return RedirectToAction(nameof(Index));
            }

            if (!pos.IsActive)
            {
                TempData["ok"] = "Chức vụ đã ở trạng thái NGỪNG.";
                return RedirectToAction(nameof(Index));
            }

            pos.IsActive = false;
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã chuyển chức vụ sang trạng thái NGỪNG (IsActive = false).";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // ✅ ACTIVATE (HR only) - MỞ LẠI
        // POST: /Positions/Activate/{id}
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            var pos = await _db.Positions.FindAsync(id);
            if (pos == null) return NotFound();

            if (pos.IsActive)
            {
                TempData["ok"] = "Chức vụ đang HOẠT ĐỘNG.";
                return RedirectToAction(nameof(Index));
            }

            pos.IsActive = true;
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã MỞ LẠI chức vụ (IsActive = true).";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // ✅ HARD DELETE (HR only) - XÓA HẲN KHỎI DB
        // GET confirm page
        // /Positions/HardDelete/{id}
        // =========================
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> HardDelete(int id)
        {
            var pos = await _db.Positions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pos == null) return NotFound();

            ViewBag.EmployeeCount = await _db.Employees.CountAsync(e => e.PositionId == id);
            return View(pos); // tạo Views/Positions/HardDelete.cshtml (mình gửi mẫu dưới)
        }

        // =========================
        // ✅ HARD DELETE (HR only) - POST
        // /Positions/HardDelete/{id}
        // =========================
        [Authorize(Roles = "HR")]
        [HttpPost, ActionName("HardDelete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDeleteConfirmed(int id)
        {
            var pos = await _db.Positions.FindAsync(id);
            if (pos == null) return NotFound();

            // chỉ cho xóa hẳn khi đã NGỪNG
            if (pos.IsActive)
            {
                TempData["err"] = "Hãy NGỪNG chức vụ trước khi xóa hẳn.";
                return RedirectToAction(nameof(Index));
            }

            // chặn xóa nếu đang có nhân viên dùng
            var used = await _db.Employees.AnyAsync(e => e.PositionId == id);
            if (used)
            {
                TempData["err"] = "Không thể xóa hẳn vì đang có nhân viên thuộc chức vụ này.";
                return RedirectToAction(nameof(Index));
            }

            _db.Positions.Remove(pos);
            await _db.SaveChangesAsync();

            TempData["ok"] = "Đã XÓA HẲN chức vụ.";
            return RedirectToAction(nameof(Index));
        }
    }
}