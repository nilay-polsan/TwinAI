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
                try
                {
                    await users.SetLockoutEnabledAsync(user, true);
                }
                catch (Exception)
                {
                    // A store that cannot save gives the same 401 here as for an unknown name (spec 0014 review L-3): no detail, no 500.
                    logger.LogError("A sign-in bookkeeping step of account {UserId} failed.", user.Id);
                }
            }

            if (await users.IsLockedOutAsync(user))
            {
                // A locked account does the same database work as a wrong password (spec 0014): the answer's timing says nothing.
                await DecoyWriteAsync(users, logger);
                return (LoginOutcome.Locked, null, null);
            }

            if (await users.CheckPasswordAsync(user, password))
            {
                await users.ResetAccessFailedCountAsync(user);
                return (LoginOutcome.Signed, user.UserName, await users.GetSecurityStampAsync(user));
            }

            try
            {
                var counted = await users.AccessFailedAsync(user);
                if (!counted.Succeeded)
                {
                    logger.LogError("A failed sign-in of account {UserId} could not be counted: {Codes}.", user.Id, string.Join(", ", counted.Errors.Select(e => e.Code)));
                }
            }
            catch (Exception)
            {
                // The answer is the same 401 whether or not the attempt could be saved (spec 0014 R-5): no detail, no typed name, no password.
                logger.LogError("A failed sign-in of account {UserId} could not be counted.", user.Id);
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
    /// A sign-in with a user name that does not exist does the database work of a wrong password (spec 0014): a read by id and an
    /// update of a record that is not there. The update changes nothing (no row matches); it only makes the response cost the same
    /// commands, so the time does not tell a real name from a made-up one.
    /// </summary>
    public static async Task DecoyAsync(IServiceScopeFactory scopes, ILogger logger)
    {
        using var scope = scopes.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        await users.FindByIdAsync(Guid.NewGuid().ToString());
        await DecoyWriteAsync(users, logger);
    }

    private static async Task DecoyWriteAsync(UserManager<IdentityUser> users, ILogger logger)
    {
        try
        {
            var id = Guid.NewGuid().ToString();
            await users.UpdateAsync(new IdentityUser("decoy-" + id) { Id = id });
        }
        catch (Exception)
        {
            logger.LogError("A sign-in bookkeeping step failed.");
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
