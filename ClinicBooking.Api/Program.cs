var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Day 51: a first server with no controllers yet. Day 54 moves all of this into controllers and services.
var doctors = new[]
{
    new { Id = 1, Name = "Dr. Almaz Bekele",    Specialty = "General",     FeeEtb = 300m },
    new { Id = 2, Name = "Dr. Dawit Tesfaye",   Specialty = "Cardiology",  FeeEtb = 600m },
    new { Id = 3, Name = "Dr. Tigist Alemu",    Specialty = "Pediatrics",  FeeEtb = 400m },
    new { Id = 4, Name = "Dr. Samuel Girma",    Specialty = "General",     FeeEtb = 300m },
    new { Id = 5, Name = "Dr. Hana Mekonnen",   Specialty = "Gynecology",  FeeEtb = 500m },
    new { Id = 6, Name = "Dr. Yonas Haile",     Specialty = "Dermatology", FeeEtb = 450m },
    new { Id = 7, Name = "Dr. Selam Kebede",    Specialty = "Pediatrics",  FeeEtb = 400m },
    new { Id = 8, Name = "Dr. Abel Worku",      Specialty = "Cardiology",  FeeEtb = 600m }
};

// GET /api/v1/health -> 200
app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok", utcNow = DateTime.UtcNow }));

// GET /api/v1/doctors?page=1&limit=5 -> 200, or 400 if the paging is out of range
app.MapGet("/api/v1/doctors", (int? page, int? limit) =>
{
    var pageNumber = page ?? 1;
    var pageSize = limit ?? 5;

    if (pageNumber < 1 || pageSize < 1 || pageSize > 50)
    {
        return Results.BadRequest(new { message = "page must be 1 or more, and limit must be between 1 and 50." });
    }

    var items = doctors
        .OrderBy(d => d.Name)                      // always order before paging
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToList();

    return Results.Ok(new { data = items, page = pageNumber, pageSize, total = doctors.Length });
});

// GET /api/v1/doctors/3 -> 200, or 404 if there is no such doctor
app.MapGet("/api/v1/doctors/{id:int}", (int id) =>
{
    var found = doctors.FirstOrDefault(d => d.Id == id);

    return found is null
        ? Results.NotFound(new { message = $"Doctor {id} does not exist." })
        : Results.Ok(found);
});

app.Run();
