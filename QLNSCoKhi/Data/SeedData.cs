using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Data
{
    public static class SeedData
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            // 5 vai trò
            string[] roles = { "Admin", "HR", "CB", "QD", "NV" };

            foreach (var r in roles)
            {
                if (!await roleManager.RoleExistsAsync(r))
                    await roleManager.CreateAsync(new IdentityRole(r));
            }

            // Admin mặc định
            var adminEmail = "minhgiaha@gmail.com";
            var adminPass = "admin12345";

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(admin, adminPass);
                if (!createResult.Succeeded)
                    throw new Exception(string.Join("; ", createResult.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        public static async Task SeedShiftsAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var seeds = new List<Shift>
              {
                  new Shift
                  {
                      Code = "CA1",
                      Name = "Ca sáng",
                      StartTime = new TimeOnly(8, 0),
                      EndTime = new TimeOnly(12, 0),
                      IsActive = true,
                      CreatedAt = DateTime.UtcNow
                  },
                  new Shift
                  {
                      Code = "CA2",
                      Name = "Ca chiều",
                      StartTime = new TimeOnly(13, 0),
                      EndTime = new TimeOnly(17, 0),
                      IsActive = true,
                      CreatedAt = DateTime.UtcNow
                  },
                  new Shift
                  {
                      Code = "CA3",
                      Name = "Ca tối",
                      StartTime = new TimeOnly(18, 0),
                      EndTime = new TimeOnly(22, 0),
                      IsActive = true,
                      CreatedAt = DateTime.UtcNow
                  }
              };

            var existingCodes = await db.Shifts
                .Select(s => s.Code)
                .ToListAsync();

            var toAdd = seeds
                .Where(s => !existingCodes.Contains(s.Code))
                .ToList();

            if (toAdd.Count > 0)
            {
                db.Shifts.AddRange(toAdd);
                await db.SaveChangesAsync();
            }
        }
    }
}
