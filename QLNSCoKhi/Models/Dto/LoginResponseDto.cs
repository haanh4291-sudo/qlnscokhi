namespace QLNSCoKhi.Models.Dto;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = "";
    public int ExpiresInSeconds { get; set; }
    public string UserName { get; set; } = "";
    public List<string> Roles { get; set; } = new();
}
