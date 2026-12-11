using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Mappers;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Services;

public interface IAppointmentService
{
    Task<PagedResult<AppointmentDto>> GetAsync(AppointmentQuery query, CurrentUser user);
    Task<AppointmentDto> GetByIdAsync(int id, CurrentUser user);
    Task<AppointmentDto> BookAsync(CreateAppointmentRequest request, CurrentUser user, CancellationToken ct);
    Task<AppointmentDto> UpdateStatusAsync(int id, AppointmentStatus status, CurrentUser user, CancellationToken ct);
}

public sealed class AppointmentService(ClinicStore store, IAppointmentNotifier notifier, ILogger<AppointmentService> logger) : IAppointmentService
{
    public Task<PagedResult<AppointmentDto>> GetAsync(AppointmentQuery query, CurrentUser user)
    {
        IEnumerable<Appointment> q = store.Appointments.Values;

        if (user.IsPatient) q = q.Where(a => a.PatientId == user.PatientId);
        else if (user.IsDoctor) q = q.Where(a => a.DoctorId == user.DoctorId);

        if (query.Status is { } status) q = q.Where(a => a.Status == status);
        if (query.DoctorId is { } doctorId) q = q.Where(a => a.DoctorId == doctorId);
        if (query.PatientId is { } patientId) q = q.Where(a => a.PatientId == patientId);
        if (query.From is { } from) q = q.Where(a => a.StartTime >= from.UtcDateTime);
        if (query.To is { } to) q = q.Where(a => a.StartTime <= to.UtcDateTime);

        var page = PagedResult<AppointmentDto>.Create(q.OrderBy(a => a.StartTime).Select(a => a.ToDto()), query.Page, query.PageSize);
        return Task.FromResult(page);
    }

    public Task<AppointmentDto> GetByIdAsync(int id, CurrentUser user)
    {
        var appointment = Find(id);
        EnsureAccess(appointment, user);
        return Task.FromResult(appointment.ToDto());
    }

    public async Task<AppointmentDto> BookAsync(CreateAppointmentRequest request, CurrentUser user, CancellationToken ct)
    {
        var patientId = user.IsPatient
            ? user.PatientId ?? throw new ForbiddenException("Your account is not linked to a patient record.")
            : request.PatientId ?? throw new ValidationFailedException("PatientId is required when booking on behalf of a patient.");

        if (!store.Doctors.TryGetValue(request.DoctorId, out var doctor))
            throw new NotFoundException($"Doctor {request.DoctorId} was not found.");
        if (!store.Patients.TryGetValue(patientId, out var patient))
            throw new NotFoundException($"Patient {patientId} was not found.");

        var start = request.StartTime!.Value.UtcDateTime;
        var end = start.AddMinutes(request.DurationMinutes);
        ValidateSlot(start, end);

        Appointment appointment;
        await store.BookingGate.WaitAsync(ct);
        try
        {
            var doctorBusy = store.Appointments.Values.Any(a =>
                a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Scheduled && a.StartTime < end && start < a.EndTime);
            if (doctorBusy)
                throw new ConflictException("The doctor already has an appointment in that time range.");

            var patientBusy = store.Appointments.Values.Any(a =>
                a.PatientId == patient.Id && a.Status == AppointmentStatus.Scheduled && a.StartTime < end && start < a.EndTime);
            if (patientBusy)
                throw new ConflictException("The patient already has an appointment in that time range.");

            appointment = new Appointment
            {
                Id = store.NextAppointmentId(),
                PatientId = patient.Id,
                DoctorId = doctor.Id,
                StartTime = start,
                DurationMinutes = request.DurationMinutes,
                Reason = request.Reason.Trim(),
                Status = AppointmentStatus.Scheduled,
                Patient = patient,
                Doctor = doctor
            };
            store.Appointments[appointment.Id] = appointment;
            doctor.Appointments.Add(appointment);
            patient.Appointments.Add(appointment);
        }
        finally
        {
            store.BookingGate.Release();
        }

        logger.LogInformation("Appointment {AppointmentId} booked: doctor {DoctorId}, patient {PatientId}, start {Start:u}",
            appointment.Id, doctor.Id, patient.Id, start);

        await notifier.NotifyBookedAsync(appointment, ct);
        return appointment.ToDto();
    }

    public async Task<AppointmentDto> UpdateStatusAsync(int id, AppointmentStatus status, CurrentUser user, CancellationToken ct)
    {
        if (status == AppointmentStatus.Scheduled)
            throw new ValidationFailedException("Status can only be changed to Completed or Cancelled.");

        Appointment appointment;
        await store.BookingGate.WaitAsync(ct);
        try
        {
            appointment = Find(id);
            EnsureAccess(appointment, user);

            if (status == AppointmentStatus.Completed && user.IsPatient)
                throw new ForbiddenException("Only doctors or admins can mark an appointment as completed.");
            if (appointment.Status != AppointmentStatus.Scheduled)
                throw new ConflictException($"Only scheduled appointments can be changed (current status: {appointment.Status}).");

            appointment.Status = status;
        }
        finally
        {
            store.BookingGate.Release();
        }

        logger.LogInformation("Appointment {AppointmentId} changed to {Status} by user {UserId}", id, status, user.UserId);
        await notifier.NotifyStatusChangedAsync(appointment, ct);
        return appointment.ToDto();
    }

    private Appointment Find(int id) =>
        store.Appointments.TryGetValue(id, out var appointment)
            ? appointment
            : throw new NotFoundException($"Appointment {id} was not found.");

    private static void EnsureAccess(Appointment appointment, CurrentUser user)
    {
        var allowed = user.IsAdmin
                      || (user.IsPatient && appointment.PatientId == user.PatientId)
                      || (user.IsDoctor && appointment.DoctorId == user.DoctorId);
        if (!allowed)
            throw new ForbiddenException("You do not have access to this appointment.");
    }

    private static void ValidateSlot(DateTime start, DateTime end)
    {
        if (start <= DateTime.UtcNow)
            throw new ValidationFailedException("Appointments must start in the future.");
        if (start.Minute % ClinicHours.SlotMinutes != 0 || start.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new ValidationFailedException($"Appointments must start on a {ClinicHours.SlotMinutes}-minute boundary (for example 09:00 or 09:30).");
        if (start.TimeOfDay < ClinicHours.Open || end.Date != start.Date || end.TimeOfDay > ClinicHours.Close)
            throw new ValidationFailedException("Appointments must fall within clinic hours (09:00 to 17:00 UTC).");
    }
}