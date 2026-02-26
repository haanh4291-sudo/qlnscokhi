using System;
using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.Employees
{
    public class EmployeeUpsertVm
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn User")]
        public string UserId { get; set; } = "";

        [Required, StringLength(150)]
        public string FullName { get; set; } = "";

        [StringLength(20)]
        public string? EmployeeCode { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(255)]
        public string? AvatarPath { get; set; }

        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
