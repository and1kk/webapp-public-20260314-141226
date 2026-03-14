using WebApiP33.Dtos.Users;

namespace WebApiP33.Dtos.Auth;

public sealed class AuthResponseDto
{
    public UserProfileDto User { get; set; } = new();
}
