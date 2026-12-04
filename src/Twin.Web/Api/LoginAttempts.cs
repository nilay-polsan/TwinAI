using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;

namespace Twin.Web.Api;

internal enum LoginOutcome
{
    Signed,
    Wrong,
    Locked,
}

/// <summary>
/// The password check and the failure count of one account run one at a time (spec 0005, review H-1). Without this, fifty
/// parallel guesses all pass the lock check while the counter is still low and lose each other's counter update, so the
/// limit of five would not hold. The gate is per account id (bounded by the number of accounts, never by typed names) and
/// in-process: with more than one application instance the count would need an atomic database update instead.
/// </summary>
internal static class LoginAttempts
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new();

    /// <summary>Runs in its own scope: the account is read fresh after waiting, not from a stale tracked copy.</summary>
    public static async Task<(LoginOutcome Outcome, string? UserName, string? Stamp)> TryAsync(
        IServiceScopeFactory scopes, string userId, string password, ILogger logger)
    {
        var gate = Gates.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            using var scope = scopes.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = await users.FindByIdAsync(userId);
            if (user is null)
            {
                return (LoginOutcome.Wrong, null, null);
            }

            // An account created before the lockout policy has lockout switched off; the policy covers it too.
            if (!user.LockoutEnabled)
            {
                await users.SetLockoutEnabledAsync(user, true);
            }

            if (await users.IsLockedOutAsync(user))
            {
                return (LoginOutcome.Locked, null, null);
            }

            if (await users.CheckPasswordAsync(user, password))
            {
                await users.ResetAccessFailedCountAsync(user);
                return (LoginOutcome.Signed, user.UserName, await users.GetSecurityStampAsync(user));
            }

            var counted = await users.AccessFailedAsync(user);
            if (!counted.Succeeded)
            {
                logger.LogError("A failed sign-in of account {UserId} could not be counted: {Codes}.", user.Id, string.Join(", ", counted.Errors.Select(e => e.Code)));
            }

            if (await users.IsLockedOutAsync(user))
            {
                // The account id only: neither the password nor the typed user name is logged.
                logger.LogWarning("Account {UserId} locked out after repeated failed sign-ins.", user.Id);
            }

            return (LoginOutcome.Wrong, null, null);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Renews the security stamp so every copy of the session cookie stops working. It takes the same per-account gate as the
    /// sign-in (parallel sign-outs would otherwise collide on the concurrency stamp) and is retried once more on a conflict.
    /// </summary>
    public static async Task<bool> RevokeSessionsAsync(IServiceScopeFactory scopes, string userId, ILogger logger)
    {
        var gate = Gates.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                using var scope = scopes.CreateScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                var user = await users.FindByIdAsync(userId);
                if (user is null || (await users.UpdateSecurityStampAsync(user)).Succeeded)
                {
                    return true;
                }
            }
        }
        finally
        {
            gate.Release();
        }

        logger.LogError("The sessions of account {UserId} could not be revoked.", userId);
        return false;
    }
}
