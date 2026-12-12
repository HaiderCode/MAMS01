// AuthController.cs
using Mams.Core.Dtos;
using Mams.Service.Interfaces;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Mams.UI.Controllers;

[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] LoginRequestDto request, [FromForm] string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return Redirect("/login?error=missing");

        if (!ModelState.IsValid)
            return Redirect("/login?error=invalid");

        var result = await authService.SignInAsync(request.Email, request.Password, request.RememberMe, cancellationToken);

        if (result.InvalidCredentials) return Redirect("/login?error=invalid");
        if (result.Unauthorized) return Redirect("/login?error=unauthorized");
        if (result.MaxUsersReached) return Redirect("/login?error=maxusers");

        if (result.Success)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            // cookie issuance already handled in AuthService
            return Redirect("/"); // <-- go to home after login
        }

        return Redirect("/login?error=unknown");
    }


    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await authService.SignOutAsync();

        // Redirect back to login with query flag
        return Redirect("/login?loggedOut=true");
    }

}
