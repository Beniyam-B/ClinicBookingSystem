using System.ComponentModel.DataAnnotations;
using ClinicBooking.Api.Models;
using ClinicBooking.Api.Validation;

namespace ClinicBooking.Api.DTOs;

public sealed record DoctorDto(int Id, string FullName, string Specialty, string Email);

public sealed record PatientDto(int Id, string FullName, string Email, string Phone, DateOnly DateOfBirth);

public sealed record SlotDto(DateTime StartTime, DateTime EndTime);

public sealed record AppointmentDto(
    int Id,
    int PatientId,
    string PatientName,
    int DoctorId,
    string DoctorName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    string Reason,
    AppointmentStatus Status);

public sealed record DocumentDto(int Id, int PatientId, string FileName, string ContentType, long SizeBytes, DateTime UploadedAtUtc);

public sealed record TriageResponse(string SuggestedSpecialty, string Source, string Disclaimer, IReadOnlyList<DoctorDto> Doctors);

public sealed class CreateDoctorRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 2)]
    public string Specialty { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public sealed class CreateAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    /// <summary>Only used when staff book on behalf of a patient.</summary>
    public int? PatientId { get; set; }

    [Required, FutureDate]
    public DateTimeOffset? StartTime { get; set; }

    [Range(15, 60)]
    public int DurationMinutes { get; set; } = 30;

    [Required, StringLength(200, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class UpdateStatusRequest
{
    [Required]
    public AppointmentStatus? Status { get; set; }
}

public sealed class AppointmentQuery
{
    public AppointmentStatus? Status { get; set; }
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}

public sealed class TriageRequest
{
    [Required, StringLength(1000, MinimumLength = 5)]
    public string Symptoms { get; set; } = string.Empty;
}