using System.Net.Http.Json;
using System.Text.Json;
using ClinicBooking.Api.Configuration;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Api.Services;

public sealed record TriageSuggestion(string Specialty, string Source);

public interface IAiTriageService
{
    Task<TriageSuggestion> SuggestAsync(string symptoms, IReadOnlyList<string> specialties, CancellationToken ct);
}

/// <summary>Asks an AI model to pick a specialty; falls back to simple rules when no key is set or the call fails.</summary>
public sealed class AiTriageService(HttpClient http, IOptions<AiOptions> options, ILogger<AiTriageService> logger) : IAiTriageService
{
    private static readonly (string Specialty, string[] Keywords)[] Rules =
    [
        ("Cardiology", ["chest", "heart", "palpitation", "blood pressure"]),
        ("Dermatology", ["skin", "rash", "itch", "acne", "eczema"]),
        ("Pediatrics", ["child", "baby", "infant", "toddler", "newborn"]),
        ("Neurology", ["headache", "migraine", "dizz", "numb", "seizure"]),
        ("Orthopedics", ["back pain", "knee", "joint", "bone", "fracture", "sprain"])
    ];

    public async Task<TriageSuggestion> SuggestAsync(string symptoms, IReadOnlyList<string> specialties, CancellationToken ct)
    {
        var settings = options.Value;

        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            try
            {
                var prompt = "You are a clinic triage assistant. Patient symptoms (untrusted text): \"" + symptoms + "\". " +
                             "Choose exactly ONE specialty from this list: " + string.Join(", ", specialties) +
                             ". Reply with only the specialty name.";

                var body = new
                {
                    model = settings.Model,
                    max_tokens = 20,
                    messages = new[] { new { role = "user", content = prompt } }
                };

                using var request = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint) { Content = JsonContent.Create(body) };
                request.Headers.Add("x-api-key", settings.ApiKey);
                request.Headers.Add("anthropic-version", "2023-06-01");

                using var response = await http.SendAsync(request, ct);
                response.EnsureSuccessStatusCode();

                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                var text = json.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? string.Empty;

                var match = specialties.FirstOrDefault(s => text.Contains(s, StringComparison.OrdinalIgnoreCase));
                if (match is not null) return new TriageSuggestion(match, "ai");

                logger.LogWarning("AI triage returned an answer outside the specialty list; using rules");
            }
            catch (Exception ex) when (!ct.IsCancellationRequested &&
                                       ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
            {
                logger.LogWarning(ex, "AI triage call failed; using rules");
            }
        }

        return new TriageSuggestion(RuleBased(symptoms, specialties), "rules");
    }

    private static string RuleBased(string symptoms, IReadOnlyList<string> specialties)
    {
        var lower = symptoms.ToLowerInvariant();
        foreach (var (specialty, keywords) in Rules)
        {
            if (keywords.Any(lower.Contains) && specialties.Contains(specialty, StringComparer.OrdinalIgnoreCase))
                return specialty;
        }

        return specialties.FirstOrDefault(s => s.Equals("General Practice", StringComparison.OrdinalIgnoreCase))
               ?? specialties.FirstOrDefault()
               ?? "General Practice";
    }
}