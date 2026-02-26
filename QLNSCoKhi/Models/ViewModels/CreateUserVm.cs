using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.Models.ViewModels
{
    public class CreateUserVm
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Mặc định NV
        public string Role { get; set; } = "NV";
    }
}
