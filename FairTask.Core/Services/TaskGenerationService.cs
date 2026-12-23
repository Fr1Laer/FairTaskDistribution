using System.Net.Http.Json;
using System.Text.Json;
using FairTask.Core.Models;

namespace FairTask.Core.Services;

public sealed record GeneratedTask(string Name, string Description, TaskDifficulty Difficulty, int EstimatedHours);

/// <summary>
/// API vääris veateate (nt vale mudeli nimi või keelatud võti), millega kaasa saab serveri sõnumi.
/// </summary>
public sealed class GeminiApiException(int statusCode, string serverMessage)
    : HttpRequestException($"Gemini API ({statusCode}): {serverMessage}");

public sealed class TaskGenerationService(HttpClient httpClient, string apiKey, string model)
{
    /// <summary>
    /// Rakenduse kasutatav ainus Gemini mudel. Mudelit ei seadistata
    /// käsitsi, see on konstant; väärtus kuvatakse ka seadiste aknas.
    /// </summary>
    public const string DefaultModel = "gemini-3.5-flash-lite";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<List<GeneratedTask>> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0,
                responseMimeType = "application/json",
                responseSchema = new
                {
                    type = "array",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            name = new { type = "string" },
                            description = new { type = "string" },
                            difficulty = new { type = "string", @enum = new[] { "Easy", "Medium", "Hard" } },
                            estimatedHours = new { type = "integer" }
                        },
                        required = new[] { "name", "description", "difficulty", "estimatedHours" }
                    }
                }
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
        using var response = await httpClient.PostAsJsonAsync(url, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new GeminiApiException((int)response.StatusCode, ExtractErrorMessage(errorBody));
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var text = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        var items = JsonSerializer.Deserialize<List<GeneratedTaskDto>>(text ?? "[]", JsonOptions) ?? [];
        return items
            .Where(t => !string.IsNullOrWhiteSpace(t.Name))
            .Select(t => new GeneratedTask(
                t.Name.Trim(),
                t.Description?.Trim() ?? string.Empty,
                Enum.TryParse<TaskDifficulty>(t.Difficulty, ignoreCase: true, out var difficulty) ? difficulty : TaskDifficulty.Medium,
                t.EstimatedHours > 0 ? t.EstimatedHours : 1))
            .ToList();
    }

    private static string ExtractErrorMessage(string errorBody)
    {
        try
        {
            using var document = JsonDocument.Parse(errorBody);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? errorBody;
            }
        }
        catch (JsonException)
        {
            // Vastus ei olnud JSON — kasutame algset teksti.
        }
        return string.IsNullOrWhiteSpace(errorBody) ? "Tundmatu viga." : errorBody;
    }

    private sealed class GeneratedTaskDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Difficulty { get; set; }
        public int EstimatedHours { get; set; }
    }
}