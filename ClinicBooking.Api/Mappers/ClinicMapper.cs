using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Mappers;

public static class ClinicMapper
{
    public static DoctorDto ToDto(this Doctor d) => new(d.Id, d.FullName, d.Specialty, d.Email);

    public static PatientDto ToDto(this Patient p) => new(p.Id, p.FullName, p.Email, p.Phone, p.DateOfBirth);

    public static AppointmentDto ToDto(this Appointment a) => new(
        a.Id, a.PatientId, a.Patient?.FullName ?? string.Empty,
        a.DoctorId, a.Doctor?.FullName ?? string.Empty,
        a.StartTime, a.EndTime, a.DurationMinutes, a.Reason, a.Status);

    public static DocumentDto ToDto(this PatientDocument d) =>
        new(d.Id, d.PatientId, d.OriginalFileName, d.ContentType, d.SizeBytes, d.UploadedAtUtc);
}