namespace Twin.Simulation;

/// <summary>
/// The parameters of the dues-increase reference scenario (spec 0001).
/// Rates are ratios (20 % is 0.20); percentages exist only in the user interface (docs/conventions.md).
/// </summary>
/// <param name="InitialFundTry">Initial fund size in TRY.</param>
/// <param name="MemberCount">Number of dues-paying members, constant over the projection.</param>
/// <param name="MonthlyDuesTry">Monthly dues per member in TRY, before the increase.</param>
/// <param name="DuesIncreaseRate">One-off dues increase, effective from the first month.</param>
public sealed record SimulationInput(
    decimal InitialFundTry,
    int MemberCount,
    decimal MonthlyDuesTry,
    decimal DuesIncreaseRate);
