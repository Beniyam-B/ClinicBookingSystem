using System.Net;
using System.Net.Http.Json;

// Concurrency demo: 10 parallel requests try to book the SAME slot. Exactly one must win (201), the rest get 409.
// Start the API first (F5 / dotnet run), then run this project. Optional arg: base URL of the API.
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5300";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

var login = await http.PostAsJsonAsync("api/v1/auth/login", new { email = "abel@example.com", password = "Patient#12345" });
login.EnsureSuccessStatusCode();
var auth = await login.Content.ReadFromJsonAsync<LoginResult>() ?? throw new InvalidOperationException("Empty login response.");
http.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);

var start = DateTime.UtcNow.Date.AddDays(Random.Shared.Next(30, 300)).AddHours(11);
Console.WriteLine($"Firing 10 parallel bookings for doctor 1 at {start:u} ...");

var attempts = Enumerable.Range(1, 10).Select(i => http.PostAsJsonAsync("api/v1/appointments", new
{
    doctorId = 1,
    startTime = start,
    durationMinutes = 30,
    reason = $"Concurrent attempt {i}"
}));
var responses = await Task.WhenAll(attempts);

foreach (var group in responses.GroupBy(r => (int)r.StatusCode).OrderBy(g => g.Key))
    Console.WriteLine($"HTTP {group.Key}: {group.Count()} request(s)");

Console.WriteLine(responses.Count(r => r.StatusCode == HttpStatusCode.Created) == 1
    ? "PASS: exactly one booking succeeded."
    : "FAIL: expected exactly one 201 Created.");

record LoginResult(string AccessToken);