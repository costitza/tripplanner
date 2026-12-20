using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TripPlanner.Helpers;
using TripPlanner.Models;

namespace TripPlanner.Services;

public class TripSummaryResult
{
    public bool Success { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}

public interface ITripSummaryService
{
    Task<TripSummaryResult> GenerateSummaryAsync(Trip trip);
}

public class GeminiTripSummaryService : ITripSummaryService
{
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";
    private const string ModelName = "gemini-3.5-flash-lite";

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<GeminiTripSummaryService> _logger;

    public GeminiTripSummaryService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiTripSummaryService> logger)
    {
        _httpClient = httpClient;
        _apiKey = configuration["GoogleAI:ApiKey"] ?? string.Empty;
        _logger = logger;

        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("x-goog-api-key", _apiKey);
        }
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.Timeout = TimeSpan.FromSeconds(20);
    }

    public async Task<TripSummaryResult> GenerateSummaryAsync(Trip trip)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("GoogleAI:ApiKey nu este configurat.");
            return new TripSummaryResult { ErrorMessage = "Serviciul AI nu este configurat." };
        }

        try
        {
            var requestBody = new GoogleAiRequest
            {
                Contents = [new GoogleAiContent { Parts = [new GoogleAiPart { Text = BuildPrompt(trip) }] }],
                GenerationConfig = new GoogleAiGenerationConfig { MaxOutputTokens = 2048 }
            };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            _logger.LogInformation("Trimitem cererea de rezumat către Google AI pentru călătoria {TripId}", trip.Id);
            var response = await _httpClient.PostAsync($"{BaseUrl}{ModelName}:generateContent", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Eroare Google AI: {StatusCode} - {Content}", response.StatusCode, responseContent);
                return new TripSummaryResult { ErrorMessage = $"Serviciul AI a răspuns cu eroarea {(int)response.StatusCode}." };
            }

            var googleResponse = JsonSerializer.Deserialize<GoogleAiResponse>(responseContent);
            var text = googleResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

            if (string.IsNullOrWhiteSpace(text))
            {
                return new TripSummaryResult { ErrorMessage = "Serviciul AI a trimis un răspuns gol." };
            }

            return new TripSummaryResult { Success = true, Summary = text.Replace("**", string.Empty).Trim() };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eroare la generarea rezumatului călătoriei {TripId}", trip.Id);
            return new TripSummaryResult { ErrorMessage = "Serviciul AI nu a putut fi contactat. Încearcă din nou." };
        }
    }

    private static string BuildPrompt(Trip trip)
    {
        var lines = trip.Activities
            .OrderBy(a => a.StartDate)
            .Select(a => $"- {a.StartDate:dd.MM.yyyy HH:mm} – {a.EndDate:dd.MM.yyyy HH:mm} | {a.Title} | Status: {a.Status.GetDisplayName()} | {a.Description}");

        return $"""
            Ești un asistent care rezumă itinerariul unei călătorii de grup.
            Scrie în limba română un raport scurt, de cel mult 200 de cuvinte:
            - grupează activitățile pe zile, în ordine cronologică, cu data fiecărei zile;
            - pentru fiecare zi, spune ce este finalizat și ce mai rămâne de făcut;
            - la final, scrie o concluzie de 1-2 propoziții despre progresul călătoriei.
            Folosește doar text simplu, fără markdown și fără asteriscuri.

            Călătoria: {trip.Title}, destinația {trip.Destination}, {trip.StartDate:dd.MM.yyyy} – {trip.EndDate:dd.MM.yyyy}.
            Activitățile:
            {string.Join("\n", lines)}
            """;
    }
}

public class GoogleAiRequest
{
    [JsonPropertyName("contents")]
    public List<GoogleAiContent> Contents { get; set; } = new();

    [JsonPropertyName("generationConfig")]
    public GoogleAiGenerationConfig? GenerationConfig { get; set; }
}

public class GoogleAiContent
{
    [JsonPropertyName("parts")]
    public List<GoogleAiPart> Parts { get; set; } = new();
}

public class GoogleAiPart
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class GoogleAiGenerationConfig
{
    [JsonPropertyName("maxOutputTokens")]
    public int MaxOutputTokens { get; set; } = 1024;
}

public class GoogleAiResponse
{
    [JsonPropertyName("candidates")]
    public List<GoogleAiCandidate>? Candidates { get; set; }
}

public class GoogleAiCandidate
{
    [JsonPropertyName("content")]
    public GoogleAiContent? Content { get; set; }
}