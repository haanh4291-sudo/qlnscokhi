using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminEditRoleVm
    {
        public string UserId { get; set; } = default!;
        public string Email { get; set; } = default!;

        [Required]
        public string SelectedRole { get; set; } = "NV";

        public List<string> AllRoles { get; set; } = new();
    }
}
