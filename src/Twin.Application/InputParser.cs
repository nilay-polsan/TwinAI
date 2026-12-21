using System.Globalization;
using Twin.Simulation;

namespace Twin.Application;

internal static class InputParser
{
    private const NumberStyles DecimalStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    public static Result<SimulationInput> Parse(SimulationRequest request)
    {
        var (input, errors) = ParseAll(request);
        return errors.Count > 0
            ? Result<SimulationInput>.Failure(errors)
            : Result<SimulationInput>.Success(input);
    }

    /// <summary>
    /// Parses every field. A field that cannot be parsed contributes its error and the placeholder 0, which is inside
    /// the allowed range of all four fields, so the engine can still judge the other fields in the same pass.
    /// </summary>
    public static (SimulationInput Input, List<ValidationError> Errors) ParseAll(SimulationRequest request)
    {
        // A body without "input" deserializes to null: answer with the required-field errors instead of throwing.
        request ??= new SimulationRequest(null, null, null, null);

        var errors = new List<ValidationError>();
        var initialFund = ParseDecimal(errors, "initialFund", request.InitialFundTry);
        var members = ParseMemberCount(errors, request.MemberCount);
        var dues = ParseDecimal(errors, "monthlyDues", request.MonthlyDuesTry);
        var rate = ParseDecimal(errors, "duesIncreaseRate", request.DuesIncreaseRate);

        return (new SimulationInput(initialFund, members, dues, rate), errors);
    }

    internal static decimal ParseDecimal(List<ValidationError> errors, string field, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add(new ValidationError(field, InputErrorCodes.Required));
            return 0m;
        }

        // The contract has one spelling: no sign for a positive number. The page strips a typed "+" before it sends
        // (web/src/lib/inputs.ts), so a "+" arriving here is a direct API call and is refused, not read as the number (B-15).
        if (text.TrimStart().StartsWith('+') ||
            !decimal.TryParse(text.Trim(), DecimalStyle, CultureInfo.InvariantCulture, out var value))
        {
            errors.Add(new ValidationError(field, InputErrorCodes.NotANumber));
            return 0m;
        }

        // A decimal holds 28-29 significant digits and rounds the rest away silently; a typed value that lost
        // fraction digits that way would be stored and shown as something the user did not enter.
        var trimmed = text.Trim();
        var point = trimmed.IndexOf('.');
        if (point >= 0 && trimmed.Length - point - 1 > (decimal.GetBits(value)[3] >> 16 & 0xFF))
        {
            errors.Add(new ValidationError(field, InputErrorCodes.TooManyDigits));
            return 0m;
        }

        return value;
    }

    private static int ParseMemberCount(List<ValidationError> errors, string? text)
    {
        var before = errors.Count;
        var value = ParseDecimal(errors, "memberCount", text);
        if (errors.Count > before)
        {
            return 0;
        }

        // The scale, not the value: "100.000" is typed with decimals and is rejected although it equals 100.
        if ((decimal.GetBits(value)[3] >> 16 & 0xFF) != 0)
        {
            errors.Add(new ValidationError("memberCount", InputErrorCodes.NotAnInteger));
            return 0;
        }

        // Values outside the int range are clamped; the engine then rejects them as out of range.
        return value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
    }
}
