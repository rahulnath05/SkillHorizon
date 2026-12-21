using Npgsql;
using SkillHorizon.Database;

namespace SkillHorizon.Framework.Tests;

[Collection(FrameworkCollection.Name)]
public sealed class JobRoleDescriptors254SeedTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public JobRoleDescriptors254SeedTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Job_role_descriptor_and_sub_topic_seed_applies_and_is_idempotent()
    {
        Assert.Equal(5, await Count(
            "SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE skill_id = 'SEP-047'"));
        Assert.Equal(24, await Count(
            "SELECT count(*) FROM skill_bank.sub_topic WHERE skill_id = 'SEP-047'"));
        Assert.Equal(1, await Count(
            "SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'SEC-044-L5'"));
        Assert.Equal(1, await Count(
            "SELECT count(*) FROM skill_bank.sub_topic WHERE id = 'SEC-044-L5-ST5'"));

        Assert.Equal(
            0,
            await Count(
                """
                SELECT count(*) FROM skill_bank.skill_level_descriptor d
                LEFT JOIN skill_language.skill s ON s.public_code = d.skill_id
                WHERE d.skill_id IN (
                    SELECT DISTINCT skill_id FROM skill_bank.skill_level_descriptor
                    WHERE id LIKE 'SEP-047-L%' OR id LIKE 'SEC-044-L%'
                ) AND s.skill_id IS NULL
                """));

        var descriptors = await Count("SELECT count(*) FROM skill_bank.skill_level_descriptor");
        var subTopics = await Count("SELECT count(*) FROM skill_bank.sub_topic");

        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);

        Assert.Equal(descriptors, await Count("SELECT count(*) FROM skill_bank.skill_level_descriptor"));
        Assert.Equal(subTopics, await Count("SELECT count(*) FROM skill_bank.sub_topic"));

        await SimulateFreshApplyOfMigration0013Async();
        Assert.Equal(5, await Count(
            "SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE skill_id = 'SEP-047'"));
    }

    private async Task SimulateFreshApplyOfMigration0013Async()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(
            root,
            "src/building-blocks/SkillHorizon.Database/Scripts/SkillBank/0013_seed_job_role_descriptors_subtopics.sql");
        var sql = await File.ReadAllTextAsync(path);

        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await PurgeSampleJobRoleDescriptorRowsAsync(connection);
        await DeleteSkillBankJournalEntryAsync(connection, "0013_seed_job_role_descriptors_subtopics");

        await using (var resetPath = new NpgsqlCommand("SET search_path TO public", connection))
            await resetPath.ExecuteNonQueryAsync();
        await using (var apply = new NpgsqlCommand(sql, connection))
            await apply.ExecuteNonQueryAsync();

        Assert.Equal(1, await Count(
            "SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'SEP-047-L3'"));

        SchemaMigrator.ApplySkillBankSeed(_infrastructure.DomainConnection);
        Assert.Equal(1, await Count(
            "SELECT count(*) FROM skill_bank.skill_level_descriptor WHERE id = 'SEP-047-L3'"));
    }

    private static async Task PurgeSampleJobRoleDescriptorRowsAsync(NpgsqlConnection connection)
    {
        await SkillBankTestCleanup.PurgeGeneratedBankAsync(connection, "SEP-047", "SEC-044");
        const string purge = """
            DELETE FROM skill_bank.sub_topic WHERE skill_id IN ('SEP-047', 'SEC-044');
            DELETE FROM skill_bank.skill_level_descriptor WHERE skill_id IN ('SEP-047', 'SEC-044');
            """;
        await using var command = new NpgsqlCommand(purge, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteSkillBankJournalEntryAsync(NpgsqlConnection connection, string scriptSuffix)
    {
        await using var command = new NpgsqlCommand(
            "DELETE FROM public.schema_versions WHERE scriptname LIKE '%' || $1 || '%'",
            connection);
        command.Parameters.AddWithValue(scriptSuffix);
        await command.ExecuteNonQueryAsync();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SkillHorizon.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate SkillHorizon repository root.");
    }

    private async Task<int> Count(string sql)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
}