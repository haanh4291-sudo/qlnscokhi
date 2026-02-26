using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserCreateVm
    {
    

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password không được để trống")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "123456";

      
        [Required(ErrorMessage = "Vui lòng chọn role")]
        public string SelectedRole { get; set; } = "NV";



        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(150, ErrorMessage = "Họ tên tối đa 150 ký tự")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Mã nhân viên tối đa 20 ký tự")]
        public string? EmployeeCode { get; set; }

        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
