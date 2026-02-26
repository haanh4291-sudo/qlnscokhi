namespace QLNSCoKhi.Models.Dto;

public class LoginRequestDto
{
    // Cho phép nhập email hoặc username 
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
}
