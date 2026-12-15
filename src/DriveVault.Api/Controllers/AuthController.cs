using System.Security.Claims;
using DriveVault.Api.Extensions;
using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Auth;
using DriveVault.Business.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DriveVault.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IAuthService authService,
    IOptions<GoogleAuthOptions> googleOptions) : ControllerBase
{
    [HttpGet("config")]
    [AllowAnonymous]
    public ActionResult<AuthConfigDto> GetConfig() => Ok(authService.GetAuthConfig());

    [HttpPost("demo-login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<UserProfileDto>> DemoLogin([FromBody] DemoLoginDto? dto, CancellationToken ct)
    {
        var profile = await authService.LoginDemoAsync(dto, ct);
        await SignInCookieAsync(profile);
        return Ok(profile);
    }

    [HttpGet("google/login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public IActionResult GoogleLogin()
    {
        var authUrl = authService.BuildGoogleLoginUrl();
        return Redirect(authUrl);
    }

    [HttpGet("google/callback")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken ct)
    {
        var baseUrl = googleOptions.Value.PublicBaseUrl.TrimEnd('/');
        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
        {
            return Redirect($"{baseUrl}/?authError={Uri.EscapeDataString(error ?? "oauth_cancelled")}");
        }

        var profile = await authService.CompleteGoogleLoginAsync(code, state, ct);
        await SignInCookieAsync(profile);
        return Redirect($"{baseUrl}/");
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken ct)
    {
        var profile = await authService.GetProfileAsync(User.GetUserId(), ct);
        return Ok(profile);
    }

    [HttpPost("vault/setup")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> SetupVault([FromBody] SetupVaultDto dto, CancellationToken ct)
    {
        var profile = await authService.SetupVaultAsync(User.GetUserId(), dto, ct);
        return Ok(profile);
    }

    [HttpPut("vault/password")]
    [Authorize]
    public async Task<IActionResult> ChangeVaultPassword([FromBody] ChangeVaultPasswordDto dto, CancellationToken ct)
    {
        await authService.ChangeVaultPasswordAsync(User.GetUserId(), dto, ct);
        return NoContent();
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private Task SignInCookieAsync(UserProfileDto profile)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, profile.Id.ToString()),
            new(ClaimTypes.Email, profile.Email),
            new(ClaimTypes.Name, profile.DisplayName)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });
    }
}
