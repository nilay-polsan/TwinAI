using Microsoft.AspNetCore.Mvc;
using Twin.Application;
using Twin.Simulation;

namespace Twin.Web.Api;

/// <summary>Turns stable error codes into the Turkish messages users see (code and logs stay English).</summary>
internal static class ErrorMessages
{
    public static string For(string field, string code) => (code, field) switch
    {
        (InputErrorCodes.Required, "question") => "Soru boş bırakılamaz.",
        (InputErrorCodes.QuestionTooLong, _) => "Soru en çok 500 karakter olabilir.",
        (InputErrorCodes.AssistantRealData, _) => "Asistan gerçek veri için henüz kullanılamaz.",
        (InputErrorCodes.AssistantUnavailable, _) => "Asistan şu an yanıt veremiyor; daha sonra tekrar deneyin.",
        (ValidationCodes.OutOfRange, "principal") => "Anapara 0'dan büyük ve en çok 1.000.000.000.000 TRY olmalıdır.",
        (ValidationCodes.OutOfRange, "rate") => "Faiz oranı %0 ile %100 arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "term") => "Vade 1 ile 360 ay arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "ratePeriod") => "Faiz dönemi aylık ya da yıllık olmalıdır.",
        (ValidationCodes.OutOfRange, "method") => "Geri ödeme yöntemi geçersiz.",
        (ValidationCodes.OutOfRange, "side") => "Taraf, borç veren ya da borç alan olmalıdır.",
        (ValidationCodes.OutOfRange, "asOfMonth") => "Ay 0 ile vade arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "startDate") => "Başlangıç tarihi 2000-01-01 ile 2100-12-31 arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "asOfDate") => "Bugünün tarihi 2000-01-01 ile 2100-12-31 arasında olmalı ve başlangıç tarihinden önce olmamalıdır.",
        (InputErrorCodes.InvalidDate, _) => "Geçerli bir tarih girin (yyyy-aa-gg).",
        (InputErrorCodes.IncompleteDates, _) => "Başlangıç tarihi ve bugünün tarihi birlikte girilmelidir.",
        (InputErrorCodes.ConflictingAsOf, _) => "Tarih girildiğinde \"Kaçıncı ay\" boş bırakılmalıdır.",
        (ValidationCodes.OutOfRange, "paidTry") => "Ödenen tutar 0'dan küçük ya da planın toplam ödemesinden büyük olamaz.",
        (ValidationCodes.TooManyDecimals, "paidTry") => "Ödenen tutar en çok 6 ondalık basamak içerebilir.",
        (ValidationCodes.OutOfRange, "lateRate") => "Gecikme faizi oranı %0 ile %100 arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "lateRatePeriod") => "Gecikme faizi dönemi aylık ya da yıllık olmalıdır.",
        (ValidationCodes.TooManyDecimals, "lateRate") => "Gecikme faizi oranı en çok 6 ondalık basamak içerebilir.",
        (InputErrorCodes.IncompleteLateRate, _) => "Gecikme faizi için oran ve dönem birlikte girilmelidir.",
        (ValidationCodes.TooManyDecimals, "principal") => "Anapara en çok 6 ondalık basamak içerebilir.",
        (ValidationCodes.TooManyDecimals, "rate") => "Faiz oranı en çok 6 ondalık basamak içerebilir.",
        (InputErrorCodes.NotAnInteger, "term") => "Vade tam sayı (ay) olmalıdır.",
        (InputErrorCodes.NotAnInteger, "asOfMonth") => "Ay tam sayı olmalıdır.",
        (ValidationCodes.OutOfRange, "extraMonth") => "Ek ödeme ayı 1 ile vadenin bir eksiği arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "extraTry") => "Ek ödeme 0'dan büyük olmalı ve o ayın sonundaki kalan anaparayı geçmemelidir.",
        (ValidationCodes.TooManyDecimals, "extraTry") => "Ek ödeme en çok 6 ondalık basamak içerebilir.",
        (InputErrorCodes.NotAnInteger, "extraMonth") => "Ek ödeme ayı tam sayı olmalıdır.",
        (ValidationCodes.OutOfRange, "prepayments") => "Ek ödeme sayısı 1 ile 60 arasında olmalıdır.",
        (InputErrorCodes.AmbiguousPrepayment, _) => "Ek ödemeler ya tek ay ve tutar alanıyla ya da liste olarak gönderilmelidir; ikisi birlikte olmaz.",
        (ValidationCodes.OutOfRange, { } f) when IsItem(f, "month") => "Ek ödeme ayı 1 ile vadenin bir eksiği arasında, önceki ek ödemelerden sonra kalan planın içinde ve bir öncekinden büyük olmalıdır.",
        (ValidationCodes.OutOfRange, { } f) when IsItem(f, "amount") => "Ek ödeme 0'dan büyük olmalı ve o ayın sonundaki kalan anaparayı geçmemelidir.",
        (ValidationCodes.TooManyDecimals, { } f) when IsItem(f, "amount") => "Ek ödeme en çok 6 ondalık basamak içerebilir.",
        (InputErrorCodes.NotAnInteger, { } f) when IsItem(f, "month") => "Ek ödeme ayı tam sayı olmalıdır.",
        (ValidationCodes.UnknownEffect, _) => "Ek ödemenin etkisi vadeyi kısaltmak ya da taksiti düşürmek olmalıdır.",
        (InputErrorCodes.InvalidInterestKind, _) => "Faiz türü bileşik ya da basit olmalıdır.",
        (ValidationCodes.OutOfRange, "interestKind") => "Faiz türü bileşik ya da basit olmalıdır.",
        (ValidationCodes.UnsupportedInterestKind, _) => "Basit faizde erken ödeme hesaplanmaz; bileşik faizi seçin.",
        (ValidationCodes.UnsupportedEffect, _) => "Tek ödemeli borçta vade kısaltılamaz; taksiti düşürmeyi seçin.",
        (InputErrorCodes.Required, _) => "Bu alan boş bırakılamaz.",
        (InputErrorCodes.NotANumber, _) => "Geçerli bir sayı girin.",
        (InputErrorCodes.TooManyDigits, _) => "Değer çok fazla basamak içeriyor; daha kısa girin.",
        (InputErrorCodes.NotAnInteger, _) => "Üye sayısı tam sayı olmalıdır.",
        (ValidationCodes.OutOfRange, "memberCount") => "Üye sayısı 0 ile 10.000.000 arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "duesIncreaseRate") => "Artış oranı −%50 ile +%200 arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "initialFund") => "Başlangıç sandık gelir büyüklüğü 0 ile 1.000.000.000.000 TRY arasında olmalıdır.",
        (ValidationCodes.OutOfRange, "monthlyDues") => "Aylık aidat 0 ile 1.000.000.000.000 TRY arasında olmalıdır.",
        (ValidationCodes.TooManyDecimals, "duesIncreaseRate") => "Artış oranı en çok 2 ondalık basamak içerebilir (örn. %12,50).",
        (ValidationCodes.TooManyDecimals, _) => "Tutar en çok 2 ondalık basamak içerebilir.",
        (ValidationCodes.ResultTooLarge, _) => "Sonuç hesaplanamayacak kadar büyük; değerleri küçültün.",
        (InputErrorCodes.NameRequired, _) => "Senaryo adı boş olamaz.",
        (InputErrorCodes.NameTooLong, _) => "Senaryo adı en çok 100 karakter olabilir.",
        (InputErrorCodes.NameInvalidCharacters, _) => "Senaryo adı denetim karakteri içeremez.",
        (InputErrorCodes.NameInvisibleCharacters, _) => "Senaryo adı görünmez biçim karakteri içeremez.",
        (InputErrorCodes.NameTaken, _) => "Bu ada sahip bir senaryo zaten kayıtlı; başka bir ad girin.",
        (InputErrorCodes.LoanScenarioLimit, _) => "Kayıtlı borç sınırına ulaşıldı (en çok 50); birini silip tekrar deneyin.",
        (InputErrorCodes.NotFound, _) => "Senaryo bulunamadı.",
        (InputErrorCodes.ComparisonTooFew, _) => "Karşılaştırmak için en az 2 senaryo seçin.",
        (InputErrorCodes.ComparisonTooMany, _) => "En çok 5 senaryo karşılaştırılabilir.",
        (InputErrorCodes.ComparisonDuplicate, _) => "Aynı senaryo bir kereden fazla seçilemez.",
        (InputErrorCodes.ComparisonInvalidId, _) => "Senaryo kimliği geçersiz.",
        (InputErrorCodes.ReferenceNotSelected, _) => "Referans senaryo seçilen senaryolardan biri olmalıdır.",
        _ => "Geçersiz değer.",
    };

    /// <summary>A field of one extra payment in the list (spec 0083): <c>prepayments[1].month</c>.</summary>
    private static bool IsItem(string field, string name) => field.StartsWith("prepayments[", StringComparison.Ordinal) && field.EndsWith("]." + name, StringComparison.Ordinal);

    /// <summary>413 ProblemDetails (spec 0012): a Turkish title and the stable code; nothing of the body, the path or an exception.</summary>
    public static IResult RequestTooLarge() =>
        Results.Problem(
            title: "İstek çok büyük.",
            statusCode: StatusCodes.Status413PayloadTooLarge,
            extensions: new Dictionary<string, object?> { ["code"] = "requestTooLarge" });

    /// <summary>400 ProblemDetails (spec 0020): the body's chunked framing is broken; a Turkish title and the stable code, nothing of the exception, the body or the path.</summary>
    public static IResult RequestBodyInvalid() =>
        Results.Problem(
            title: "İstek gövdesi geçersiz.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?> { ["code"] = "requestBodyInvalid" });

    /// <summary>400 ProblemDetails: <c>errors</c> maps a field to Turkish messages, <c>codes</c> to the stable codes.</summary>
    public static IResult Validation(IReadOnlyList<ValidationError> errors)
    {
        var messages = errors.GroupBy(e => e.Field).ToDictionary(g => g.Key, g => g.Select(e => For(e.Field, e.Code)).ToArray());
        var problem = new HttpValidationProblemDetails(messages)
        {
            Title = "Girdi geçersiz.",
            Status = StatusCodes.Status400BadRequest,
        };
        problem.Extensions["codes"] = errors.GroupBy(e => e.Field).ToDictionary(g => g.Key, g => g.Select(e => e.Code).ToArray());
        return TypedResults.Problem(problem);
    }
}
