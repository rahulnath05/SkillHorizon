namespace SkillHorizon.Learning.Assistant;

/// <summary>
/// The employee assistant, section SkillHorizon:Assistant (ADR-019 to ADR-021).
/// With no provider set, the assistant works without a model: briefing, cards, chips and fixed answers.
/// Provider, endpoint, model and key stay in configuration (deployment and secrets). The rest are
/// defaults only: progress.assistant_setting overrides them, and L&D edit that table in Studio.
/// Everything the assistant says in fixed wording is in progress.assistant_text.
/// </summary>
public sealed class AssistantOptions
{
    public const string SectionName = "SkillHorizon:Assistant";

    /// <summary>The name the person sees. Changing it changes no data.</summary>
    public string Name { get; set; } = "HALO";

    /// <summary>What the name stands for, said once in the welcome. Empty to leave it out.</summary>
    public string NameMeaning { get; set; } = "Horizon Advisor for Level-up Opportunities";

    public string Introduction => string.IsNullOrWhiteSpace(NameMeaning) ? Name : $"{Name}, your {NameMeaning}";

    /// <summary>"" (not connected), "openai" or "azure-openai" (M1).</summary>
    public string Provider { get; set; } = "";

    /// <summary>Base address ending before /chat/completions. OpenAI: https://api.openai.com/v1. Azure: https://RESOURCE.openai.azure.com/openai/v1.</summary>
    public string Endpoint { get; set; } = "https://api.openai.com/v1";

    /// <summary>Model or deployment name. It must be listed in audit.model_register for the purpose below.</summary>
    public string Model { get; set; } = "";

    public string Purpose { get; set; } = "employee-assistant";

    public string KeySecretName { get; set; } = "assistant-model-key";

    public int TimeoutSeconds { get; set; } = 20;

    public int MaxOutputTokens { get; set; } = 400;

    /// <summary>Input plus output tokens one person may use in a day.</summary>
    public int DailyTokenBudget { get; set; } = 30000;

    /// <summary>A briefing that would only say "nothing changed" is not repeated within this many hours.</summary>
    public int QuietHours { get; set; } = 8;

    /// <summary>A step due within this many days is called out in the briefing.</summary>
    public int DueSoonDays { get; set; } = 7;
}
