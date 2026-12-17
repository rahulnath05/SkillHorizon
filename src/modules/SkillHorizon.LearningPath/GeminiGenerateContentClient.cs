using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class GeminiGenerateContentClient(
    HttpClient httpClient,
    IOptions<GeminiLearningPathOptions> options,
    ILogger<GeminiGenerateContentClient> logger)
{
    public async Task<JsonDocument> GenerateJsonAsync(
        string apiKey,
        string systemInstruction,
        string userJson,
        int maxOutputTokens,
        CancellationToken cancellationToken)
    {
        var model = options.Value.Model.Trim();
        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/models/{Uri.EscapeDataString(model)}:generateContent";

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = systemInstruction } } },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = userJson } },
                },
            },
            generationConfig = new
            {
                maxOutputTokens,
                temperature = 0.35,
                responseMimeType = "application/json",
            },
        };

        var delays = options.Value.InitialRetryDelayMs;
        var maxAttempts = Math.Max(1, options.Value.MaxRetryAttempts);
        Exception? lastError = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Content = JsonContent.Create(body);

            HttpResponseMessage response;
            try
            {
                response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                lastError = ex;
                logger.LogWarning(ex, "Gemini request attempt {Attempt} failed", attempt);
                if (attempt >= maxAttempts)
                    throw;
                await DelayAsync(delays, cancellationToken).ConfigureAwait(false);
                delays *= 2;
                continue;
            }

            using (response)
            {
                var status = (int)response.StatusCode;
                if (status is 503 or 429 or 500)
                {
                    var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    lastError = new HttpRequestException($"Gemini returned {status}: {detail}");
                    logger.LogWarning("Gemini attempt {Attempt} HTTP {Status}", attempt, status);
                    if (attempt >= maxAttempts)
                        throw lastError;
                    await DelayAsync(delays, cancellationToken).ConfigureAwait(false);
                    delays *= 2;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    throw new HttpRequestException(
                        $"Gemini returned {(int)response.StatusCode} ({response.StatusCode}): {detail}");
                }

                using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
                if (doc is null)
                    throw new InvalidOperationException("Gemini returned an empty body.");

                var text = ExtractText(doc.RootElement);
                return GeminiJsonResponseParser.ParseModelJson(text);
            }
        }

        throw lastError ?? new InvalidOperationException("Gemini request failed.");
    }

    private static string ExtractText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new InvalidOperationException("Gemini returned no candidates.");

        var parts = candidates[0].GetProperty("content").GetProperty("parts");
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var textProp))
                return textProp.GetString() ?? "";
        }

        throw new InvalidOperationException("Gemini candidate had no text part.");
    }

    private static Task DelayAsync(int ms, CancellationToken cancellationToken) =>
        Task.Delay(Math.Clamp(ms, 100, 30_000), cancellationToken);
}