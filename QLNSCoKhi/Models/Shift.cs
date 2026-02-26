using System.ComponentModel.DataAnnotations;

namespace QLNSCoKhi.Models
{
    public class Shift
    {
        public int Id { get; set; }

        [Required, MaxLength(20)]
        public string Code { get; set; } = ""; // CA1, CA2

        [Required, MaxLength(100)]
        public string Name { get; set; } = ""; // Ca sáng, Ca tối

        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}