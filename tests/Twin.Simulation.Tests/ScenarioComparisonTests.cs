using Twin.Simulation;

namespace Twin.Simulation.Tests;

public class ScenarioComparisonTests
{
    // Hand-computed (spec 0002): A is the reference case (100M fund, 50k dues, 200 members, 20 %), B 10 %, C 0 %.
    private static IReadOnlyList<FundPoint> A => Points(244_000_000m, 532_000_000m, 820_000_000m);

    private static IReadOnlyList<FundPoint> B => Points(232_000_000m, 496_000_000m, 760_000_000m);

    private static IReadOnlyList<FundPoint> C => Points(220_000_000m, 460_000_000m, 700_000_000m);

    private static IReadOnlyList<FundPoint> Points(decimal y1, decimal y3, decimal y5) =>
        [new FundPoint(1, y1), new FundPoint(3, y3), new FundPoint(5, y5)];

    private static decimal[] Diffs(IReadOnlyList<DifferencePoint>? points) =>
        points!.Select(p => p.DifferenceTry).ToArray();

    [Fact]
    public void ScenarioComparison_Differences_Against_Reference_Match_Hand_Computed_Values()
    {
        var result = ScenarioComparison.DifferencesToReference([A, B, C], 0);

        Assert.Equal([-12_000_000m, -36_000_000m, -60_000_000m], Diffs(result[1]));
        Assert.Equal([-24_000_000m, -72_000_000m, -120_000_000m], Diffs(result[2]));
        Assert.Equal([1, 3, 5], result[1]!.Select(p => p.Years).ToArray());
    }

    [Fact]
    public void ScenarioComparison_Reference_Has_No_Difference()
    {
        var result = ScenarioComparison.DifferencesToReference([A, B, C], 0);

        Assert.Equal(3, result.Count);
        Assert.Null(result[0]);
        Assert.NotNull(result[1]);
        Assert.NotNull(result[2]);
    }

    [Fact]
    public void ScenarioComparison_Changing_Reference_Flips_Signs_As_Hand_Computed()
    {
        var result = ScenarioComparison.DifferencesToReference([A, B, C], 1);

        Assert.Equal([12_000_000m, 36_000_000m, 60_000_000m], Diffs(result[0]));
        Assert.Null(result[1]);
        Assert.Equal([-12_000_000m, -36_000_000m, -60_000_000m], Diffs(result[2]));
    }

    [Fact]
    public void ScenarioComparison_Keeps_Kurus_Precision_Of_Three_Member_Case()
    {
        // 0 fund, 3 members, 0 % increase: dues 0.10 -> 3.60 after year 1, dues 0.30 -> 10.80.
        var result = ScenarioComparison.DifferencesToReference([Points(3.60m, 10.80m, 18.00m), Points(10.80m, 32.40m, 54.00m)], 0);

        Assert.Equal(7.20m, result[1]![0].DifferenceTry);
        Assert.Equal([7.20m, 21.60m, 36.00m], Diffs(result[1]));
    }

    [Fact]
    public void ScenarioComparison_Handles_Largest_Allowed_Inputs_Without_Overflow()
    {
        // The largest saved fund is about 1.8e21 (plan 0001 A-5); the difference of two such values fits a decimal.
        var big = Points(1_800_000_000_000_000_000_000.12m, 1_800_000_000_000_000_000_000.12m, 1_800_000_000_000_000_000_000.12m);
        var small = Points(0.01m, 0.01m, 0.01m);

        var result = ScenarioComparison.DifferencesToReference([big, small], 0);

        Assert.Equal(0.01m - 1_800_000_000_000_000_000_000.12m, result[1]![0].DifferenceTry);
        Assert.Equal(-1_800_000_000_000_000_000_000.11m, result[1]![2].DifferenceTry);
    }

    [Fact]
    public void ScenarioComparison_Compares_Two_Scenarios_Run_On_The_Largest_Allowed_Inputs()
    {
        // Real engine output (fix round 1, M-1): fund and dues 1e12 TRY, 10,000,000 members, rate +200 % and +199 %.
        var top = FundsOf(new SimulationInput(ProjectionEngine.MaxMoneyTry, ProjectionEngine.MaxMemberCount, ProjectionEngine.MaxMoneyTry, 2.00m));
        var almost = FundsOf(new SimulationInput(ProjectionEngine.MaxMoneyTry, ProjectionEngine.MaxMemberCount, ProjectionEngine.MaxMoneyTry, 1.99m));

        var result = ScenarioComparison.DifferencesToReference([top, almost], 0);

        Assert.Equal(top.Select((p, i) => almost[i].ScenarioFundSizeTry - p.ScenarioFundSizeTry).ToArray(), Diffs(result[1]));
        Assert.All(Diffs(result[1]), d => Assert.True(d < 0m));
    }

    private static IReadOnlyList<FundPoint> FundsOf(SimulationInput input)
    {
        var run = ProjectionEngine.Run(input);
        Assert.True(run.IsSuccess);
        return run.Value!.Points.Select(p => new FundPoint(p.Years, p.ScenarioFundSizeTry)).ToList();
    }

    [Fact]
    public void ScenarioComparison_Is_Deterministic()
    {
        var first = ScenarioComparison.DifferencesToReference([A, B, C], 2);
        var second = ScenarioComparison.DifferencesToReference([A, B, C], 2);

        Assert.Equal(Diffs(first[0]), Diffs(second[0]));
        Assert.Equal(Diffs(first[1]), Diffs(second[1]));
        Assert.Null(first[2]);
        Assert.Null(second[2]);
    }

    [Fact]
    public void ScenarioComparison_Rejects_A_Reference_Index_Outside_The_List()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ScenarioComparison.DifferencesToReference([A, B], 2));
    }
}
