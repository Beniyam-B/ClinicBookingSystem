using System.Security.Claims;
using ClinicBooking.Api.Common;

namespace ClinicBooking.Api.Authorization;

public sealed record CurrentUser(int UserId, string Role, int? PatientId, int? DoctorId)
{
    public bool IsAdmin => Role == Roles.Admin;
    public bool IsDoctor => Role == Roles.Doctor;
    public bool IsPatient => Role == Roles.Patient;
    public bool IsStaff => IsAdmin || IsDoctor;
}

public static class UserClaimsExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        if (!int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
            throw new ForbiddenException("The access token does not identify a user.");

        var role = principal.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        return new CurrentUser(userId, role, ReadId(principal, UserClaims.PatientId), ReadId(principal, UserClaims.DoctorId));
    }

    private static int? ReadId(ClaimsPrincipal principal, string claimType) =>
        int.TryParse(principal.FindFirst(claimType)?.Value, out var id) ? id : null;
}