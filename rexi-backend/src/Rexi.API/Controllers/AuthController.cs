using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Rexi.API.Infrastructure;
using Rexi.Application.Auth.Commands;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Auth.Queries;
using Rexi.Infrastructure.Identity;

namespace Rexi.API.Controllers;

/// <summary>Sesión: ingresar, renovar, salir y recuperar la contraseña (E06 › CU-1.06.05).</summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(ISender sender, IOptions<JwtOptions> jwt, IWebHostEnvironment env) : ControllerBase
{
    public const string RefreshCookie = "rexi_refresh";

    /// <summary>Respuesta de sesión. El token de refresco no va aquí: viaja en la cookie httpOnly.</summary>
    public sealed record SessionResponse(string AccessToken, DateTimeOffset ExpiresAt, UserProfileDto User);
    public sealed record LoginRequest(string Email, string Password);
    public sealed record FirstPasswordRequest(string Email, string Password, string NewPassword);
    public sealed record PinLoginRequest(string Username, string Pin);
    public sealed record FirstPinRequest(string Username, string Pin, string NewPin);
    public sealed record EmailRequest(string Email);
    public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public sealed record UpdateProfileRequest(string FullName, string Email, string? CurrentPassword);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new LoginCommand(body.Email, body.Password), ct);
        return result.IsSuccess ? Session(result.Value!) : this.ToProblem(result.Error!);
    }

    /// <summary>Primer ingreso: cambia la contraseña temporal por la propia y deja la sesión abierta.</summary>
    [HttpPost("first-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> FirstPassword(FirstPasswordRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new FirstPasswordCommand(body.Email, body.Password, body.NewPassword), ct);
        return result.IsSuccess ? Session(result.Value!) : this.ToProblem(result.Error!);
    }

    /// <summary>Portería: ingresar con usuario y PIN (E09 › CU-1.09.09).</summary>
    [HttpPost("pin")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> PinLogin(PinLoginRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new PinLoginCommand(body.Username, body.Pin), ct);
        return result.IsSuccess ? Session(result.Value!) : this.ToProblem(result.Error!);
    }

    /// <summary>Portería, primer ingreso: cambia el PIN temporal por uno propio y deja la sesión abierta.</summary>
    [HttpPost("first-pin")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> FirstPin(FirstPinRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new FirstPinCommand(body.Username, body.Pin, body.NewPin), ct);
        return result.IsSuccess ? Session(result.Value!) : this.ToProblem(result.Error!);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var result = await sender.Send(new RefreshTokenCommand(Request.Cookies[RefreshCookie]), ct);
        if (result.IsSuccess) return Session(result.Value!);
        ClearCookie();
        return this.ToProblem(result.Error!);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await sender.Send(new LogoutCommand(Request.Cookies[RefreshCookie]), ct);
        ClearCookie();
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(EmailRequest body, CancellationToken ct)
    {
        await sender.Send(new ForgotPasswordCommand(body.Email), ct);
        return Ok(new { message = "Si el correo está registrado, te enviamos un enlace para crear una contraseña nueva." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new ResetPasswordCommand(body.Email, body.Token, body.NewPassword), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new ChangePasswordCommand(body.CurrentPassword, body.NewPassword), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await sender.Send(new GetMeQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Edita el nombre y el correo de ingreso de quien tiene la sesión. Cambiar el correo pide la contraseña actual.</summary>
    [HttpPut("me")]
    [Authorize]
    [EnableRateLimiting("auth")]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateProfileCommand(body.FullName, body.Email, body.CurrentPassword), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private OkObjectResult Session(AuthSession session)
    {
        Response.Cookies.Append(RefreshCookie, session.RefreshToken, CookieOptions(DateTimeOffset.UtcNow.AddDays(jwt.Value.RefreshExpiresInDays)));
        return Ok(new SessionResponse(session.AccessToken, session.ExpiresAt, session.User));
    }

    private void ClearCookie() => Response.Cookies.Delete(RefreshCookie, CookieOptions(null));

    private CookieOptions CookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        // localhost cuenta como contexto seguro; en cualquier otro entorno la cookie solo viaja por HTTPS.
        Secure = !env.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth",
        Expires = expires,
        IsEssential = true,
    };
}
