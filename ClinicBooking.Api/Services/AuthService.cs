using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

public sealed class AuthService(ClinicStore store, IPasswordHasher hasher, ITokenService tokens, ILogger<AuthService> logger) : IAuthService
{
    public Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var hash = hasher.Hash(request.Password);
        AppUser user;

        lock (store.UserLock)
        {
            if (store.FindUserByEmail(email) is not null)
                throw new ConflictException("An account with this email already exists.");

            var patient = new Patient
            {
                Id = store.NextPatientId(),
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = request.Phone.Trim(),
                DateOfBirth = request.DateOfBirth!.Value
            };
            store.Patients[patient.Id] = patient;
            user = store.AddUser(email, hash, Roles.Patient, patientId: patient.Id);
        }

        logger.LogInformation("Registered patient account {UserId}", user.Id);
        return Task.FromResult(BuildResponse(user));
    }

    public Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = store.FindUserByEmail(request.Email.Trim());
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Failed login attempt");
            throw new AuthenticationFailedException("Invalid email or password.");
        }

        logger.LogInformation("User {UserId} logged in as {Role}", user.Id, user.Role);
        return Task.FromResult(BuildResponse(user));
    }

    private AuthResponse BuildResponse(AppUser user)
    {
        var (token, expires) = tokens.Create(user);
        return new AuthResponse(token, "Bearer", expires, user.Role, user.PatientId, user.DoctorId);
    }
}