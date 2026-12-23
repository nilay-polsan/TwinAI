using Twin.Application;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>Spec 0058: the optional <c>interestKind</c> of the loan requests. 12 000 TRY at 2 % a month over 12 months: simple interest is 240 a month.</summary>
public class LoanInterestKindUseCaseTests
{
    private static LoanRequest Request(string? kind, string principal = "12000") =>
        new(principal, "0.02", "monthly", "12", "annuity", "lender", InterestKind: kind);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("compound")]
    public void A_Missing_Blank_Or_Compound_Kind_Is_The_Compound_Plan(string? kind)
    {
        var result = new LoanScheduleUseCase().Execute(Request(kind));

        Assert.True(result.IsSuccess);
        Assert.Equal(InterestKind.Compound, result.Value!.Kind);
        Assert.Equal(240m, result.Value.Schedule.Rows[0].InterestTry);
        Assert.True(result.Value.Schedule.Rows[1].InterestTry < 240m);
    }

    [Fact]
    public void Simple_Is_Read_And_Gives_The_Flat_Plan()
    {
        var result = new LoanScheduleUseCase().Execute(Request("simple"));

        Assert.True(result.IsSuccess);
        Assert.Equal(InterestKind.Simple, result.Value!.Kind);
        Assert.All(result.Value.Schedule.Rows, r => Assert.Equal(240m, r.InterestTry));
        Assert.Equal(1_240m, result.Value.Schedule.Rows[0].InstallmentTry);
    }

    [Theory]
    [InlineData("weekly")]
    [InlineData("Simple")]
    [InlineData("0")]
    public void Any_Other_Kind_Is_Refused_On_Its_Own_Field_With_The_Other_Errors(string kind)
    {
        var result = new LoanScheduleUseCase().Execute(Request(kind, principal: "0"));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e is { Field: "interestKind", Code: InputErrorCodes.InvalidInterestKind });
        Assert.Contains(result.Errors, e => e is { Field: "principal", Code: ValidationCodes.OutOfRange });
    }

    [Fact]
    public void Aging_Reads_The_Kind()
    {
        var result = new LoanAgingUseCase().Execute(new LoanAgingRequest("12000", "0.02", "monthly", "12", "annuity", "lender", "3", "0", InterestKind: "simple"));

        Assert.True(result.IsSuccess);
        Assert.Equal(3_720m, result.Value!.Aging.TotalOverdueTry);
    }

    [Fact]
    public void Prepayment_Refuses_Simple_And_Accepts_Compound()
    {
        LoanPrepaymentRequest Prepay(string kind) => new("12000", "0.02", "monthly", "12", "annuity", "lender", "3", "1000", "lowerInstallment", kind);

        var simple = new LoanPrepaymentUseCase().Execute(Prepay("simple"));
        Assert.Contains(simple.Errors, e => e is { Field: "interestKind", Code: ValidationCodes.UnsupportedInterestKind });

        Assert.True(new LoanPrepaymentUseCase().Execute(Prepay("compound")).IsSuccess);
    }
}
