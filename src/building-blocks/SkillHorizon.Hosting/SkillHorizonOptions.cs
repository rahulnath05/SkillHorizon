namespace SkillHorizon.Hosting;

public sealed class SkillHorizonOptions
{
    public const string SectionName = "SkillHorizon";

    public string ZoneId { get; set; } = "";

    public string DomainConnectionString { get; set; } = "";

    public string ControlConnectionString { get; set; } = "";

    public string Redis { get; set; } = "";

    public string ControlRegistryUrl { get; set; } = "";

    public string ApiUrl { get; set; } = "";

    public string LearningUrl { get; set; } = "";

    public string AssessmentConnectionString { get; set; } = "";

    public string ProgressConnectionString { get; set; } = "";

    public string EvidenceRoot { get; set; } = "";

    public string LearningServiceKeySecretName { get; set; } = "learning-service-key";

    public int ZoneSittingBudget { get; set; } = 25000;

    public string SigningKeySecretName { get; set; } = "local-signing-key";

    public string RegistryKeySecretName { get; set; } = "registry-key";

    public string DevIdentities { get; set; } = "";

    /// <summary>Local and load-test zones only: how many load-N people to create and admit (slice 20.5).</summary>
    public int LoadTestPeople { get; set; }

    public bool MigrateOnStartup { get; set; } = true;

    public bool EnableConsoleExporter { get; set; } = true;

    public bool PublishOutbox { get; set; } = true;

    public bool SyncWorkforceOnStartup { get; set; } = true;

    public bool LoadStandardsFixture { get; set; } = true;

    public bool LoadLearningFixture { get; set; } = true;

    public bool ReplicateReference { get; set; } = true;

    public bool FanoutReference { get; set; }

    public bool ReceiveReference { get; set; }

    public bool ProjectPracticeOnStartup { get; set; }

    public int PracticeProjectionIntervalSeconds { get; set; }

    public bool ProjectTeamOnStartup { get; set; }

    public int TeamProjectionIntervalSeconds { get; set; }

    public OidcOptions Oidc { get; set; } = new();
}

public sealed class OidcOptions
{
    public string Authority { get; set; } = "";

    public string ClientId { get; set; } = "";

    public string Audience { get; set; } = "";

    public string ClientSecretName { get; set; } = "oidc-client-secret";

    public string CallbackPath { get; set; } = "/signin-oidc";

    public string LegalEntityClaim { get; set; } = "legal_entity";

    public string EmployeeIdClaim { get; set; } = "employee_id";
}
