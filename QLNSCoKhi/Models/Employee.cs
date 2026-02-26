using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace QLNSCoKhi.Models
{
    public class Employee
    {
        public int Id { get; set; }

        // Link 1-1 đến IdentityUser
        [Required]
        public string UserId { get; set; } = default!;
        public IdentityUser? User { get; set; }

        [Required, StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        // Mã nhân viên (không trùng, cho phép null)
        [StringLength(20)]
        public string? EmployeeCode { get; set; }

        // SĐT (không bắt buộc)
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        // Ngày sinh (không bắt buộc)
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        // Ảnh đại diện (lưu đường dẫn file, VD: /uploads/avatars/abc.png)
        [StringLength(255)]
        public string? AvatarPath { get; set; }

        // FK phòng ban
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        // FK chức vụ
        public int? PositionId { get; set; }
        public Position? Position { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
