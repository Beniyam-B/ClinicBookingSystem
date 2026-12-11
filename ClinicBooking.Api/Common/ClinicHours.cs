namespace ClinicBooking.Api.Common;

public static class ClinicHours
{
    public static readonly TimeSpan Open = TimeSpan.FromHours(9);
    public static readonly TimeSpan Close = TimeSpan.FromHours(17);
    public const int SlotMinutes = 30;
}