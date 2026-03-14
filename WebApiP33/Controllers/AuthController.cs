using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Auth;
using WebApiP33.Dtos.Users;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly MongoContext _mongoContext;
    private readonly PasswordService _passwordService;
    private readonly AuthTokenService _authTokenService;
    private readonly UserMapper _userMapper;

    public AuthController(
        MongoContext mongoContext,
        PasswordService passwordService,
        AuthTokenService authTokenService,
        UserMapper userMapper)
    {
        _mongoContext = mongoContext;
        _passwordService = passwordService;
        _authTokenService = authTokenService;
        _userMapper = userMapper;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterRequestDto request)
    {
        var username = request.Username.Trim();
        var nickname = request.Nickname.Trim();
        var email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(nickname))
        {
            return BadRequest(new { message = "Username and nickname are required." });
        }

        var usernameNormalized = username.ToLowerInvariant();
        var emailNormalized = email.ToLowerInvariant();

        var exists = await _mongoContext.Users
            .Find(u => u.UsernameNormalized == usernameNormalized || u.EmailNormalized == emailNormalized)
            .AnyAsync();

        if (exists)
        {
            return Conflict(new { message = "User with this username or email already exists." });
        }

        var user = new User
        {
            Username = username,
            UsernameNormalized = usernameNormalized,
            Nickname = nickname,
            Email = email,
            EmailNormalized = emailNormalized,
            PasswordHash = _passwordService.Hash(request.Password),
            Avatar = BuildAvatarUrl(nickname),
            Bio = string.Empty,
            Theme = "light",
            AccentColor = "#2AABEE",
            Appearance = AppearanceSettings.CreateDefault(),
            Notifications = NotificationSettings.CreateDefault(),
            Privacy = PrivacySettings.CreateDefault(),
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow
        };

        await _mongoContext.Users.InsertOneAsync(user);

        var token = _authTokenService.Create(user);
        _authTokenService.SetAuthCookie(Response, token);

        return Ok(new AuthResponseDto
        {
            User = _userMapper.ToProfile(user)
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        var user = await _mongoContext.Users
            .Find(u => u.UsernameNormalized == login || u.EmailNormalized == login)
            .FirstOrDefaultAsync();

        if (user is null || !_passwordService.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        var update = Builders<User>.Update.Set(u => u.LastSeenAt, DateTime.UtcNow);
        await _mongoContext.Users.UpdateOneAsync(u => u.Id == user.Id, update);
        user.LastSeenAt = DateTime.UtcNow;

        var token = _authTokenService.Create(user);
        _authTokenService.SetAuthCookie(Response, token);

        return Ok(new AuthResponseDto
        {
            User = _userMapper.ToProfile(user)
        });
    }

    [AllowAnonymous]
    [HttpGet("session")]
    public async Task<ActionResult<UserProfileDto?>> Session()
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Ok(null);
        }

        var user = await _mongoContext.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
        if (user is null)
        {
            return Ok(null);
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _mongoContext.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await _mongoContext.Users.UpdateOneAsync(
                u => u.Id == userId,
                Builders<User>.Update.Set(u => u.LastSeenAt, DateTime.UtcNow));
        }

        _authTokenService.ClearAuthCookie(Response);
        return Ok(new { success = true });
    }

    private static string BuildAvatarUrl(string nickname)
    {
        return $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(nickname)}&background=2AABEE&color=fff";
    }
}
