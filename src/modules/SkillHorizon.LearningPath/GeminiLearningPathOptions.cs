namespace SkillHorizon.LearningPath;

public sealed class GeminiLearningPathOptions
{
    public const string SectionName = "LearningPath:Gemini";

    /// <summary>Secret store name; env SKILLHORIZON_SECRET_{NAME} or SkillHorizon:Secrets:{name}.</summary>
    public string ApiKeySecretName { get; set; } = "gemini-api-key";

    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    public int MaxOutputTokensWriter { get; set; } = 8192;

    public int MaxOutputTokensExtender { get; set; } = 2048;

    public int MaxOutputTokensChecker { get; set; } = 2048;

    public int MaxRetryAttempts { get; set; } = 3;

    public int InitialRetryDelayMs { get; set; } = 500;
}