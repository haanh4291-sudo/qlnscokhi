using Microsoft.AspNetCore.Mvc.Rendering;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserIndexVm
    {
        public List<AdminUserListVm> Users { get; set; } = new();
        public AdminUserFilterVm Filter { get; set; } = new();

        public List<SelectListItem> RoleOptions { get; set; } = new();
        public List<SelectListItem> StatusOptions { get; set; } = new();
    }
}
