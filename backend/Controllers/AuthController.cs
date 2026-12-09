using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(
    UserManager<Account> users,
    SignInManager<Account> signIn,
    IAntiforgery antiforgery) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [EnableRateLimiting("CredentialAttempts")]
    [ValidateAntiForgeryToken]
    [HttpPost("register")]
    public async Task<IActionResult> Register(Credentials request)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Conflict();

        var email = request.Email.Trim();
        var account = new Account { UserName = email, Email = email };
        var result = await users.CreateAsync(account, request.Password);
        if (!result.Succeeded)
        {
            var passwordErrors = result.Errors
                .Where(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                .Select(error => error.Description).ToArray();
            if (passwordErrors.Length > 0)
                return BadRequest(new { errors = passwordErrors });

            return BadRequest(new { errors = new[] { "Registration could not be completed with these details." } });
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [AllowAnonymous]
    [EnableRateLimiting("CredentialAttempts")]
    [ValidateAntiForgeryToken]
    [HttpPost("login")]
    public async Task<IActionResult> Login(Credentials request)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Conflict();

        var result = await signIn.PasswordSignInAsync(
            request.Email.Trim(), request.Password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? NoContent() : Unauthorized();
    }

    [ValidateAntiForgeryToken]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var account = await users.GetUserAsync(User);
        return account is null ? Unauthorized() : Ok(new CurrentAccount(account.Id, account.Email!));
    }

    public sealed record Credentials(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(128)] string Password);

    public sealed record CurrentAccount(Guid Id, string Email);
}
