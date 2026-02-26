namespace QLNSCoKhi.ViewModels.AdminUsers
{
    public class AdminUserFilterVm
    {
        public string? Q { get; set; }          // tìm theo Email / Họ tên
        public string? Role { get; set; }       // lọc theo role
        public int? Status { get; set; }        // 0=Hoạt động, 1=Đang khóa
    }
}
