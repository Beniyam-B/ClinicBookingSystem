using System.ComponentModel.DataAnnotations;
using ClinicBooking.Api.Validation;

namespace ClinicBooking.Api.DTOs;

public sealed class RegisterRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{8,}$", ErrorMessage = "Password must be at least 8 characters and contain a letter and a digit.")]
    public string Password { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, PastDate]
    public DateOnly? DateOfBirth { get; set; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc, string Role, int? PatientId, int? DoctorId);

public sealed record UserInfoDto(int UserId, string? Email, string Role, int? PatientId, int? DoctorId);