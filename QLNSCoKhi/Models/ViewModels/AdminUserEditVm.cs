using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserEditVm
    {
        [Required]
        public string UserId { get; set; } = default!;

        public string Email { get; set; } = "";

        [Required, StringLength(150)]
        public string FullName { get; set; } = "";

        [StringLength(20)]
        public string? EmployeeCode { get; set; }

        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
