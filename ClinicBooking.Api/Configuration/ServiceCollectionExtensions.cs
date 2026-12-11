using System.Text;
using System.Threading.RateLimiting;
using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace ClinicBooking.Api.Configuration;

public static class ServiceCollectionExtensions
{
    public const string CorsPolicy = "Frontend";
    public const string AuthRateLimit = "auth";

    public static IServiceCollection AddClinicOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtOptions>().Bind(config.GetSection(JwtOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<UploadOptions>().Bind(config.GetSection(UploadOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.Configure<EmailOptions>(config.GetSection(EmailOptions.Section));
        services.Configure<AiOptions>(config.GetSection(AiOptions.Section));
        services.Configure<ReminderOptions>(config.GetSection(ReminderOptions.Section));
        return services;
    }

    public static IServiceCollection AddClinicServices(this IServiceCollection services)
    {
        services.AddSingleton<ClinicStore>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();

        services.AddSingleton<DevEmailSender>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<DevEmailSender>());
        services.AddSingleton<IEmailOutbox>(sp => sp.GetRequiredService<DevEmailSender>());

        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IAppointmentNotifier, AppointmentNotifier>();

        services.AddHttpClient<IAiTriageService, AiTriageService>(c => c.Timeout = TimeSpan.FromSeconds(15));
        services.AddHostedService<AppointmentReminderService>();
        return services;
    }

    public static IServiceCollection AddClinicSecurity(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtOptions.Section).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("Missing 'Jwt' configuration section.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                // SignalR sends the token as ?access_token= because browsers cannot set headers on WebSockets.
                o.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ctx =>
                    {
                        var token = ctx.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            ctx.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, p => p.RequireRole(Roles.Admin))
            .AddPolicy(Policies.StaffOnly, p => p.RequireRole(Roles.Admin, Roles.Doctor))
            .AddPolicy(Policies.PatientOnly, p => p.RequireRole(Roles.Patient))
            .AddPolicy(Policies.CanBook, p => p.RequireRole(Roles.Patient, Roles.Admin));

        var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddFixedWindowLimiter(AuthRateLimit, opt =>
            {
                opt.PermitLimit = 20;
                opt.Window = TimeSpan.FromMinutes(1);
                opt.QueueLimit = 0;
            });
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 300,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        return services;
    }

    public static IServiceCollection AddClinicSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Clinic Booking API",
                Version = "v1",
                Description = "Doctors, patients and appointments with JWT auth, uploads, notifications, real-time updates and AI triage."
            });

            o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken returned by POST /api/v1/auth/login."
            });

            o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });
        return services;
    }
}