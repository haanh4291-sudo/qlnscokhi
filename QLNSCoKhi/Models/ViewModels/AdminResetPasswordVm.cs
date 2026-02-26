using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminResetPasswordVm
    {
        public string UserId { get; set; } = default!;
        public string Email { get; set; } = default!;

        [Required, StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "123456";
    }
}
