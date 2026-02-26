using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Data;

namespace QLNSCoKhi.Controllers.Api
{
    [Route("api/hr-users")]
    [ApiController]
    [Authorize(Roles = "HR")]
    public class HrUsersApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public HrUsersApiController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET: /api/hr-users?query=abc
        // Trả về user chưa có Employee, search theo email/userName
        [HttpGet]
        public async Task<IActionResult> Search(string? query, int take = 20)
        {
            query = (query ?? "").Trim();
            take = Math.Clamp(take, 5, 50);

            // lấy những userId đã có hồ sơ nhân viên
            var employeeUserIds = _db.Employees.AsNoTracking().Select(e => e.UserId);

            var usersQ = _userManager.Users.AsNoTracking()
                .Where(u => !employeeUserIds.Contains(u.Id));

            if (!string.IsNullOrWhiteSpace(query))
            {
                usersQ = usersQ.Where(u =>
                    (u.Email != null && u.Email.Contains(query)) ||
                    (u.UserName != null && u.UserName.Contains(query)));
            }

            var data = await usersQ
                .OrderBy(u => u.Email)
                .Take(take)
                .Select(u => new
                {
                    id = u.Id,
                    email = u.Email ?? u.UserName ?? "",
                    userName = u.UserName ?? ""
                })
                .ToListAsync();

            return Ok(new { ok = true, data });
        }
    }
}