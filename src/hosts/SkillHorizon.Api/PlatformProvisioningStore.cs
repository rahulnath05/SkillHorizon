using System.Text.RegularExpressions;
using Npgsql;

namespace SkillHorizon.Api;

public sealed class PlatformProvisioningStore(NpgsqlDataSource dataSource)
{
    private static readonly Regex Slug = new("[^a-z0-9]+", RegexOptions.Compiled);

    public async Task<IReadOnlyList<CompetencyDetailRow>> ListCompetenciesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT
                competency.competency_id,
                competency.code,
                competency.display_name,
                (
                    SELECT count(*)
                    FROM workforce.person_competency AS link
                    JOIN workforce.person AS person ON person.employee_id = link.employee_id
                    WHERE link.competency_id = competency.competency_id
                      AND person.employment_status = 'active'
                      AND person.personal_learning_assigned
                ) AS employee_count,
                (
                    SELECT lead_person.email
                    FROM workforce.person_competency AS lead_link
                    JOIN workforce.person AS lead_person ON lead_person.employee_id = lead_link.employee_id
                    JOIN access.workspace_grant AS lead_grant
                        ON lead_grant.subject_id = lead_person.employee_id
                       AND lead_grant.workspace = 'competency_lead'
                    WHERE lead_link.competency_id = competency.competency_id
                    ORDER BY lead_person.display_name
                    LIMIT 1
                ) AS lead_email,
                (
                    SELECT count(DISTINCT family.code)
                    FROM job_roles.role_variant AS variant
                    JOIN job_roles.role_family AS family ON family.role_family_id = variant.role_family_id
                    JOIN skill_language.competency AS skill_comp ON skill_comp.competency_id = variant.competency_id
                    WHERE skill_comp.competency_id = competency.competency_id
                       OR lower(skill_comp.display_name) = lower(competency.display_name)
                ) AS job_role_count
            FROM taxonomy.competency AS competency
            ORDER BY competency.display_name
            """,
            connection);
        var rows = new List<CompetencyDetailRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new CompetencyDetailRow(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetInt32(5)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<JobRoleRow>> ListJobRolesAsync(string? competencyCode, CancellationToken cancellationToken)
    {
        var code = competencyCode?.Trim() ?? "";
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT
                level.role_level_id,
                family.code || '-' || level.level_code AS code,
                family.name AS display_name,
                CASE
                    WHEN btrim(level.designation_band) <> '' THEN level.designation_band
                    ELSE level.level_code
                END AS band,
                competency.code AS competency_code,
                family.summary AS purpose,
                COALESCE(
                    (
                        SELECT array_agg(skill.display_name ORDER BY skill.display_name)
                        FROM job_roles.role_skill AS role_skill
                        JOIN skill_language.skill AS skill ON skill.skill_id = role_skill.skill_id
                        JOIN job_roles.role_skill_target AS target
                            ON target.role_skill_id = role_skill.role_skill_id
                           AND target.role_level_id = level.role_level_id
                        WHERE role_skill.role_family_id = family.role_family_id
                          AND target.target_level > 0
                          AND NOT EXISTS (
                              SELECT 1
                              FROM job_roles.variant_override AS override
                              WHERE override.variant_id = variant.variant_id
                                AND override.role_skill_id = role_skill.role_skill_id
                                AND override.is_excluded)
                    ),
                    '{}'
                ) AS skills
            FROM job_roles.role_variant AS variant
            JOIN job_roles.role_family AS family ON family.role_family_id = variant.role_family_id
            JOIN skill_language.competency AS skill_comp ON skill_comp.competency_id = variant.competency_id
            JOIN taxonomy.competency AS competency
                ON competency.competency_id = skill_comp.competency_id
                OR lower(competency.display_name) = lower(skill_comp.display_name)
            JOIN job_roles.role_level AS level ON level.role_family_id = family.role_family_id
            WHERE ($1 = '' OR competency.code = $1)
            ORDER BY competency.code, family.name, level.rank
            """,
            connection);
        command.Parameters.AddWithValue(code);
        var rows = new List<JobRoleRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new JobRoleRow(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? "" : reader.GetString(4),
                reader.IsDBNull(5) ? "" : reader.GetString(5),
                reader.GetFieldValue<string[]>(6)));
        }

        return rows;
    }

    public async Task<CompetencyRow> UpdateCompetencyAsync(
        Guid competencyId,
        string name,
        string? code,
        string leadEmail,
        CancellationToken cancellationToken)
    {
        if (competencyId == Guid.Empty)
            throw new InvalidOperationException("Choose a competency to update.");

        var displayName = name.Trim();
        if (displayName.Length == 0)
            throw new InvalidOperationException("A competency needs a name.");

        var normalizedLead = NormalizeEmail(leadEmail);

        var competencyCode = string.IsNullOrWhiteSpace(code)
            ? null
            : Slugify(code.Trim());
        if (competencyCode is { Length: 0 })
            throw new InvalidOperationException("A competency code cannot be empty.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        CompetencyRow updated;
        await using (var command = new NpgsqlCommand(
            competencyCode is null
                ? """
                  UPDATE taxonomy.competency
                  SET display_name = $2
                  WHERE competency_id = $1
                  RETURNING competency_id, code, display_name
                  """
                : """
                  UPDATE taxonomy.competency
                  SET display_name = $2, code = $3
                  WHERE competency_id = $1
                  RETURNING competency_id, code, display_name
                  """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(competencyId);
            command.Parameters.AddWithValue(displayName);
            if (competencyCode is not null)
                command.Parameters.AddWithValue(competencyCode);

            try
            {
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("That competency does not exist.");
                updated = new CompetencyRow(reader.GetGuid(0), reader.GetString(1), reader.GetString(2));
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                throw new InvalidOperationException("That competency code is already in use.");
            }
        }

        await UpsertSkillLanguageCompetencyAsync(connection, transaction, updated.CompetencyId, updated.DisplayName, cancellationToken).ConfigureAwait(false);
        await AssignCompetencyLeadAsync(connection, transaction, updated.CompetencyId, updated.Code, normalizedLead, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<IReadOnlyList<DesignationRow>> ListDesignationsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT designation_code, display_name, rank
            FROM workforce.designation
            ORDER BY rank
            """,
            connection);
        var rows = new List<DesignationRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new DesignationRow(reader.GetString(0), reader.GetString(1), reader.GetInt32(2)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<PersonDirectoryRow>> ListPeopleAsync(
        Guid? competencyId,
        string? workspace,
        string? search,
        string? designationCode,
        CancellationToken cancellationToken)
    {
        var role = workspace?.Trim() ?? "";
        var query = search?.Trim() ?? "";
        var designation = designationCode?.Trim().ToLowerInvariant() ?? "";

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT
                person.employee_id,
                person.email,
                person.display_name,
                person.employment_status,
                person.personal_learning_assigned,
                person.country_code,
                person.manager_employee_id,
                manager.email AS manager_email,
                person.designation_code,
                designation.display_name AS designation_name,
                person.job_profile_id,
                profile.display_name AS job_profile_name,
                COALESCE(array_remove(array_agg(DISTINCT competency.display_name), NULL), '{}') AS competencies,
                COALESCE(array_remove(array_agg(DISTINCT grant_row.workspace), NULL), '{}') AS workspaces
            FROM workforce.person AS person
            LEFT JOIN workforce.person AS manager ON manager.employee_id = person.manager_employee_id
            LEFT JOIN workforce.designation AS designation ON designation.designation_code = person.designation_code
            LEFT JOIN job_architecture.job_profile AS profile ON profile.profile_id = person.job_profile_id
            LEFT JOIN workforce.person_competency AS link ON link.employee_id = person.employee_id
            LEFT JOIN taxonomy.competency AS competency ON competency.competency_id = link.competency_id
            LEFT JOIN access.workspace_grant AS grant_row ON grant_row.subject_id = person.employee_id
            WHERE person.employee_id <> 'admin'
              AND person.employment_status = 'active'
              AND ($1::uuid IS NULL OR EXISTS (
                  SELECT 1 FROM workforce.person_competency AS filter_link
                  WHERE filter_link.employee_id = person.employee_id AND filter_link.competency_id = $1))
              AND ($2 = '' OR EXISTS (
                  SELECT 1 FROM access.workspace_grant AS filter_grant
                  WHERE filter_grant.subject_id = person.employee_id AND filter_grant.workspace = $2))
              AND ($4 = '' OR person.designation_code = $4)
              AND (
                  $3 = ''
                  OR person.email ILIKE '%' || $3 || '%'
                  OR person.display_name ILIKE '%' || $3 || '%'
                  OR person.employee_id ILIKE '%' || $3 || '%')
            GROUP BY
                person.employee_id,
                person.email,
                person.display_name,
                person.employment_status,
                person.personal_learning_assigned,
                person.country_code,
                person.manager_employee_id,
                manager.email,
                person.designation_code,
                designation.display_name,
                person.job_profile_id,
                profile.display_name
            ORDER BY person.display_name
            LIMIT 500
            """,
            connection);
        command.Parameters.AddWithValue(competencyId.HasValue ? competencyId.Value : DBNull.Value);
        command.Parameters.AddWithValue(role);
        command.Parameters.AddWithValue(query);
        command.Parameters.AddWithValue(designation);

        var rows = new List<PersonDirectoryRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new PersonDirectoryRow(
                reader.GetString(0),
                reader.IsDBNull(1) ? "" : reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetBoolean(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.IsDBNull(10) ? null : reader.GetGuid(10),
                reader.IsDBNull(11) ? null : reader.GetString(11),
                reader.GetFieldValue<string[]>(12),
                reader.GetFieldValue<string[]>(13)));
        }

        return rows;
    }

    public async Task UpdatePersonAsync(
        string employeeId,
        string displayName,
        string? managerEmail,
        string? designationCode,
        CancellationToken cancellationToken)
    {
        var id = employeeId.Trim();
        var name = displayName.Trim();
        if (id.Length == 0 || string.Equals(id, "admin", StringComparison.Ordinal))
            throw new InvalidOperationException("That person cannot be edited here.");
        if (name.Length == 0)
            throw new InvalidOperationException("A display name is required.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        string? managerId = null;
        if (!string.IsNullOrWhiteSpace(managerEmail))
        {
            managerId = await FindActiveEmployeeByEmailAsync(connection, transaction, managerEmail.Trim(), cancellationToken).ConfigureAwait(false);
            if (managerId is null)
                throw new InvalidOperationException("The manager email does not match an active person.");
            if (string.Equals(managerId, id, StringComparison.Ordinal))
                throw new InvalidOperationException("A person cannot be their own manager.");
            if (await HoldsCompetencyLeadAsync(connection, transaction, managerId, cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("A competency lead cannot be set as line manager.");
        }

        var isLead = await HoldsCompetencyLeadAsync(connection, transaction, id, cancellationToken).ConfigureAwait(false);
        string? resolvedDesignation = null;
        if (!string.IsNullOrWhiteSpace(designationCode))
        {
            var designation = designationCode.Trim().ToLowerInvariant();
            if (!await DesignationExistsAsync(connection, transaction, designation, cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That designation is not recognised.");
            if (isLead && !string.Equals(designation, "partner", StringComparison.Ordinal))
                throw new InvalidOperationException("Competency leads must have the Partner designation.");

            var competencyCode = await PrimaryCompetencyCodeAsync(connection, transaction, id, cancellationToken).ConfigureAwait(false);
            if (competencyCode is null)
                throw new InvalidOperationException("Assign a competency before setting a designation.");
            resolvedDesignation = designation;
        }
        else if (isLead)
            resolvedDesignation = "partner";

        await using (var update = new NpgsqlCommand(
            """
            UPDATE workforce.person
            SET
                display_name = $2,
                manager_employee_id = $3,
                designation_code = COALESCE($4, designation_code)
            WHERE employee_id = $1 AND employment_status = 'active'
            """,
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(id);
            update.Parameters.AddWithValue(name);
            update.Parameters.AddWithValue((object?)managerId ?? DBNull.Value);
            update.Parameters.AddWithValue((object?)resolvedDesignation ?? DBNull.Value);
            if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That person is not active or does not exist.");
        }

        await RebuildManagementAndGrantsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<CompetencyRow> CreateCompetencyAsync(
        string name,
        string? code,
        string leadEmail,
        CancellationToken cancellationToken)
    {
        var displayName = name.Trim();
        if (displayName.Length == 0)
            throw new InvalidOperationException("A competency needs a name.");

        var normalizedLead = NormalizeEmail(leadEmail);

        var competencyCode = string.IsNullOrWhiteSpace(code) ? Slugify(displayName) : Slugify(code.Trim());
        if (competencyCode.Length == 0)
            throw new InvalidOperationException("A competency needs a code.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var practiceId = await OrganizationPracticeIdAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
        var competencyId = Guid.NewGuid();
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name)
            VALUES ($1, $2, $3, $4)
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(competencyId);
            insert.Parameters.AddWithValue(practiceId);
            insert.Parameters.AddWithValue(competencyCode);
            insert.Parameters.AddWithValue(displayName);
            try
            {
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                throw new InvalidOperationException("That competency code is already in use.");
            }
        }

        await UpsertSkillLanguageCompetencyAsync(connection, transaction, competencyId, displayName, cancellationToken).ConfigureAwait(false);
        await AssignCompetencyLeadAsync(connection, transaction, competencyId, competencyCode, normalizedLead, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new CompetencyRow(competencyId, competencyCode, displayName);
    }

    public async Task<PersonRow> CreatePersonAsync(
        string email,
        string displayName,
        string? managerEmail,
        Guid competencyId,
        string designationCode,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var name = displayName.Trim();
        if (normalizedEmail.Length == 0 || !normalizedEmail.Contains('@', StringComparison.Ordinal))
            throw new InvalidOperationException("A work email is required.");
        if (name.Length == 0)
            throw new InvalidOperationException("A display name is required.");
        if (competencyId == Guid.Empty)
            throw new InvalidOperationException("Choose a competency for this person.");
        var designation = designationCode.Trim().ToLowerInvariant();
        if (designation.Length == 0)
            throw new InvalidOperationException("Choose a designation for this person.");
        var isPartner = string.Equals(designation, "partner", StringComparison.Ordinal);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        if (!await CompetencyExistsAsync(connection, transaction, competencyId, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That competency does not exist.");
        if (!await DesignationExistsAsync(connection, transaction, designation, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That designation is not recognised.");
        if (await EmailExistsAsync(connection, transaction, normalizedEmail, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That email is already in use.");

        string? managerId = null;
        if (!string.IsNullOrWhiteSpace(managerEmail))
        {
            managerId = await FindActiveEmployeeByEmailAsync(connection, transaction, managerEmail.Trim(), cancellationToken).ConfigureAwait(false);
            if (managerId is null)
                throw new InvalidOperationException("The manager email does not match an active person.");
            if (await HoldsCompetencyLeadAsync(connection, transaction, managerId, cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("A competency lead cannot be set as line manager.");
        }

        var employeeId = "emp-" + Guid.NewGuid().ToString("N")[..12];
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.person (
                employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                personal_learning_assigned, display_name, projected_at, email, designation_code, job_profile_id)
            VALUES ($1, 'LE-LOCAL', 'ZZ', $2, 'active', $3, $4, now(), $5, $6, NULL)
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(employeeId);
            insert.Parameters.AddWithValue((object?)managerId ?? DBNull.Value);
            insert.Parameters.AddWithValue(!isPartner);
            insert.Parameters.AddWithValue(name);
            insert.Parameters.AddWithValue(normalizedEmail);
            insert.Parameters.AddWithValue(designation);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await InsertPersonCompetencyAsync(connection, transaction, employeeId, competencyId, cancellationToken).ConfigureAwait(false);
        await RebuildManagementAndGrantsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new PersonRow(employeeId, normalizedEmail, name);
    }

    public async Task AssignCompetencyAsync(string email, Guid competencyId, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (normalizedEmail.Length == 0)
            throw new InvalidOperationException("A work email is required.");
        if (competencyId == Guid.Empty)
            throw new InvalidOperationException("Choose a competency.");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var employeeId = await FindActiveEmployeeByEmailAsync(connection, transaction, normalizedEmail, cancellationToken).ConfigureAwait(false);
        if (employeeId is null)
            throw new InvalidOperationException("No active person matches that email.");
        if (string.Equals(employeeId, "admin", StringComparison.Ordinal))
            throw new InvalidOperationException("The admin account does not use competencies.");

        if (!await CompetencyExistsAsync(connection, transaction, competencyId, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That competency does not exist.");

        await ReplacePersonCompetencyAsync(connection, transaction, employeeId, competencyId, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task RebuildManagementAndGrantsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using (var rebuild = new NpgsqlCommand(
            """
            DELETE FROM workforce.management_relationship;

            INSERT INTO workforce.management_relationship (manager_employee_id, report_employee_id)
            SELECT manager_employee_id, employee_id
            FROM workforce.person
            WHERE manager_employee_id IS NOT NULL
              AND btrim(manager_employee_id) <> ''
              AND manager_employee_id <> employee_id;
            """,
            connection,
            transaction))
            await rebuild.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using (var revokeEmployee = new NpgsqlCommand(
            """
            DELETE FROM access.workspace_grant AS grant_row
            WHERE grant_row.workspace = 'employee'
              AND EXISTS (
                  SELECT 1 FROM workforce.person AS person
                  WHERE person.employee_id = grant_row.subject_id
                    AND (
                        person.employment_status <> 'active'
                        OR NOT person.personal_learning_assigned
                        OR person.employee_id = 'admin'))
            """,
            connection,
            transaction))
            await revokeEmployee.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using (var grantEmployee = new NpgsqlCommand(
            """
            INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
            SELECT gen_random_uuid(), person.employee_id, 'employee', now()
            FROM workforce.person AS person
            WHERE person.employment_status = 'active'
              AND person.personal_learning_assigned
              AND person.employee_id <> 'admin'
            ON CONFLICT (subject_id, workspace) DO NOTHING
            """,
            connection,
            transaction))
            await grantEmployee.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using (var revokeLeadManagers = new NpgsqlCommand(
            """
            DELETE FROM access.workspace_grant AS grant_row
            WHERE grant_row.workspace = 'people_manager'
              AND EXISTS (
                  SELECT 1 FROM access.workspace_grant AS lead_grant
                  WHERE lead_grant.subject_id = grant_row.subject_id
                    AND lead_grant.workspace = 'competency_lead')
            """,
            connection,
            transaction))
            await revokeLeadManagers.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using (var revokeManager = new NpgsqlCommand(
            """
            DELETE FROM access.workspace_grant AS grant_row
            WHERE grant_row.workspace = 'people_manager'
              AND EXISTS (
                  SELECT 1 FROM workforce.person AS person
                  WHERE person.employee_id = grant_row.subject_id)
              AND NOT EXISTS (
                  SELECT 1
                  FROM workforce.management_relationship AS link
                  JOIN workforce.person AS report ON report.employee_id = link.report_employee_id
                  JOIN workforce.person AS manager ON manager.employee_id = link.manager_employee_id
                  WHERE link.manager_employee_id = grant_row.subject_id
                    AND report.employment_status = 'active'
                    AND manager.employment_status = 'active')
            """,
            connection,
            transaction))
            await revokeManager.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using (var grantManager = new NpgsqlCommand(
            """
            INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
            SELECT gen_random_uuid(), manager.employee_id, 'people_manager', now()
            FROM workforce.person AS manager
            WHERE manager.employment_status = 'active'
              AND EXISTS (
                  SELECT 1
                  FROM workforce.management_relationship AS link
                  JOIN workforce.person AS report ON report.employee_id = link.report_employee_id
                  WHERE link.manager_employee_id = manager.employee_id
                    AND report.employment_status = 'active')
            ON CONFLICT (subject_id, workspace) DO NOTHING
            """,
            connection,
            transaction))
            await grantManager.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Guid> OrganizationPracticeIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var read = new NpgsqlCommand(
            "SELECT practice_id FROM taxonomy.practice WHERE code = 'organization' LIMIT 1",
            connection,
            transaction);
        var value = await read.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (value is Guid id)
            return id;

        var practiceId = Guid.NewGuid();
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO taxonomy.practice (practice_id, code, display_name)
            VALUES ($1, 'organization', 'Organization')
            """,
            connection,
            transaction);
        insert.Parameters.AddWithValue(practiceId);
        await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return practiceId;
    }

    private static async Task<bool> CompetencyExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid competencyId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM taxonomy.competency WHERE competency_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(competencyId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<bool> EmailExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string email,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT 1 FROM workforce.person
            WHERE lower(btrim(email)) = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(email);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<bool> HoldsCompetencyLeadAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT 1 FROM access.workspace_grant
            WHERE subject_id = $1 AND workspace = 'competency_lead'
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<string?> FindActiveEmployeeByEmailAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string email,
        CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        await using var command = new NpgsqlCommand(
            """
            SELECT employee_id FROM workforce.person
            WHERE lower(btrim(email)) = $1 AND employment_status = 'active'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(normalized);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    private static async Task InsertPersonCompetencyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid competencyId,
        CancellationToken cancellationToken)
    {
        await ReplacePersonCompetencyAsync(connection, transaction, employeeId, competencyId, cancellationToken).ConfigureAwait(false);
    }

    private static async Task ReplacePersonCompetencyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid competencyId,
        CancellationToken cancellationToken)
    {
        Guid? existing = null;
        await using (var read = new NpgsqlCommand(
            "SELECT competency_id FROM workforce.person_competency WHERE employee_id = $1",
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(employeeId);
            var found = await read.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is Guid competency)
                existing = competency;
        }

        if (existing is { } held && held != competencyId)
            throw new InvalidOperationException("A person holds at most one competency.");
        if (existing == competencyId)
            return;

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO workforce.person_competency (employee_id, competency_id)
            VALUES ($1, $2)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(competencyId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> DesignationExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string designationCode,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM workforce.designation WHERE designation_code = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(designationCode);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static async Task<string?> CompetencyCodeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid competencyId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT code FROM taxonomy.competency WHERE competency_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(competencyId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    private static async Task<string?> PrimaryCompetencyCodeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT competency.code
            FROM workforce.person_competency AS link
            JOIN taxonomy.competency AS competency ON competency.competency_id = link.competency_id
            WHERE link.employee_id = $1
            ORDER BY competency.display_name
            LIMIT 1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    private static async Task<Guid?> ResolveJobProfileIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string competencyCode,
        string designationCode,
        CancellationToken cancellationToken)
    {
        var profileCode = competencyCode.Trim() + "-" + designationCode.Trim();
        await using var byCode = new NpgsqlCommand(
            "SELECT profile_id FROM job_architecture.job_profile WHERE code = $1",
            connection,
            transaction);
        byCode.Parameters.AddWithValue(profileCode);
        if (await byCode.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is Guid id)
            return id;

        await using var byBand = new NpgsqlCommand(
            """
            SELECT profile.profile_id
            FROM job_architecture.job_profile AS profile
            JOIN workforce.designation AS designation ON designation.designation_code = $2
            WHERE profile.competency_code = $1
              AND (
                  profile.band = designation.display_name
                  OR (designation.designation_code = 'senior-associate' AND profile.band = 'Senior'))
            ORDER BY profile.code
            LIMIT 1
            """,
            connection,
            transaction);
        byBand.Parameters.AddWithValue(competencyCode);
        byBand.Parameters.AddWithValue(designationCode);
        return await byBand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as Guid?;
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length == 0 || !normalized.Contains('@', StringComparison.Ordinal))
            throw new InvalidOperationException("A competency lead email is required.");
        return normalized;
    }

    private static async Task UpsertSkillLanguageCompetencyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid competencyId,
        string displayName,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO skill_language.competency (competency_id, display_name)
            VALUES ($1, $2)
            ON CONFLICT (competency_id) DO UPDATE SET display_name = EXCLUDED.display_name
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(competencyId);
        command.Parameters.AddWithValue(displayName);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new InvalidOperationException("That competency name is already used in the skill catalogue.");
        }
    }

    private static async Task AssignCompetencyLeadAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid competencyId,
        string competencyCode,
        string leadEmail,
        CancellationToken cancellationToken)
    {
        var employeeId = await FindActiveEmployeeByEmailAsync(connection, transaction, leadEmail, cancellationToken).ConfigureAwait(false);
        if (employeeId is null)
            employeeId = await InsertLeadPersonAsync(connection, transaction, leadEmail, cancellationToken).ConfigureAwait(false);
        if (string.Equals(employeeId, "admin", StringComparison.Ordinal))
            throw new InvalidOperationException("The admin account cannot be a competency lead.");

        await using (var clear = new NpgsqlCommand(
            """
            DELETE FROM workforce.person_competency AS link
            WHERE link.competency_id = $1
              AND link.employee_id <> $2
              AND EXISTS (
                  SELECT 1 FROM access.workspace_grant AS grant_row
                  WHERE grant_row.subject_id = link.employee_id
                    AND grant_row.workspace = 'competency_lead')
            """,
            connection,
            transaction))
        {
            clear.Parameters.AddWithValue(competencyId);
            clear.Parameters.AddWithValue(employeeId);
            await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await ReplacePersonCompetencyAsync(connection, transaction, employeeId, competencyId, cancellationToken).ConfigureAwait(false);

        await using (var person = new NpgsqlCommand(
            """
            UPDATE workforce.person
            SET
                designation_code = 'partner',
                personal_learning_assigned = false,
                manager_employee_id = NULL
            WHERE employee_id = $1 AND employment_status = 'active'
            """,
            connection,
            transaction))
        {
            person.Parameters.AddWithValue(employeeId);
            await person.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var grant = new NpgsqlCommand(
            """
            INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
            VALUES (gen_random_uuid(), $1, 'competency_lead', now())
            ON CONFLICT (subject_id, workspace) DO NOTHING
            """,
            connection,
            transaction))
        {
            grant.Parameters.AddWithValue(employeeId);
            await grant.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var scope = new NpgsqlCommand(
            """
            INSERT INTO access.practice_scope (subject_id, practice_code, granted_at)
            VALUES ($1, $2, now())
            ON CONFLICT (subject_id, practice_code) DO NOTHING
            """,
            connection,
            transaction))
        {
            scope.Parameters.AddWithValue(employeeId);
            scope.Parameters.AddWithValue(competencyCode.Trim());
            await scope.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await RebuildManagementAndGrantsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string> InsertLeadPersonAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string email,
        CancellationToken cancellationToken)
    {
        var local = email.Split('@')[0];
        var employeeId = "lead-" + Slugify(local);
        if (employeeId.Length > 32)
            employeeId = employeeId[..32];
        if (await EmployeeIdExistsAsync(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false))
            employeeId = "lead-" + Guid.NewGuid().ToString("N")[..12];

        var displayName = local.Replace('.', ' ').Replace('-', ' ').Trim();
        if (displayName.Length == 0)
            displayName = "Competency lead";

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.person (
                employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                personal_learning_assigned, display_name, projected_at, email, designation_code, job_profile_id)
            VALUES ($1, 'LE-LOCAL', 'ZZ', NULL, 'active', false, $2, now(), $3, 'partner', NULL)
            """,
            connection,
            transaction);
        insert.Parameters.AddWithValue(employeeId);
        insert.Parameters.AddWithValue(displayName);
        insert.Parameters.AddWithValue(email);
        await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return employeeId;
    }

    private static async Task<bool> EmployeeIdExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM workforce.person WHERE employee_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private static string Slugify(string value) =>
        Slug.Replace(value.Trim().ToLowerInvariant(), "-").Trim('-');

    public sealed record DesignationRow(string DesignationCode, string DisplayName, int Rank);

    public sealed record CompetencyRow(Guid CompetencyId, string Code, string DisplayName);

    public sealed record CompetencyDetailRow(
        Guid CompetencyId,
        string Code,
        string DisplayName,
        int EmployeeCount,
        string? LeadEmail,
        int JobRoleCount);

    public sealed record JobRoleRow(
        Guid ProfileId,
        string Code,
        string DisplayName,
        string Band,
        string CompetencyCode,
        string Purpose,
        string[] Skills);

    public sealed record PersonRow(string EmployeeId, string Email, string DisplayName);

    public sealed record PersonDirectoryRow(
        string EmployeeId,
        string Email,
        string DisplayName,
        string EmploymentStatus,
        bool PersonalLearningAssigned,
        string CountryCode,
        string? ManagerEmployeeId,
        string? ManagerEmail,
        string? DesignationCode,
        string? DesignationName,
        Guid? JobProfileId,
        string? JobProfileName,
        string[] Competencies,
        string[] Workspaces);
}