using System.Text.Json.Serialization;
using ClinicBooking.Api.Configuration;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.Middleware;
using ClinicBooking.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddSimpleConsole(o =>
{
    o.IncludeScopes = true;
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss ";
});

builder.Services
    .AddClinicOptions(builder.Configuration)
    .AddClinicServices()
    .AddClinicSecurity(builder.Configuration)
    .AddClinicSwagger();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSignalR();

var app = builder.Build();

SeedData.Apply(app.Services.GetRequiredService<ClinicStore>(), app.Services.GetRequiredService<IPasswordHasher>());

app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<AppointmentHub>("/hubs/appointments");

app.Run();