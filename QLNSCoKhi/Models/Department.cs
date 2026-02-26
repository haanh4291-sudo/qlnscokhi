using System;
using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã phòng ban không được để trống")]
        [StringLength(20, ErrorMessage = "Mã phòng ban tối đa 20 ký tự")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên phòng ban không được để trống")]
        [StringLength(100, ErrorMessage = "Tên phòng ban tối đa 100 ký tự")]
        public string Name { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "Mô tả tối đa 250 ký tự")]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }
    }
}