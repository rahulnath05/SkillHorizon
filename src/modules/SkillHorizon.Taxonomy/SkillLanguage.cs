namespace SkillHorizon.Taxonomy;

public interface ISkillLanguage
{
    Task<SkillLanguageCatalogue> ReadAsync(CancellationToken cancellationToken);

    Task<SkillLanguageAreaNode> CreateAreaAsync(string name, string description, CancellationToken cancellationToken);

    Task<SkillLanguageGroupNode> CreateGroupAsync(Guid areaId, string name, string description, CancellationToken cancellationToken);

    Task<SkillLanguageSkillNode> CreateSkillAsync(SkillLanguageSkillWrite write, CancellationToken cancellationToken);

    Task<SkillLanguageImportResult> ImportAsync(string format, string text, CancellationToken cancellationToken);
}

public sealed record SkillLanguageCatalogue(
    IReadOnlyList<SkillLanguageAreaNode> Areas,
    IReadOnlyList<SkillLanguageLevel> Proficiencies);

public sealed record SkillLanguageAreaNode(
    Guid AreaId,
    string Code,
    string Name,
    string Description,
    IReadOnlyList<SkillLanguageGroupNode> Groups);

public sealed record SkillLanguageGroupNode(
    Guid GroupId,
    string Name,
    string Description,
    IReadOnlyList<SkillLanguageSkillNode> Skills);

public sealed record SkillLanguageSkillNode(
    Guid SkillId,
    string Code,
    string Name,
    string Type,
    string Definition,
    string? V4Code,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<SkillLanguageCompetencyTag> Competencies);

public sealed record SkillLanguageCompetencyTag(string Name, bool Primary);

public sealed record SkillLanguageLevel(int Rank, string Code, string Name, string Meaning);

public sealed record SkillLanguageSkillWrite(
    Guid AreaId,
    Guid? GroupId,
    string? NewGroupName,
    string Name,
    string Type,
    string Definition,
    IReadOnlyList<string> Aliases);

public sealed record SkillLanguageImportResult(int Areas, int Groups, int Skills, int Skipped);
