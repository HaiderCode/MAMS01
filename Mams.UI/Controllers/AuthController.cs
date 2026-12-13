using Mams.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Mams.UI.Controllers;

[Route("api/[controller]")]
public sealed class AuthController(IAuthService authService) : Controller
{
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        [FromForm] string? email,
        [FromForm] string? password,
        [FromForm] bool rememberMe,
        [FromForm] string? returnUrl,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Redirect("/login?error=missing");

        var result = await authService.SignInAsync(email, password, rememberMe, ct);

        if (result.MaxUsersReached)
            return Redirect("/login?error=maxusers");

        if (result.LockedOut)
            return Redirect($"/login?error=locked&mins={result.LockoutMinutesRemaining}");

        if (result.PendingApproval)
            return Redirect("/login?error=pending");

        if (result.AccountInactive)
            return Redirect("/login?error=inactive");

        if (result.InvalidCredentials)
            return Redirect("/login?error=invalid");

        if (result.Success)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return Redirect("/");
        }

        return Redirect("/login?error=unknown");
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await authService.SignOutAsync();
        return Redirect("/login?loggedOut=true");
    }
}
