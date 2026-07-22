namespace TodoApi.Shared.Common.Request;

public class LoginRequest
{
    public string user { get; set; } = default!;
    public string password { get; set; } = default!;
}