using System;
using System.Collections.Generic;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserListVm
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }

        public IList<string> Roles { get; set; } = new List<string>();

        public string FullName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string PositionName { get; set; } = string.Empty;

      
        public bool IsLockedOut { get; set; }
        public string? LockoutEndLocal { get; set; } // hiển thị text luôn cho dễ
    }
}
