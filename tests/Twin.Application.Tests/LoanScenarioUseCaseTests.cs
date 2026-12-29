using Twin.Application;
using Twin.Domain;

namespace Twin.Application.Tests;

/// <summary>Spec 0082: the save and query use cases against an in-memory port; ownership, canonical text, errors and the limit outcome.</summary>
public class LoanScenarioUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);
    private static readonly LoanScenarioInput Valid = new("100000", "0.03", "monthly", "12", "annuity");

    private sealed class FakeRepository : ILoanScenarioRepository
    {
        public List<LoanScenario> Items { get; } = [];

        public LoanScenarioAddOutcome? Force { get; set; }

        public int? LastLimit { get; private set; }

        public Task<LoanScenarioAddOutcome> TryAddAsync(LoanScenario scenario, int maxPerOwner, CancellationToken cancellationToken)
        {
            LastLimit = maxPerOwner;
            if (Force is { } forced)
            {
                return Task.FromResult(forced);
            }

            if (Items.Any(s => s.OwnerId == scenario.OwnerId && s.Name == scenario.Name))
            {
                return Task.FromResult(LoanScenarioAddOutcome.NameTaken);
            }

            Items.Add(scenario);
            return Task.FromResult(LoanScenarioAddOutcome.Added);
        }

        public Task<IReadOnlyList<LoanScenarioSummary>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LoanScenarioSummary>>(Items.Where(s => s.OwnerId == ownerId).Select(s => new LoanScenarioSummary(s.Id, s.Name, s.CreatedUtc)).ToList());

        public Task<LoanScenario?> GetAsync(string ownerId, Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(s => s.OwnerId == ownerId && s.Id == id));

        public Task<bool> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.RemoveAll(s => s.OwnerId == ownerId && s.Id == id) > 0);
    }

    private static SaveLoanScenarioUseCase Save(FakeRepository repository) => new(repository, new LoanScheduleUseCase(), new FixedTimeProvider(Now));

    [Fact]
    public async Task Save_Stores_The_Owner_The_Synthetic_Source_The_Clock_Time_And_The_Trimmed_Name()
    {
        var repository = new FakeRepository();

        var result = await Save(repository).ExecuteAsync("user-1", new SaveLoanScenarioRequest("  Konut  ", Valid), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(repository.Items);
        Assert.Equal(("user-1", "Konut", DataSource.Synthetic, Now.UtcDateTime), (stored.OwnerId, stored.Name, stored.Source, stored.CreatedUtc));
        Assert.Equal(SaveLoanScenarioUseCase.MaxPerUser, repository.LastLimit);
        Assert.Equal(50, SaveLoanScenarioUseCase.MaxPerUser);
        Assert.Equal(stored.Id, result.Value!.Id);
    }

    [Theory]
    [InlineData("1000.50", "0.0300", "24", "1000.5", "0.03", "24")]
    [InlineData("250000.00", "0.123456", "360", "250000", "0.123456", "360")]
    [InlineData("100000", "0", "012", "100000", "0", "12")]
    [InlineData(" 7.10 ", " 0.10 ", " 1 ", "7.1", "0.1", "1")]
    public async Task Saved_Text_Keeps_The_Value_And_Drops_Only_Trailing_Zeros(string principal, string rate, string term, string expectedPrincipal, string expectedRate, string expectedTerm)
    {
        var repository = new FakeRepository();

        var result = await Save(repository).ExecuteAsync("user-1", new SaveLoanScenarioRequest("Ad", Valid with { PrincipalTry = principal, Rate = rate, TermMonths = term }), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(repository.Items);
        Assert.Equal((expectedPrincipal, expectedRate, expectedTerm), (stored.PrincipalTry, stored.Rate, stored.TermMonths));
        Assert.Equal(new LoanScenarioInput(expectedPrincipal, expectedRate, "monthly", expectedTerm, "annuity", "compound", null), result.Value!.Input);
    }

    [Fact]
    public async Task Save_Reports_The_Name_And_The_Input_Errors_Together_And_Stores_Nothing()
    {
        var repository = new FakeRepository();

        var result = await Save(repository).ExecuteAsync("user-1", new SaveLoanScenarioRequest(" ", Valid with { Rate = "7", Method = "x" }), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(["method", "name", "rate"], result.Errors.Select(e => e.Field).Order(StringComparer.Ordinal));
        Assert.Empty(repository.Items);
    }

    [Theory]
    [InlineData(LoanScenarioAddOutcome.NameTaken, InputErrorCodes.NameTaken)]
    [InlineData(LoanScenarioAddOutcome.LimitReached, InputErrorCodes.LoanScenarioLimit)]
    public async Task Save_Maps_A_Refusal_Of_The_Port_To_An_Error_On_The_Name(LoanScenarioAddOutcome outcome, string code)
    {
        var repository = new FakeRepository { Force = outcome };

        var result = await Save(repository).ExecuteAsync("user-1", new SaveLoanScenarioRequest("Ad", Valid), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal([("name", code)], result.Errors.Select(e => (e.Field, e.Code)));
    }

    [Fact]
    public async Task Save_Without_An_Input_Reports_Required_Fields()
    {
        var result = await Save(new FakeRepository()).ExecuteAsync("user-1", new SaveLoanScenarioRequest("Ad", null), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e is { Field: "principal", Code: InputErrorCodes.Required });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Save_Refuses_A_Missing_Owner(string? owner)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Save(new FakeRepository()).ExecuteAsync(owner!, new SaveLoanScenarioRequest("Ad", Valid), CancellationToken.None));
    }

    [Fact]
    public async Task Queries_Are_Bound_To_The_Owner()
    {
        var repository = new FakeRepository();
        var id = (await Save(repository).ExecuteAsync("alice", new SaveLoanScenarioRequest("Alice'in", Valid with { StartDate = "2026-03-15", InterestKind = "simple" }), CancellationToken.None)).Value!.Id;
        var queries = new LoanScenarioQueries(repository);

        Assert.Single(await queries.ListAsync("alice", CancellationToken.None));
        Assert.Empty(await queries.ListAsync("bob", CancellationToken.None));
        var mine = await queries.OpenAsync("alice", id, CancellationToken.None);
        Assert.True(mine.IsSuccess);
        Assert.Equal(new LoanScenarioInput("100000", "0.03", "monthly", "12", "annuity", "simple", "2026-03-15"), mine.Value!.Input);
        var theirs = await queries.OpenAsync("bob", id, CancellationToken.None);
        Assert.Equal(InputErrorCodes.NotFound, Assert.Single(theirs.Errors).Code);
        Assert.False(await queries.DeleteAsync("bob", id, CancellationToken.None));
        Assert.Single(repository.Items);
        Assert.True(await queries.DeleteAsync("alice", id, CancellationToken.None));
        Assert.Empty(repository.Items);
    }
}
