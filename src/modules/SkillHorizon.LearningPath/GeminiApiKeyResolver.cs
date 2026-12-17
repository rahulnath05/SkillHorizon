using Microsoft.Extensions.Options;
using SkillHorizon.Hosting;

namespace SkillHorizon.LearningPath;

public sealed class GeminiApiKeyResolver(IOptions<GeminiLearningPathOptions> options, ISecretStore secretStore)
{
    public async Task<string?> TryGetApiKeyAsync(CancellationToken cancellationToken)
    {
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
}