using Microsoft.Extensions.Options;
using SkillHorizon.Hosting;

namespace SkillHorizon.LearningPath;

public sealed class GeminiApiKeyResolver(IOptions<GeminiLearningPathOptions> options, ISecretStore secretStore)
{
    public async Task<string?> TryGetApiKeyAsync(CancellationToken cancellationToken)
    {
        if (UseFileBackedAi())
            return null;

        var direct = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(direct))
            return direct.Trim();

        try
        {
            return await secretStore
                .GetRequiredAsync(options.Value.ApiKeySecretName, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken) =>
        !string.IsNullOrWhiteSpace(await TryGetApiKeyAsync(cancellationToken).ConfigureAwait(false));

    private static bool UseFileBackedAi()
    {
        if (string.Equals(
                Environment.GetEnvironmentVariable("SKILLHORIZON_LEARNING_PATH_FILE_AI"),
                "1",
                StringComparison.Ordinal))
            return true;

        return string.Equals(
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            "Test",
            StringComparison.OrdinalIgnoreCase);
    }
}