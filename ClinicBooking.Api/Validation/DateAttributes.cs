using System.ComponentModel.DataAnnotations;

namespace ClinicBooking.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class FutureDateAttribute : ValidationAttribute
{
    public FutureDateAttribute() : base("{0} must be in the future.") { }

    public override bool IsValid(object? value) => value switch
    {
        null => true,
        DateTimeOffset dto => dto > DateTimeOffset.UtcNow,
        DateTime dt => dt.ToUniversalTime() > DateTime.UtcNow,
        DateOnly d => d > DateOnly.FromDateTime(DateTime.UtcNow),
        _ => false
    };
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PastDateAttribute : ValidationAttribute
{
    public PastDateAttribute() : base("{0} must be a valid date in the past.") { }

    public override bool IsValid(object? value) => value switch
    {
        null => true,
        DateOnly d => d >= new DateOnly(1900, 1, 1) && d < DateOnly.FromDateTime(DateTime.UtcNow),
        DateTime dt => dt.Year >= 1900 && dt.ToUniversalTime() < DateTime.UtcNow,
        _ => false
    };
}