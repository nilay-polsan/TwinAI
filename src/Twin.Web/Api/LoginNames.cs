namespace Twin.Web.Api;

/// <summary>
/// Which typed user names can be looked up (spec 0017). A name with a NUL cannot be sent to the database at all (Postgres refuses
/// the byte, the lookup fails with a 500); any other control character or an unpaired surrogate cannot belong to a real account
/// either, because accounts are seeded from configuration. Such a name, like an empty one, is answered exactly like a made-up name:
/// the lookup runs with a neutral stand-in, so the work, the answer and the logs are the same and no account is touched.
/// </summary>
public static class LoginNames
{
    /// <summary>True when the (already trimmed) name is not empty and holds no control character and no unpaired surrogate.</summary>
    public static bool IsLookable(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsControl(c) || char.IsLowSurrogate(c))
            {
                return false;
            }

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < name.Length && char.IsLowSurrogate(name[i + 1]))
                {
                    i++;
                    continue;
                }

                return false;
            }
        }

        return true;
    }

    /// <summary>A name no account can have (a random one): it is stored and searched like any other, and never found.</summary>
    public static string NeutralName() => "unknown-" + Guid.NewGuid().ToString("N");
}
