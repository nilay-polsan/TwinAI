using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Reference values are computed by hand in specs/active/0001-walking-skeleton.md (Acceptance criteria).
/// Fund size = initial fund + accumulated dues; no returns, inflation, expenses or member changes.
/// </summary>
public class ProjectionEngineTests
{
    private static readonly SimulationInput Reference = new(
        InitialFundTry: 100_000_000m,
        MemberCount: 50_000,
        MonthlyDuesTry: 200m,
        DuesIncreaseRate: 0.20m);

    private static Projection RunOk(SimulationInput input)
    {
        var result = ProjectionEngine.Run(input);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static void AssertPoints(Projection projection, params (int years, decimal baseSize, decimal scenario, decimal diff)[] expected)
    {
        Assert.Equal(expected.Length, projection.Points.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].years, projection.Points[i].Years);
            Assert.Equal(expected[i].baseSize, projection.Points[i].BaseFundSizeTry);
            Assert.Equal(expected[i].scenario, projection.Points[i].ScenarioFundSizeTry);
            Assert.Equal(expected[i].diff, projection.Points[i].DifferenceTry);
        }
    }

    [Fact]
    public void Engine_ReferenceCase_Matches_HandComputedValues()
    {
        var projection = RunOk(Reference);

        AssertPoints(projection,
            (1, 220_000_000m, 244_000_000m, 24_000_000m),
            (3, 460_000_000m, 532_000_000m, 72_000_000m),
            (5, 700_000_000m, 820_000_000m, 120_000_000m));
    }

    [Fact]
    public void Engine_ZeroIncrease_Equals_Base()
    {
        var projection = RunOk(Reference with { DuesIncreaseRate = 0m });

        AssertPoints(projection,
            (1, 220_000_000m, 220_000_000m, 0m),
            (3, 460_000_000m, 460_000_000m, 0m),
            (5, 700_000_000m, 700_000_000m, 0m));
    }

    [Fact]
    public void Engine_Boundaries_ZeroMembers()
    {
        var projection = RunOk(Reference with { MemberCount = 0 });

        AssertPoints(projection,
            (1, 100_000_000m, 100_000_000m, 0m),
            (3, 100_000_000m, 100_000_000m, 0m),
            (5, 100_000_000m, 100_000_000m, 0m));
    }

    [Fact]
    public void Engine_Boundaries_MaxMembersMaxIncrease()
    {
        // 10.000.000 members, dues 200 -> 600 (+200%), initial fund 100.000.000
        var projection = RunOk(Reference with { MemberCount = 10_000_000, DuesIncreaseRate = 2.00m });

        AssertPoints(projection,
            (1, 24_100_000_000m, 72_100_000_000m, 48_000_000_000m),
            (3, 72_100_000_000m, 216_100_000_000m, 144_000_000_000m),
            (5, 120_100_000_000m, 360_100_000_000m, 240_000_000_000m));
    }

    [Fact]
    public void Engine_Boundaries_MinusFiftyPercent()
    {
        // dues 200 -> 100
        var projection = RunOk(Reference with { DuesIncreaseRate = -0.50m });

        AssertPoints(projection,
            (1, 220_000_000m, 160_000_000m, -60_000_000m),
            (3, 460_000_000m, 280_000_000m, -180_000_000m),
            (5, 700_000_000m, 400_000_000m, -300_000_000m));
    }

    [Fact]
    public void Engine_Is_Deterministic()
    {
        var first = RunOk(Reference);
        var second = RunOk(Reference);

        Assert.Equal(first.Points, second.Points);
    }

    [Fact]
    public void Engine_Keeps_Kurus_Precision_ThreeMembers010()
    {
        // 3 members x 0,10 TRY x 12 months = 3,60 TRY exactly (binary floating point would give 3,5999...)
        var projection = RunOk(new SimulationInput(0m, 3, 0.10m, 0m));

        Assert.Equal(3.60m, projection.Points[0].BaseFundSizeTry);
        Assert.Equal(3.60m, projection.Points[0].ScenarioFundSizeTry);
        Assert.Equal(0m, projection.Points[0].DifferenceTry);
    }

    public static TheoryData<SimulationInput, string, string> InvalidInputs => new()
    {
        { Reference with { MemberCount = -1 }, "memberCount", ValidationCodes.OutOfRange },
        { Reference with { MemberCount = 10_000_001 }, "memberCount", ValidationCodes.OutOfRange },
        { Reference with { DuesIncreaseRate = -0.51m }, "duesIncreaseRate", ValidationCodes.OutOfRange },
        { Reference with { DuesIncreaseRate = 2.01m }, "duesIncreaseRate", ValidationCodes.OutOfRange },
        { Reference with { MonthlyDuesTry = -1m }, "monthlyDues", ValidationCodes.OutOfRange },
        { Reference with { InitialFundTry = -0.01m }, "initialFund", ValidationCodes.OutOfRange },
        { Reference with { MonthlyDuesTry = 100.001m }, "monthlyDues", ValidationCodes.TooManyDecimals },
        { Reference with { InitialFundTry = 1.001m }, "initialFund", ValidationCodes.TooManyDecimals },
        { Reference with { InitialFundTry = 1_000_000_000_000.01m }, "initialFund", ValidationCodes.OutOfRange }, // F12: above 1e12 TRY
        { Reference with { MonthlyDuesTry = 1_000_000_000_000.01m }, "monthlyDues", ValidationCodes.OutOfRange },
        { Reference with { DuesIncreaseRate = 0.12345m }, "duesIncreaseRate", ValidationCodes.TooManyDecimals },
        { Reference with { MonthlyDuesTry = 1.000m }, "monthlyDues", ValidationCodes.TooManyDecimals }, // F2: trailing zeros still count as decimals
        { Reference with { DuesIncreaseRate = 0.20000m }, "duesIncreaseRate", ValidationCodes.TooManyDecimals },
    };

    [Theory]
    [MemberData(nameof(InvalidInputs))]
    public void Engine_Rejects_Invalid_Input(SimulationInput input, string field, string code)
    {
        var result = ProjectionEngine.Run(input);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Contains(result.Errors, e => e.Field == field && e.Code == code);
    }

    [Theory]
    [InlineData(0, 0.00, 0.20)] // lower bounds of members and dues
    [InlineData(10_000_000, 0.00, -0.50)] // upper member bound, lower rate bound
    public void Engine_Accepts_Values_On_The_Boundaries(int members, double dues, double rate)
    {
        var input = Reference with { MemberCount = members, MonthlyDuesTry = (decimal)dues, DuesIncreaseRate = (decimal)rate };

        Assert.True(ProjectionEngine.Run(input).IsSuccess);
    }

    [Fact]
    public void Engine_Accepts_The_Largest_Allowed_Input_And_Its_Result_Fits_The_Stored_Precision()
    {
        var input = new SimulationInput(1_000_000_000_000m, 10_000_000, 1_000_000_000_000m, 2m);

        var result = ProjectionEngine.Run(input);

        Assert.True(result.IsSuccess);
        Assert.All(result.Value!.Points, p => Assert.True(p.ScenarioFundSizeTry < 1e22m));
    }

    [Fact]
    public void Engine_Reports_Every_Invalid_Field_At_Once()
    {
        var result = ProjectionEngine.Run(new SimulationInput(-1m, -1, -1m, 5m));

        Assert.Equal(
            ["duesIncreaseRate", "initialFund", "memberCount", "monthlyDues"],
            result.Errors.Select(e => e.Field).Order().ToArray());
    }

    [Fact]
    public void Engine_Rejects_Dues_That_Could_Overflow_The_Result_As_Out_Of_Range_Instead_Of_Throwing()
    {
        // The upper bound on money (A-5) now stops this before the arithmetic; ResultTooLarge stays as a guard.
        var input = new SimulationInput(0m, 10_000_000, 79_228_162_514_264_337_593_543_950_335m, 2.00m);

        var result = ProjectionEngine.Run(input);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Field == "monthlyDues" && e.Code == ValidationCodes.OutOfRange);
    }
}
