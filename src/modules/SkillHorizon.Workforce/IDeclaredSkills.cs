namespace SkillHorizon.Workforce;

public sealed record DeclaredSkill(
    string SkillCode,
    string SkillName,
    string GroupName,
    int ProficiencyRank,
    string ProficiencyName,
    string? Note,
    DateTimeOffset RecordedAt);

public sealed record SkillCatalogEntry(
    string SkillCode,
    string SkillName,
    string AreaName,
    string GroupName,
    bool AlreadyAdded);

public sealed record ProficiencyLevel(int Rank, string Name);

public sealed record SkillCatalog(IReadOnlyList<SkillCatalogEntry> Skills, IReadOnlyList<ProficiencyLevel> Levels);

public interface IDeclaredSkills
{
    Task<IReadOnlyList<DeclaredSkill>> ListAsync(string employeeId, CancellationToken cancellationToken);

    Task<SkillCatalog> ReadCatalogAsync(string employeeId, CancellationToken cancellationToken);

    Task<DeclaredSkill> SaveAsync(string employeeId, string skillCode, int proficiencyRank, string? note, CancellationToken cancellationToken);

    Task RemoveAsync(string employeeId, string skillCode, CancellationToken cancellationToken);
}