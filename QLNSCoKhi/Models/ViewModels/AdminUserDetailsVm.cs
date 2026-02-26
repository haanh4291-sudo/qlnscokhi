namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserDetailsVm
    {
        public string UserId { get; set; } = "";
        public string Email { get; set; } = "";
        public bool EmailConfirmed { get; set; }

        public string RoleText { get; set; } = "";

        public string FullName { get; set; } = "";
        public string? EmployeeCode { get; set; }

        public string DepartmentName { get; set; } = "";
        public string PositionName { get; set; } = "";

        public bool IsActive { get; set; }

        public bool IsLockedOut { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
    }
}
