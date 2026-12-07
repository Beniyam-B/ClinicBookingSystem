namespace ClinicBooking.Api.Common;

// Consultation fee rules. Plain functions on simple values: no web, no database and no stored state,
// so every method gives the same answer for the same input.
public static class FeeCalculator
{
    public const decimal RegistrationFeeEtb = 50m;      // added once, on a patient's first visit

    private const decimal ChildRate = 0.50m;            // under 5
    private const decimal SeniorRate = 0.30m;           // 65 and over
    private const decimal InsuredRate = 0.40m;
    private const decimal FollowUpRate = 0.50m;         // a return visit within 14 days

    // The base fee of a specialty. Returns false for a specialty the clinic does not have: no exception, no guessing.
    public static bool TryGetBaseFee(string? specialty, out decimal feeEtb)
    {
        feeEtb = specialty?.Trim().ToLowerInvariant() switch
        {
            "general" => 300m,
            "pediatrics" => 400m,
            "gynecology" => 500m,
            "dermatology" => 450m,
            "cardiology" => 600m,
            _ => 0m                                      // also matches null
        };

        return feeEtb > 0m;
    }

    public static bool IsValidAge(int age) => age is >= 0 and <= 120;

    // Only one discount applies: the best one.
    public static decimal DiscountRate(int age, bool isInsured, bool isFollowUp)
    {
        decimal rate = age switch
        {
            < 5 => ChildRate,
            >= 65 => SeniorRate,
            _ => 0m
        };

        if (isInsured) rate = Math.Max(rate, InsuredRate);
        if (isFollowUp) rate = Math.Max(rate, FollowUpRate);

        return rate;
    }

    // Money is rounded to two decimals, half away from zero.
    public static decimal Round(decimal amountEtb) => Math.Round(amountEtb, 2, MidpointRounding.AwayFromZero);

    // y or yes is true. n, no or a blank answer is false. Anything else is not an answer.
    public static bool TryParseYesNo(string? text, out bool value)
    {
        value = false;

        switch (text?.Trim().ToLowerInvariant())
        {
            case "y":
            case "yes":
                value = true;
                return true;

            case "n":
            case "no":
            case "":
            case null:
                return true;

            default:
                return false;
        }
    }
}
