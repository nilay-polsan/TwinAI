using Microsoft.AspNetCore.Identity;

namespace Twin.Web.Api;

/// <summary>
/// Spends the hashing time of one password check when no real account is checked (an unknown user name, a locked account), so the
/// response time says nothing about the account (spec 0014). The hash it checks against is made once, when the application
/// starts (review L-2): the first request must not pay for making it.
/// </summary>
internal sealed class DummyPasswordCheck
{
    private readonly IdentityUser _placeholder = new("placeholder");
    private readonly string _hash;

    public DummyPasswordCheck(IServiceScopeFactory scopes)
    {
        using var scope = scopes.CreateScope();
        _hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<IdentityUser>>().HashPassword(_placeholder, Guid.NewGuid().ToString("N"));
    }

    public void Run(IPasswordHasher<IdentityUser> hasher, string password) => hasher.VerifyHashedPassword(_placeholder, _hash, password);
}
