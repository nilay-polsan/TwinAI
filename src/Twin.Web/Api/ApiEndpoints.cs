using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Twin.Application;
using Twin.Simulation;

namespace Twin.Web.Api;

internal static class ApiEndpoints
{
    public const string AdminRole = "Admin";

    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.AddEndpointFilter<AntiforgeryFilter>();

        api.MapGet("/csrf", (IAntiforgery antiforgery, HttpContext context) =>
                new CsrfDto(antiforgery.GetAndStoreTokens(context).RequestToken!))
            .AllowAnonymous();

        api.MapPost("/auth/login", LoginAsync).AllowAnonymous();
        api.MapPost("/auth/logout", async (HttpContext context, UserManager<IdentityUser> users, IServiceScopeFactory scopes, ILoggerFactory loggers) =>
        {
            // The cookie was validated against the stored stamp; renewing it revokes every copy of the session (all devices).
            var userId = context.User.Identity?.IsAuthenticated == true ? users.GetUserId(context.User) : null;
            var revoked = userId is null || await LoginAttempts.RevokeSessionsAsync(scopes, userId, loggers.CreateLogger("Twin.Web.Auth"));

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return revoked ? Results.NoContent() : Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }).AllowAnonymous();
        api.MapGet("/auth/me", (ClaimsPrincipal user) => new UserDto(user.Identity!.Name!));

        api.MapPost("/simulate", (SimulationRequest request, SimulateUseCase useCase) =>
        {
            var result = useCase.Execute(request);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : ErrorMessages.Validation(result.Errors);
        });

        api.MapPost("/loan/schedule", (LoanRequest? request, LoanScheduleUseCase useCase) =>
        {
            var result = useCase.Execute(request);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : ErrorMessages.Validation(result.Errors);
        });

        api.MapPost("/loan/aging", (LoanAgingRequest? request, LoanAgingUseCase useCase) =>
        {
            var result = useCase.Execute(request);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : ErrorMessages.Validation(result.Errors);
        });

        api.MapPost("/loan/prepayment", (LoanPrepaymentRequest? request, LoanPrepaymentUseCase useCase) =>
        {
            var result = useCase.Execute(request);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : ErrorMessages.Validation(result.Errors);
        });

        MapLoanScenarios(api);

        api.MapPost("/scenarios", async (SaveScenarioRequest request, SaveScenarioUseCase useCase, CancellationToken ct) =>
        {
            var result = await useCase.ExecuteAsync(request, ct);
            return result.IsSuccess
                ? Results.Created($"/api/scenarios/{result.Value!.Id}", Mapping.ToDto(result.Value))
                : ErrorMessages.Validation(result.Errors);
        });

        api.MapGet("/scenarios", async (ScenarioQueries queries, CancellationToken ct) =>
            (await queries.ListAsync(ct)).Select(s => new ScenarioSummaryDto(s.Id, s.Name, s.CreatedUtc)).ToList());

        api.MapGet("/scenarios/compare", async (string? ids, string? reference, CompareScenariosUseCase useCase, CancellationToken ct) =>
        {
            var parsed = ParseSelection(ids, reference);
            if (parsed.Errors.Count > 0)
            {
                return ErrorMessages.Validation(parsed.Errors);
            }

            var result = await useCase.ExecuteAsync(parsed.Ids, parsed.Reference, ct);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : ErrorMessages.Validation(result.Errors);
        });

        api.MapPost("/scenarios/{id:guid}/assistant", async (Guid id, AssistantRequestDto? body, AskAssistantUseCase useCase, CancellationToken ct) =>
        {
            var result = await useCase.ExecuteAsync(new AskAssistantRequest(id, body?.Question), ct);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : AssistantFailure(result.Errors);
        });

        // Spec 0016: a question about a comparison of 2-5 saved scenarios; the single-scenario endpoint above is unchanged.
        api.MapPost("/assistant/compare", async (AssistantCompareRequestDto? body, AskComparisonAssistantUseCase useCase, CancellationToken ct) =>
        {
            var parts = body?.Ids ?? [];
            var parsed = ParseIds(parts);
            if (parsed.Errors.Count > 0)
            {
                return ErrorMessages.Validation(parsed.Errors);
            }

            var result = await useCase.ExecuteAsync(new AskComparisonRequest(parsed.Ids, body?.Question), ct);
            return result.IsSuccess ? Results.Ok(Mapping.ToDto(result.Value!)) : AssistantFailure(result.Errors);
        });

        api.MapGet("/scenarios/{id:guid}", async (Guid id, ScenarioQueries queries, CancellationToken ct) =>
        {
            var result = await queries.OpenAsync(id, ct);
            return result.IsSuccess
                ? Results.Ok(Mapping.ToDto(result.Value!))
                : Results.Problem(title: ErrorMessages.For("id", InputErrorCodes.NotFound), statusCode: StatusCodes.Status404NotFound);
        });
    }

    /// <summary>
    /// Spec 0082: saved loans. The owner is the session's user id and nothing else; a record that is missing, malformed in its id or somebody else's
    /// gets one and the same 404. The ids are read as text so a malformed one is that 404 too and not a route miss.
    /// </summary>
    private static void MapLoanScenarios(RouteGroupBuilder api)
    {
        api.MapPost("/loan-scenarios", async (SaveLoanScenarioRequest? request, ClaimsPrincipal user, SaveLoanScenarioUseCase useCase, CancellationToken ct) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } owner)
            {
                return Results.Unauthorized();
            }

            var result = await useCase.ExecuteAsync(owner, request ?? new SaveLoanScenarioRequest(null, null), ct);
            return result.IsSuccess
                ? Results.Created($"/api/loan-scenarios/{result.Value!.Id}", Mapping.ToDto(result.Value))
                : ErrorMessages.Validation(result.Errors);
        });

        api.MapGet("/loan-scenarios", async (ClaimsPrincipal user, LoanScenarioQueries queries, CancellationToken ct) =>
            user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } owner
                ? Results.Unauthorized()
                : Results.Ok((await queries.ListAsync(owner, ct)).Select(s => new ScenarioSummaryDto(s.Id, s.Name, s.CreatedUtc)).ToList()));

        api.MapGet("/loan-scenarios/{id}", async (string id, ClaimsPrincipal user, LoanScenarioQueries queries, CancellationToken ct) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } owner)
            {
                return Results.Unauthorized();
            }

            var result = Guid.TryParse(id, out var guid) ? await queries.OpenAsync(owner, guid, ct) : null;
            return result is { IsSuccess: true } ? Results.Ok(Mapping.ToDto(result.Value!)) : LoanScenarioNotFound();
        });

        api.MapDelete("/loan-scenarios/{id}", async (string id, ClaimsPrincipal user, LoanScenarioQueries queries, CancellationToken ct) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } owner)
            {
                return Results.Unauthorized();
            }

            return Guid.TryParse(id, out var guid) && await queries.DeleteAsync(owner, guid, ct) ? Results.NoContent() : LoanScenarioNotFound();
        });
    }

    private static IResult LoanScenarioNotFound() =>
        Results.Problem(title: ErrorMessages.For("id", InputErrorCodes.NotFound), statusCode: StatusCodes.Status404NotFound);

    /// <summary>Reads <c>ids</c> (comma-separated GUIDs) and the optional <c>reference</c>; the count is bounded before any parsing.</summary>
    private static (List<Guid> Ids, Guid? Reference, List<ValidationError> Errors) ParseSelection(string? ids, string? reference)
    {
        var parts = string.IsNullOrWhiteSpace(ids) ? [] : ids.Split(',', StringSplitOptions.TrimEntries);
        var (parsed, errors) = ParseIds(parts);

        Guid? referenceId = null;
        if (!string.IsNullOrWhiteSpace(reference))
        {
            if (Guid.TryParse(reference, out var r))
            {
                referenceId = r;
            }
            else
            {
                errors.Add(new ValidationError("reference", InputErrorCodes.ComparisonInvalidId));
            }
        }

        return (parsed, referenceId, errors);
    }

    /// <summary>Parses the selected ids; the count is bounded before any parsing, so an oversized list costs nothing.</summary>
    private static (List<Guid> Ids, List<ValidationError> Errors) ParseIds(IReadOnlyList<string> parts)
    {
        var errors = new List<ValidationError>();
        var parsed = new List<Guid>();
        if (parts.Count > CompareScenariosUseCase.MaxScenarios)
        {
            errors.Add(new ValidationError("ids", InputErrorCodes.ComparisonTooMany));
        }
        else
        {
            foreach (var part in parts)
            {
                if (Guid.TryParse(part?.Trim(), out var id))
                {
                    parsed.Add(id);
                }
                else
                {
                    errors.Add(new ValidationError("ids", InputErrorCodes.ComparisonInvalidId));
                    break;
                }
            }
        }

        return (parsed, errors);
    }

    /// <summary>The assistant's failures, one mapping for both assistant endpoints: 404, 409 (real data), 503 (provider), else the 400 validation shape.</summary>
    private static IResult AssistantFailure(IReadOnlyList<ValidationError> errors)
    {
        var error = errors[0];
        return error.Code switch
        {
            InputErrorCodes.NotFound => Results.Problem(title: ErrorMessages.For("id", error.Code), statusCode: StatusCodes.Status404NotFound),
            InputErrorCodes.AssistantRealData => Results.Problem(title: ErrorMessages.For(error.Field, error.Code), statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code }),
            InputErrorCodes.AssistantUnavailable => Results.Problem(title: ErrorMessages.For(error.Field, error.Code), statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code }),
            _ => ErrorMessages.Validation(errors),
        };
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, UserManager<IdentityUser> users, DummyPasswordCheck dummy, IServiceScopeFactory scopes, HttpContext context, ILoggerFactory loggers)
    {
        // One answer for "no such user", "wrong password" and "locked": the response never says which (AC-2, spec 0005 R-3).
        // Spec 0017: a name the database cannot look up (a NUL, another control character, an unpaired surrogate) or no name at all is looked up
        // as a neutral made-up name: the same commands as any unknown name, no database error, and no real account is touched.
        var typed = request.Username?.Trim();
        var user = await users.FindByNameAsync(LoginNames.IsLookable(typed) ? typed! : LoginNames.NeutralName());
        var password = request.Password ?? "";
        var outcome = LoginOutcome.Wrong;
        string? userName = null;
        string? stamp = null;
        var logger = loggers.CreateLogger("Twin.Web.Auth");
        if (user is null)
        {
            // Spec 0014: the same hashing time and the same database commands as a wrong password or a locked account.
            dummy.Run(users.PasswordHasher, password);
            await LoginAttempts.DecoyAsync(scopes, logger);
        }
        else
        {
            (outcome, userName, stamp) = await LoginAttempts.TryAsync(scopes, user.Id, password, logger);
            if (outcome == LoginOutcome.Locked)
            {
                // A locked account never checks the password but spends the same hashing time.
                dummy.Run(users.PasswordHasher, password);
            }
        }

        if (user is null || outcome != LoginOutcome.Signed)
        {
            return Results.Problem(title: "Kullanıcı adı veya parola hatalı.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Name, userName!), new Claim(ClaimTypes.Role, AdminRole),
             new Claim(SessionValidation.StampClaimType, stamp!)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return Results.Ok(new UserDto(userName!));
    }
}

/// <summary>Requires a valid antiforgery token on every state-changing request (cookie sessions are CSRF-prone).</summary>
internal sealed class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method) && !HttpMethods.IsOptions(http.Request.Method))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem(title: "Güvenlik doğrulaması başarısız; sayfayı yenileyip tekrar deneyin.", statusCode: StatusCodes.Status400BadRequest);
            }
        }

        return await next(context);
    }
}
