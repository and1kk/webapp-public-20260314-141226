using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using WebApiP33.Configuration;
using WebApiP33.Models;

namespace WebApiP33.Services;

public sealed class AuthTokenService
{
    public const string CookieName = "chat_access_token";

    private readonly JwtSettings _jwtSettings;
    private readonly IWebHostEnvironment _hostEnvironment;

    public AuthTokenService(IOptions<JwtSettings> jwtOptions, IWebHostEnvironment hostEnvironment)
    {
        _jwtSettings = jwtOptions.Value;
        _hostEnvironment = hostEnvironment;
    }

    public string Create(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new("nickname", user.Nickname)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey)),
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddHours(_jwtSettings.ExpiresHours);
        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void SetAuthCookie(HttpResponse response, string token)
    {
        response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_hostEnvironment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromHours(_jwtSettings.ExpiresHours),
            IsEssential = true,
            Path = "/"
        });
    }

    public void ClearAuthCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_hostEnvironment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Path = "/"
        });
    }
}
