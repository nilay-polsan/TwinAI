using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Twin.Web.Api;

/// <summary>
/// Server-side session revocation (spec 0005): the cookie carries the user's security stamp, and every request checks it
/// against the stored one. Signing out or changing the password renews the stamp, so a copied cookie stops working at once.
/// </summary>
internal static class SessionValidation
{
    public static readonly string StampClaimType = new ClaimsIdentityOptions().SecurityStampClaimType;

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var stamp = context.Principal?.FindFirstValue(StampClaimType);
        var user = id is null ? null : await users.FindByIdAsync(id);

        // A cookie without a stamp (issued before this check existed) is rejected like a revoked one.
        if (user is null || stamp is null || !string.Equals(await users.GetSecurityStampAsync(user), stamp, StringComparison.Ordinal))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
