using Npgsql;
using SkillHorizon.Audit;

namespace SkillHorizon.Workforce;

public sealed class PostgresManagerProfileWorkflow : IManagerProfileWorkflow
{
    private const int ManagerNoteLimit = 500;
    private static readonly TimeSpan AssignmentWindow = TimeSpan.FromDays(14);

    private readonly NpgsqlDataSource _dataSource;
    private readonly ITeamDirectory _directory;
    private readonly IDeclaredSkills _declaredSkills;
    private readonly IAuditLog _audit;

    public PostgresManagerProfileWorkflow(
        NpgsqlDataSource dataSource,
        ITeamDirectory directory,
        IDeclaredSkills declaredSkills,
        IAuditLog audit)
    {
        _dataSource = dataSource;
        _directory = directory;
        _declaredSkills = declaredSkills;
        _audit = audit;
    }

    public Task<IReadOnlyList<DeclaredSkill>> ReadReportDeclaredSkillsAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        CancellationToken cancellationToken) =>
        ReadReportSkills(managerEmployeeId, reportEmployeeId, cancellationToken);

    public async Task CreateSkillRequestAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        string note,
        CancellationToken cancellationToken)
    {
        await RequireReport(managerEmployeeId, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        var text = note.Trim();
        if (text.Length is < 1 or > ManagerNoteLimit)
            throw new InvalidOperationException("A skill request needs a note of at most 500 characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var open = new NpgsqlCommand(
            "SELECT 1 FROM workforce.skill_request WHERE employee_id = $1 AND status = 'open'",
            connection,
            transaction))
        {
            open.Parameters.AddWithValue(reportEmployeeId);
            if (await open.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null)
                throw new InvalidOperationException("An open skill request already exists for this person.");
        }

        var requestId = Guid.NewGuid();
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.skill_request (
                request_id, employee_id, manager_employee_id, status, manager_note, requested_at)
            VALUES ($1, $2, $3, 'open', $4, now())
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(requestId);
            insert.Parameters.AddWithValue(reportEmployeeId);
            insert.Parameters.AddWithValue(managerEmployeeId);
            insert.Parameters.AddWithValue(text);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await _audit.WriteAsync(
            connection,
            transaction,
            new AuditEntry(managerEmployeeId, "workforce.skill_requested", "workforce.skill_request", requestId, Guid.NewGuid().ToString(), "{}"),
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task WithdrawSkillRequestAsync(
        string managerEmployeeId,
        Guid requestId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE workforce.skill_request
            SET status = 'withdrawn', completed_at = now()
            WHERE request_id = $1 AND manager_employee_id = $2 AND status = 'open'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(requestId);
        command.Parameters.AddWithValue(managerEmployeeId);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new InvalidOperationException("That skill request is not open for this manager.");

        await _audit.WriteAsync(
            connection,
            transaction,
            new AuditEntry(managerEmployeeId, "workforce.skill_request_withdrawn", "workforce.skill_request", requestId, Guid.NewGuid().ToString(), "{}"),
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<SkillRequestView?> ReadOpenSkillRequestAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT request.request_id, request.manager_employee_id, manager.display_name,
                   request.manager_note, request.requested_at, request.status,
                   request.employee_note, request.completed_at
            FROM workforce.skill_request AS request
            JOIN workforce.person AS manager ON manager.employee_id = request.manager_employee_id
            WHERE request.employee_id = $1 AND request.status = 'open'
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new SkillRequestView(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            Timestamp(reader.GetValue(4)),
            reader.GetString(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : Timestamp(reader.GetValue(7)));
    }

    public async Task CompleteSkillRequestAsync(
        string employeeId,
        Guid requestId,
        string? note,
        CancellationToken cancellationToken)
    {
        var declared = await _declaredSkills.ListAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (declared.Count == 0)
            throw new InvalidOperationException("Add at least one declared skill before sending confirmation.");

        var text = note?.Trim() ?? "";
        if (text.Length > ManagerNoteLimit)
            throw new InvalidOperationException("The confirmation note can be at most 500 characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE workforce.skill_request
            SET status = 'completed', employee_note = $3, completed_at = now()
            WHERE request_id = $1 AND employee_id = $2 AND status = 'open'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(requestId);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(text);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new InvalidOperationException("That skill request is not open.");

        await _audit.WriteAsync(
            connection,
            transaction,
            new AuditEntry(employeeId, "workforce.skill_request_completed", "workforce.skill_request", requestId, Guid.NewGuid().ToString(), "{}"),
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<CompletedSkillRequestReview>> ReadCompletedSkillRequestsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT request.request_id, request.employee_id, person.display_name,
                   request.employee_note, request.completed_at,
                   (SELECT count(*) FROM workforce.person_declared_skill AS declared WHERE declared.employee_id = request.employee_id)
            FROM workforce.skill_request AS request
            JOIN workforce.person AS person ON person.employee_id = request.employee_id
            WHERE request.manager_employee_id = $1 AND request.status = 'completed'
            ORDER BY request.completed_at DESC
            LIMIT 20
            """,
            connection);
        command.Parameters.AddWithValue(managerEmployeeId);
        var rows = new List<CompletedSkillRequestReview>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new CompletedSkillRequestReview(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                Timestamp(reader.GetValue(4)),
                Convert.ToInt32(reader.GetValue(5))));
        }

        return rows;
    }

    public async Task<IReadOnlyList<JobProfileOption>> ListAssignableProfilesAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        string zoneId,
        CancellationToken cancellationToken)
    {
        await RequireReport(managerEmployeeId, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        string? competencyCode;
        string? designationCode;
        string? designationName;
        await using (var person = new NpgsqlCommand(
            """
            SELECT competency.code, person.designation_code, designation.display_name
            FROM workforce.person AS person
            JOIN workforce.person_competency AS link ON link.employee_id = person.employee_id
            JOIN taxonomy.competency AS competency ON competency.competency_id = link.competency_id
            LEFT JOIN workforce.designation AS designation ON designation.designation_code = person.designation_code
            WHERE person.employee_id = $1
            """,
            connection))
        {
            person.Parameters.AddWithValue(reportEmployeeId);
            await using var reader = await person.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That person has no competency.");
            competencyCode = reader.GetString(0);
            designationCode = reader.IsDBNull(1) ? null : reader.GetString(1);
            designationName = reader.IsDBNull(2) ? null : reader.GetString(2);
        }

        var declared = await _declaredSkills.ListAsync(reportEmployeeId, cancellationToken).ConfigureAwait(false);
        var declaredMap = declared.ToDictionary(skill => skill.SkillCode, skill => skill.ProficiencyRank, StringComparer.Ordinal);

        var profiles = new List<(Guid Id, string Code, string Name, string Band, bool Typical, Guid BenchmarkVersionId)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT profile.profile_id, profile.code, profile.display_name, profile.band,
                   version.benchmark_version_id,
                   CASE
                       WHEN designation.display_name IS NOT NULL
                            AND (profile.band = designation.display_name
                                 OR (person.designation_code = 'senior-associate' AND profile.band = 'Senior'))
                       THEN true
                       ELSE false
                   END AS typical
            FROM workforce.person AS person
            JOIN workforce.person_competency AS link ON link.employee_id = person.employee_id
            JOIN job_architecture.job_profile AS profile
                ON profile.competency_code = (
                    SELECT competency.code FROM taxonomy.competency AS competency WHERE competency.competency_id = link.competency_id)
            JOIN benchmark.version AS version
                ON version.job_profile_id = profile.profile_id AND version.status = 'published'
            JOIN catalogue.profile_assignment_activation AS active
                ON active.profile_id = profile.profile_id
               AND active.zone_id = $3
            LEFT JOIN workforce.designation AS designation ON designation.designation_code = person.designation_code
            WHERE person.employee_id = $1
              AND profile.competency_code = $2
            ORDER BY typical DESC, profile.display_name
            """,
            connection))
        {
            command.Parameters.AddWithValue(reportEmployeeId);
            command.Parameters.AddWithValue(competencyCode);
            command.Parameters.AddWithValue(zoneId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                profiles.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetBoolean(5),
                    reader.GetGuid(4)));
            }
        }

        var options = new List<JobProfileOption>();
        foreach (var profile in profiles)
        {
            var targets = await ReadTargets(connection, profile.BenchmarkVersionId, declaredMap, cancellationToken).ConfigureAwait(false);
            options.Add(new JobProfileOption(
                profile.Id,
                profile.Code,
                profile.Name,
                profile.Band,
                profile.Typical,
                targets));
        }

        _ = designationCode;
        _ = designationName;
        return options;
    }

    public async Task<Guid> ProposeJobProfileAsync(
        string managerEmployeeId,
        string reportEmployeeId,
        Guid jobProfileId,
        string zoneId,
        CancellationToken cancellationToken)
    {
        await RequireReport(managerEmployeeId, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        await EnsureAssignableProfile(reportEmployeeId, jobProfileId, zoneId, cancellationToken).ConfigureAwait(false);

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var previousProfileId = await CurrentProfileId(connection, transaction, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        await SupersedePending(connection, transaction, reportEmployeeId, cancellationToken).ConfigureAwait(false);

        var assignmentId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.Add(AssignmentWindow);
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.profile_assignment (
                assignment_id, employee_id, job_profile_id, manager_employee_id,
                status, proposed_at, expires_at)
            VALUES ($1, $2, $3, $4, 'pending_employee', now(), $5)
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(assignmentId);
            insert.Parameters.AddWithValue(reportEmployeeId);
            insert.Parameters.AddWithValue(jobProfileId);
            insert.Parameters.AddWithValue(managerEmployeeId);
            insert.Parameters.AddWithValue(expiresAt);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await _audit.WriteAsync(
            connection,
            transaction,
            new AuditEntry(
                managerEmployeeId,
                "workforce.job_profile_proposed",
                "workforce.profile_assignment",
                assignmentId,
                Guid.NewGuid().ToString(),
                $"{{\"profileId\":\"{jobProfileId}\"}}"),
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        if (previousProfileId.HasValue && previousProfileId.Value != jobProfileId)
            await RebaselineAsync(reportEmployeeId, previousProfileId.Value, cancellationToken).ConfigureAwait(false);
        return assignmentId;
    }

    public async Task<ProfileAssignmentView?> ReadEmployeeAssignmentAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT assignment.assignment_id, assignment.job_profile_id, profile.display_name, profile.band,
                   assignment.status, assignment.proposed_at, assignment.expires_at,
                   manager.display_name, assignment.employee_note
            FROM workforce.profile_assignment AS assignment
            JOIN job_architecture.job_profile AS profile ON profile.profile_id = assignment.job_profile_id
            JOIN workforce.person AS manager ON manager.employee_id = assignment.manager_employee_id
            WHERE assignment.employee_id = $1 AND assignment.status = 'pending_employee'
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new ProfileAssignmentView(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            Timestamp(reader.GetValue(5)),
            Timestamp(reader.GetValue(6)),
            reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8));
    }

    public async Task AcceptAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        string? note,
        string zoneId,
        string actorId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var text = note?.Trim() ?? "";
        if (text.Length > ManagerNoteLimit)
            throw new InvalidOperationException("The note can be at most 500 characters.");
        _ = zoneId;
        _ = actorId;
        _ = correlationId;

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        Guid profileId;
        await using (var command = new NpgsqlCommand(
            """
            UPDATE workforce.profile_assignment
            SET status = 'accepted', employee_note = $3, decided_at = now()
            WHERE assignment_id = $1 AND employee_id = $2 AND status = 'pending_employee'
            RETURNING job_profile_id
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(assignmentId);
            command.Parameters.AddWithValue(employeeId);
            command.Parameters.AddWithValue(text);
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (result is not Guid assigned)
                throw new InvalidOperationException("That assignment is not pending.");
            profileId = assigned;
        }

        await using (var update = new NpgsqlCommand(
            "UPDATE workforce.person SET job_profile_id = $2 WHERE employee_id = $1",
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(employeeId);
            update.Parameters.AddWithValue(profileId);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await _audit.WriteAsync(
            connection,
            transaction,
            new AuditEntry(employeeId, "workforce.job_profile_assigned", "workforce.profile_assignment", assignmentId, correlationId, $"{{\"profileId\":\"{profileId}\"}}"),
            cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RejectAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        string? note,
        CancellationToken cancellationToken)
    {
        var text = note?.Trim() ?? "";
        if (text.Length > ManagerNoteLimit)
            throw new InvalidOperationException("The note can be at most 500 characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            UPDATE workforce.profile_assignment
            SET status = 'rejected', employee_note = $3, decided_at = now()
            WHERE assignment_id = $1 AND employee_id = $2 AND status = 'pending_employee'
            """,
            connection);
        command.Parameters.AddWithValue(assignmentId);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(text);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
            throw new InvalidOperationException("That assignment is not pending.");
    }

    public async Task CreateChangeRequestAsync(
        string employeeId,
        Guid assignmentId,
        Guid recommendedProfileId,
        string rationale,
        CancellationToken cancellationToken)
    {
        var text = rationale.Trim();
        if (text.Length is < 1 or > ManagerNoteLimit)
            throw new InvalidOperationException("Explain why the proposed profile is not aligned.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string managerId;
        Guid proposedProfileId;
        await using (var assignment = new NpgsqlCommand(
            """
            SELECT manager_employee_id, job_profile_id
            FROM workforce.profile_assignment
            WHERE assignment_id = $1 AND employee_id = $2 AND status = 'pending_employee'
            """,
            connection,
            transaction))
        {
            assignment.Parameters.AddWithValue(assignmentId);
            assignment.Parameters.AddWithValue(employeeId);
            await using var reader = await assignment.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That assignment is not pending.");
            managerId = reader.GetString(0);
            proposedProfileId = reader.GetGuid(1);
        }

        if (proposedProfileId == recommendedProfileId)
            throw new InvalidOperationException("Choose a different profile.");

        await using (var open = new NpgsqlCommand(
            "SELECT 1 FROM workforce.profile_change_request WHERE assignment_id = $1 AND status = 'open'",
            connection,
            transaction))
        {
            open.Parameters.AddWithValue(assignmentId);
            if (await open.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null)
                throw new InvalidOperationException("A change request is already open for this assignment.");
        }

        var requestId = Guid.NewGuid();
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO workforce.profile_change_request (
                request_id, assignment_id, employee_id, recommended_profile_id, rationale, status,
                manager_employee_id, filed_at)
            VALUES ($1, $2, $3, $4, $5, 'open', $6, now())
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(requestId);
            insert.Parameters.AddWithValue(assignmentId);
            insert.Parameters.AddWithValue(employeeId);
            insert.Parameters.AddWithValue(recommendedProfileId);
            insert.Parameters.AddWithValue(text);
            insert.Parameters.AddWithValue(managerId);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DecideChangeRequestAsync(
        string managerEmployeeId,
        Guid requestId,
        string decision,
        Guid? profileId,
        string? note,
        string zoneId,
        CancellationToken cancellationToken)
    {
        var normalized = decision.Trim().ToLowerInvariant();
        if (normalized is not ("approve" or "reject" or "counter"))
            throw new InvalidOperationException("Approve, reject, or counter this request.");

        var managerNote = note?.Trim() ?? "";
        if (managerNote.Length > ManagerNoteLimit)
            throw new InvalidOperationException("The note can be at most 500 characters.");

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string employeeId;
        Guid assignmentId;
        Guid recommendedProfileId;
        await using (var load = new NpgsqlCommand(
            """
            SELECT request.employee_id, request.assignment_id, request.recommended_profile_id
            FROM workforce.profile_change_request AS request
            WHERE request.request_id = $1
              AND request.manager_employee_id = $2
              AND request.status = 'open'
            """,
            connection,
            transaction))
        {
            load.Parameters.AddWithValue(requestId);
            load.Parameters.AddWithValue(managerEmployeeId);
            await using var reader = await load.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That change request is not open.");
            employeeId = reader.GetString(0);
            assignmentId = reader.GetGuid(1);
            recommendedProfileId = reader.GetGuid(2);
        }

        var status = normalized switch
        {
            "approve" => "approved",
            "reject" => "rejected",
            _ => "manager_counter"
        };
        var responseProfile = normalized switch
        {
            "approve" => recommendedProfileId,
            "counter" => profileId ?? throw new InvalidOperationException("Name the profile you recommend."),
            _ => (Guid?)null
        };

        await using (var update = new NpgsqlCommand(
            """
            UPDATE workforce.profile_change_request
            SET status = $3, manager_note = $4, manager_response_profile_id = $5, decided_at = now()
            WHERE request_id = $1 AND manager_employee_id = $2 AND status = 'open'
            """,
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(requestId);
            update.Parameters.AddWithValue(managerEmployeeId);
            update.Parameters.AddWithValue(status);
            update.Parameters.AddWithValue(managerNote);
            update.Parameters.AddWithValue((object?)responseProfile ?? DBNull.Value);
            if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That change request is not open.");
        }

        if (normalized is "approve" or "counter")
        {
            await SupersedePending(connection, transaction, employeeId, cancellationToken).ConfigureAwait(false);
            await using (var supersedeAssignment = new NpgsqlCommand(
                "UPDATE workforce.profile_assignment SET status = 'superseded', decided_at = now() WHERE assignment_id = $1",
                connection,
                transaction))
            {
                supersedeAssignment.Parameters.AddWithValue(assignmentId);
                await supersedeAssignment.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            var nextProfile = responseProfile!.Value;
            await EnsureAssignableProfile(employeeId, nextProfile, zoneId, cancellationToken).ConfigureAwait(false);
            var newAssignment = Guid.NewGuid();
            var expiresAt = DateTimeOffset.UtcNow.Add(AssignmentWindow);
            await using (var insert = new NpgsqlCommand(
                """
                INSERT INTO workforce.profile_assignment (
                    assignment_id, employee_id, job_profile_id, manager_employee_id,
                    status, proposed_at, expires_at)
                VALUES ($1, $2, $3, $4, 'pending_employee', now(), $5)
                """,
                connection,
                transaction))
            {
                insert.Parameters.AddWithValue(newAssignment);
                insert.Parameters.AddWithValue(employeeId);
                insert.Parameters.AddWithValue(nextProfile);
                insert.Parameters.AddWithValue(managerEmployeeId);
                insert.Parameters.AddWithValue(expiresAt);
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ChangeRequestReview>> ReadOpenChangeRequestsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT request.request_id, request.employee_id, person.display_name,
                   profile.display_name, request.rationale, request.filed_at
            FROM workforce.profile_change_request AS request
            JOIN workforce.person AS person ON person.employee_id = request.employee_id
            JOIN job_architecture.job_profile AS profile ON profile.profile_id = request.recommended_profile_id
            WHERE request.manager_employee_id = $1 AND request.status = 'open'
            ORDER BY request.filed_at
            """,
            connection);
        command.Parameters.AddWithValue(managerEmployeeId);
        var rows = new List<ChangeRequestReview>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ChangeRequestReview(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                Timestamp(reader.GetValue(5))));
        }

        return rows;
    }

    public async Task<IReadOnlyList<ProfileActivationNotice>> ReadActivationNoticesAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT active.activation_id, active.profile_id, profile.display_name, profile.band, active.activated_at
            FROM catalogue.profile_assignment_activation AS active
            JOIN job_architecture.job_profile AS profile ON profile.profile_id = active.profile_id
            JOIN workforce.person_competency AS link ON link.employee_id = $1
            JOIN taxonomy.competency AS competency ON competency.competency_id = link.competency_id
            LEFT JOIN workforce.manager_activation_notice AS notice
                ON notice.manager_employee_id = $1 AND notice.activation_id = active.activation_id
            WHERE profile.competency_code = competency.code
              AND (notice.dismissed_at IS NULL)
              AND active.activated_at > now() - interval '90 days'
            ORDER BY active.activated_at DESC
            """,
            connection);
        command.Parameters.AddWithValue(managerEmployeeId);
        var rows = new List<ProfileActivationNotice>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ProfileActivationNotice(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetString(2),
                reader.GetString(3),
                Timestamp(reader.GetValue(4))));
        }

        return rows;
    }

    public async Task DismissActivationNoticeAsync(
        string managerEmployeeId,
        Guid activationId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO workforce.manager_activation_notice (notice_id, manager_employee_id, activation_id, dismissed_at)
            VALUES ($1, $2, $3, now())
            ON CONFLICT (manager_employee_id, activation_id)
            DO UPDATE SET dismissed_at = EXCLUDED.dismissed_at
            """,
            connection);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(managerEmployeeId);
        command.Parameters.AddWithValue(activationId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TeamProfileGroup>> ReadTeamProfileGroupsAsync(
        string managerEmployeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT person.job_profile_id, COALESCE(profile.display_name, 'Unassigned'), person.display_name
            FROM workforce.management_relationship AS link
            JOIN workforce.person AS person ON person.employee_id = link.report_employee_id
            LEFT JOIN job_architecture.job_profile AS profile ON profile.profile_id = person.job_profile_id
            WHERE link.manager_employee_id = $1 AND person.employment_status = 'active'
            ORDER BY COALESCE(profile.display_name, 'Unassigned'), person.display_name
            """,
            connection);
        command.Parameters.AddWithValue(managerEmployeeId);
        var groups = new Dictionary<string, (Guid? ProfileId, string ProfileName, List<string> Members)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var profileId = reader.IsDBNull(0) ? (Guid?)null : reader.GetGuid(0);
            var profileName = reader.GetString(1);
            var member = reader.GetString(2);
            var key = profileId?.ToString() ?? "unassigned";
            if (!groups.TryGetValue(key, out var group))
                groups[key] = (profileId, profileName, []);
            group.Members.Add(member);
            groups[key] = group;
        }

        return groups.Values
            .Select(group => new TeamProfileGroup(group.ProfileId, group.ProfileName, group.Members))
            .ToList();
    }

    public async Task<IReadOnlyList<PracticeProfilePopulation>> ReadPracticeProfilePopulationAsync(
        string practiceCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT profile.profile_id, profile.display_name,
                   (SELECT count(*) FROM workforce.person AS person
                    WHERE person.job_profile_id = profile.profile_id),
                   (SELECT count(*) FROM workforce.profile_assignment AS assignment
                    WHERE assignment.job_profile_id = profile.profile_id
                      AND assignment.status = 'pending_employee')
            FROM job_architecture.job_profile AS profile
            JOIN taxonomy.competency AS competency ON competency.code = profile.competency_code
            JOIN taxonomy.practice AS practice ON practice.practice_id = competency.practice_id
            WHERE practice.code = $1
            ORDER BY profile.display_name
            """,
            connection);
        command.Parameters.AddWithValue(practiceCode);
        var rows = new List<PracticeProfilePopulation>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new PracticeProfilePopulation(
                reader.GetGuid(0),
                reader.GetString(1),
                Convert.ToInt32(reader.GetValue(2)),
                Convert.ToInt32(reader.GetValue(3))));
        }

        return rows;
    }

    public async Task ExpirePendingAssignmentsAsync(
        string zoneId,
        string actorId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var expired = new List<(Guid AssignmentId, string EmployeeId, Guid ProfileId)>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT assignment_id, employee_id, job_profile_id
            FROM workforce.profile_assignment
            WHERE status = 'pending_employee' AND expires_at < now()
            """,
            connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                expired.Add((reader.GetGuid(0), reader.GetString(1), reader.GetGuid(2)));
        }

        foreach (var row in expired)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var update = new NpgsqlCommand(
                """
                UPDATE workforce.profile_assignment
                SET status = 'auto_accepted', decided_at = now()
                WHERE assignment_id = $1 AND status = 'pending_employee'
                """,
                connection,
                transaction))
            {
                update.Parameters.AddWithValue(row.AssignmentId);
                if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }
            }

            await using (var person = new NpgsqlCommand(
                "UPDATE workforce.person SET job_profile_id = $2 WHERE employee_id = $1",
                connection,
                transaction))
            {
                person.Parameters.AddWithValue(row.EmployeeId);
                person.Parameters.AddWithValue(row.ProfileId);
                await person.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await _audit.WriteAsync(
                connection,
                transaction,
                new AuditEntry(actorId, "workforce.job_profile_auto_accepted", "workforce.profile_assignment", row.AssignmentId, Guid.NewGuid().ToString(), "{}"),
                cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        _ = zoneId;
    }

    private async Task<IReadOnlyList<DeclaredSkill>> ReadReportSkills(
        string managerEmployeeId,
        string reportEmployeeId,
        CancellationToken cancellationToken)
    {
        await RequireReport(managerEmployeeId, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        return await _declaredSkills.ListAsync(reportEmployeeId, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureAssignableProfile(
        string employeeId,
        Guid profileId,
        string zoneId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT 1
            FROM workforce.person AS person
            JOIN workforce.person_competency AS link ON link.employee_id = person.employee_id
            JOIN taxonomy.competency AS competency ON competency.competency_id = link.competency_id
            JOIN job_architecture.job_profile AS profile
                ON profile.profile_id = $2 AND profile.competency_code = competency.code
            JOIN catalogue.profile_assignment_activation AS active
                ON active.profile_id = profile.profile_id AND active.zone_id = $3
            WHERE person.employee_id = $1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(profileId);
        command.Parameters.AddWithValue(zoneId);
        if (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is null)
            throw new InvalidOperationException("That profile is not assignable for this person.");
    }

    private static async Task SupersedePending(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE workforce.profile_assignment
            SET status = 'superseded', decided_at = now()
            WHERE employee_id = $1 AND status = 'pending_employee'
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Guid?> CurrentProfileId(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT job_profile_id FROM workforce.person WHERE employee_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is Guid profileId ? profileId : null;
    }

    private async Task RebaselineAsync(string employeeId, Guid previousProfileId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            DELETE FROM activation.sitting_authorization AS authorization
            USING benchmark.version AS version
            WHERE authorization.subject_id = $1
              AND authorization.consumed_at IS NULL
              AND version.benchmark_version_id = authorization.benchmark_version_id
              AND version.job_profile_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(previousProfileId);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<JobProfileTarget>> ReadTargets(
        NpgsqlConnection connection,
        Guid benchmarkVersionId,
        IReadOnlyDictionary<string, int> declared,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_code, skill_name, proficiency_rank, proficiency_name
            FROM benchmark.target
            WHERE benchmark_version_id = $1
            ORDER BY skill_name
            """,
            connection);
        command.Parameters.AddWithValue(benchmarkVersionId);
        var targets = new List<JobProfileTarget>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            _ = declared;
            targets.Add(new JobProfileTarget(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetString(3)));
        }

        return targets;
    }

    private async Task<ManagementLink> RequireReport(string managerEmployeeId, string reportEmployeeId, CancellationToken cancellationToken)
    {
        var link = await _directory.FindCurrentLinkAsync(managerEmployeeId, reportEmployeeId, cancellationToken).ConfigureAwait(false);
        return link ?? throw new UnauthorizedAccessException("That person is not an active direct report.");
    }

    private static DateTimeOffset Timestamp(object value) => value switch
    {
        DateTimeOffset offset => offset,
        DateTime time => new DateTimeOffset(DateTime.SpecifyKind(time, time.Kind == DateTimeKind.Unspecified ? DateTimeKind.Utc : time.Kind)),
        _ => throw new InvalidOperationException("A timestamp was not returned.")
    };

}