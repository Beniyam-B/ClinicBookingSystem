using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Mappers;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Services;

public interface IDoctorService
{
    Task<PagedResult<DoctorDto>> GetAsync(string? specialty, string? search, int page, int pageSize);
    Task<DoctorDto> GetByIdAsync(int id);
    Task<IReadOnlyList<string>> GetSpecialtiesAsync();
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int doctorId, DateOnly date);
    Task<DoctorDto> CreateAsync(CreateDoctorRequest request);
}

public sealed class DoctorService(ClinicStore store, IPasswordHasher hasher, ILogger<DoctorService> logger) : IDoctorService
{
    public Task<PagedResult<DoctorDto>> GetAsync(string? specialty, string? search, int page, int pageSize)
    {
        IEnumerable<Doctor> query = store.Doctors.Values;

        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(d => d.Specialty.Equals(specialty.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

        var result = PagedResult<DoctorDto>.Create(query.OrderBy(d => d.FullName).Select(d => d.ToDto()), page, pageSize);
        return Task.FromResult(result);
    }

    public Task<DoctorDto> GetByIdAsync(int id)
    {
        if (!store.Doctors.TryGetValue(id, out var doctor))
            throw new NotFoundException($"Doctor {id} was not found.");
        return Task.FromResult(doctor.ToDto());
    }

    public Task<IReadOnlyList<string>> GetSpecialtiesAsync()
    {
        IReadOnlyList<string> list = store.Doctors.Values
            .Select(d => d.Specialty)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int doctorId, DateOnly date)
    {
        if (!store.Doctors.ContainsKey(doctorId))
            throw new NotFoundException($"Doctor {doctorId} was not found.");

        var dayStart = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var booked = store.Appointments.Values
            .Where(a => a.DoctorId == doctorId && a.Status == AppointmentStatus.Scheduled && a.StartTime.Date == dayStart.Date)
            .ToList();

        var slots = new List<SlotDto>();
        var step = TimeSpan.FromMinutes(ClinicHours.SlotMinutes);
        for (var start = dayStart + ClinicHours.Open; start + step <= dayStart + ClinicHours.Close; start += step)
        {
            var slotStart = start;
            var slotEnd = start + step;
            if (slotStart <= DateTime.UtcNow) continue;
            if (booked.Any(a => a.StartTime < slotEnd && slotStart < a.EndTime)) continue;
            slots.Add(new SlotDto(slotStart, slotEnd));
        }

        return Task.FromResult<IReadOnlyList<SlotDto>>(slots);
    }

    public Task<DoctorDto> CreateAsync(CreateDoctorRequest request)
    {
        var email = request.Email.Trim();
        var hash = hasher.Hash(request.Password);
        Doctor doctor;

        lock (store.UserLock)
        {
            if (store.FindUserByEmail(email) is not null)
                throw new ConflictException("An account with this email already exists.");

            doctor = new Doctor
            {
                Id = store.NextDoctorId(),
                FullName = request.FullName.Trim(),
                Specialty = request.Specialty.Trim(),
                Email = email
            };
            store.Doctors[doctor.Id] = doctor;
            store.AddUser(email, hash, Roles.Doctor, doctorId: doctor.Id);
        }

        logger.LogInformation("Doctor {DoctorId} created", doctor.Id);
        return Task.FromResult(doctor.ToDto());
    }
}