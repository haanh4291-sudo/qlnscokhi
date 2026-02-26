using System;
using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminLockVm
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        // "minutes", "hours", "days", "until", "unlock"
        [Required]
        public string Mode { get; set; } = "days";

        // Dùng cho minutes/hours/days
        [Range(1, 3650, ErrorMessage = "Giá trị phải >= 1")]
        public int? Duration { get; set; }

        // Dùng cho until (khóa đến thời điểm)
        [DataType(DataType.DateTime)]
        public DateTime? LockUntil { get; set; }
    }
}
