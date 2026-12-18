using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class PostgresEmployeeHomeScreen(
    IEmployeeRolePage rolePage,
    IEmployeeMySkills mySkills,
    ILearningPathScreenView pathScreen) : IEmployeeHomeScreen
{
    public async Task<EmployeeHomeScreenView> LoadAsync(string employeeId, DateOnly asOf, CancellationToken cancellationToken)
    {
        var role = await rolePage.LoadAsync(employeeId, asOf, cancellationToken).ConfigureAwait(false);
        var skills = await mySkills.LoadAsync(employeeId, asOf, "primary", cancellationToken).ConfigureAwait(false);
        var path = await pathScreen.LoadAsync(employeeId, cancellationToken).ConfigureAwait(false);

        var state = MapState(role.Lifecycle);
        var roleTitle = skills.RoleTitle ?? FormatRoleTitle(role);
        var pendingBanner = role.Pending is null
            ? null
            : new EmployeeHomePendingBanner(
                role.Pending.ManagerDisplayName,
                role.Pending.ManagerComment,
                FormatPendingRoleTitle(role.Pending));

        var readiness = BuildReadiness(state, role, skills);
        var assessments = BuildAssessments(state, skills, path);
        var learning = BuildLearningPath(path);
        var studyPace = new EmployeeHomeStudyPace(
            path.WeeklyPlan?.HoursPerWeek ?? 1,
            path.WeeklyPlan?.ExpectedFinishDate.ToString("yyyy-MM-dd"));
        var skillSummary = new EmployeeHomeSkillsSummary(
            skills.AddedSkills.Count,
            skills.RoleSkills.Count);
        var upNext = BuildUpNext(state, role, skills, path, pendingBanner, skillSummary.AddedByYou);

        return new EmployeeHomeScreenView(
            skills.DisplayName,
            state,
            roleTitle,
            pendingBanner,
            readiness,
            assessments,
            learning,
            studyPace,
            skillSummary,
            upNext);
    }

    private static string MapState(string lifecycle) =>
        lifecycle switch
        {
            "none" => "none",
            "pending" => "pending",
            _ => "pursuing"
        };

    private static string? FormatRoleTitle(EmployeeRolePageView role) =>
        role.Header is null ? null : $"{role.Header.RoleName} ({role.Header.LevelCode})";

    private static string FormatPendingRoleTitle(RoleMappingPendingAssignment pending)
    {
        return pending.Track is { Length: > 0 }
            ? $"{pending.RoleName} ({pending.Level})"
            : $"{pending.RoleName} ({pending.Level})";
    }

    private static EmployeeHomeReadiness BuildReadiness(string state, EmployeeRolePageView role, EmployeeMySkillsView skills)
    {
        if (state == "none")
            return new EmployeeHomeReadiness(0, 0, 0, 0);

        if (state == "pending")
        {
            var total = role.Sections.Sum(section => section.Skills.Count);
            return new EmployeeHomeReadiness(0, total, 0, 0);
        }

        var roleSkills = skills.RoleSkills;
        var met = roleSkills.Count(row => string.Equals(row.Status, ProgressStatus.AtTarget, StringComparison.Ordinal));
        var gaps = roleSkills.Count(row => string.Equals(row.Status, ProgressStatus.Gap, StringComparison.Ordinal));
        var notAssessed = roleSkills.Count(row => string.Equals(row.Status, ProgressStatus.NotTested, StringComparison.Ordinal));
        return new EmployeeHomeReadiness(met, roleSkills.Count, gaps, notAssessed);
    }

    private static EmployeeHomeAssessments BuildAssessments(string state, EmployeeMySkillsView skills, LearningPathScreen path)
    {
        if (state == "pending")
            return new EmployeeHomeAssessments(0, 0, 0, true);

        var now = DateTimeOffset.UtcNow;
        var assessable = skills.RoleSkills
            .Concat(skills.AddedSkills)
            .Where(row => !string.Equals(row.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal))
            .ToList();

        var onCooldown = assessable.Count(row => IsOnCooldown(row, now));
        var readyNow = state == "none"
            ? skills.AddedSkills.Count(row => !IsOnCooldown(row, now)
                && !string.Equals(row.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal))
            : assessable.Count(row => !IsOnCooldown(row, now));

        var readyForRetake = path.RoleSkillGroups.SelectMany(g => g.Steps)
            .Concat(path.OtherSkillGroups.SelectMany(g => g.Steps))
            .Count(step => string.Equals(step.Status, "ready_for_retake", StringComparison.Ordinal));

        return new EmployeeHomeAssessments(readyNow, readyForRetake, onCooldown, false);
    }

    private static EmployeeHomeLearningPath BuildLearningPath(LearningPathScreen path)
    {
        var passed = path.CompletedSteps.Count;
        var total = passed + path.StepsToGo;
        return new EmployeeHomeLearningPath(
            passed,
            total,
            path.ReadingHoursLeft,
            path.WeeklyPlan?.ExpectedFinishDate.ToString("yyyy-MM-dd"));
    }

    private static IReadOnlyList<EmployeeHomeUpNextItem> BuildUpNext(
        string state,
        EmployeeRolePageView role,
        EmployeeMySkillsView skills,
        LearningPathScreen path,
        EmployeeHomePendingBanner? pending,
        int addedByYou)
    {
        if (state == "pending" && pending is not null)
        {
            return
            [
                new EmployeeHomeUpNextItem(
                    "review",
                    "Needs your review",
                    pending.AssignedRoleTitle,
                    "Assigned by your manager",
                    "Review the role skills, then approve or reject",
                    "Review role",
                    true,
                    "/workspace/role#role-proposal"),
                new EmployeeHomeUpNextItem(
                    "skills",
                    "Your skills",
                    "Skills you already have",
                    $"{addedByYou} added by you",
                    "You can keep adding skills while the role waits",
                    "Manage skills",
                    false,
                    "/workspace/skills")
            ];
        }

        if (state == "none")
        {
            return
            [
                new EmployeeHomeUpNextItem(
                    "skills",
                    "Your skills",
                    "Skills you already have",
                    $"{addedByYou} added by you",
                    "Add skills so your profile is ready when a role is assigned",
                    "Add skills",
                    true,
                    "/workspace/skills")
            ];
        }

        var items = new List<EmployeeHomeUpNextItem>();
        var orderedSteps = path.RoleSkillGroups
            .OrderBy(group => group.SuggestedOrder)
            .SelectMany(group => group.Steps.Select(step => (group, step)))
            .Concat(path.OtherSkillGroups
                .OrderBy(group => group.SuggestedOrder)
                .SelectMany(group => group.Steps.Select(step => (group, step))))
            .ToList();

        var now = DateTimeOffset.UtcNow;
        var retake = orderedSteps.FirstOrDefault(pair => string.Equals(pair.step.Status, "ready_for_retake", StringComparison.Ordinal));
        if (!string.IsNullOrEmpty(retake.group?.SkillCode))
        {
            items.Add(new EmployeeHomeUpNextItem(
                "retake",
                "Ready for retake",
                retake.group.SkillName,
                $"L{retake.step.FromLevel} → L{retake.step.ToLevel}",
                "Lesson 100% read — ready to test again",
                "Retake assessment",
                true,
                $"/workspace/start-assessment?skill={Uri.EscapeDataString(retake.group.SkillCode)}&step={retake.step.StepId}"));
        }

        var lessonContinue = orderedSteps.FirstOrDefault(pair =>
            !items.Any(existing => existing.Kind == "lesson" && existing.Title == pair.group.SkillName)
            && (string.Equals(pair.step.Status, "in_progress", StringComparison.Ordinal)
                || string.Equals(pair.step.Status, "open", StringComparison.Ordinal)));

        if (!string.IsNullOrEmpty(lessonContinue.group?.SkillCode))
        {
            items.Add(LessonItem(lessonContinue.group, lessonContinue.step, "Continue learning", lessonContinue.step.Status));
        }

        var assess = skills.RoleSkills.FirstOrDefault(skill =>
            string.Equals(skill.Status, ProgressStatus.NotTested, StringComparison.Ordinal)
            && !IsOnCooldown(skill, now));
        if (assess is not null)
        {
            var core = assess.IsCore ? "Core · " : "";
            items.Add(new EmployeeHomeUpNextItem(
                "assess",
                "Ready to assess",
                assess.Name,
                $"{core}Benchmark L{assess.TargetLevel}",
                "Not assessed yet",
                "Start assessment",
                items.Count == 0,
                $"/workspace/start-assessment?skill={Uri.EscapeDataString(assess.SkillCode)}"));
        }

        var cooldownLesson = orderedSteps.FirstOrDefault(pair =>
            pair.step.CooldownUntil is not null
            && !string.Equals(pair.step.Status, "ready_for_retake", StringComparison.Ordinal)
            && !string.Equals(pair.step.Status, "retake_waiting", StringComparison.Ordinal)
            && !items.Any(existing => existing.Navigate.Contains(pair.step.StepId.ToString(), StringComparison.Ordinal)));

        if (!string.IsNullOrEmpty(cooldownLesson.group?.SkillCode))
        {
            items.Add(LessonItem(cooldownLesson.group, cooldownLesson.step, "Lessons open", cooldownLesson.step.Status));
        }

        return items.Take(4).ToList();
    }

    private static EmployeeHomeUpNextItem LessonItem(
        LearningPathSkillGroup group,
        LearningPathStepCard step,
        string tag,
        string status)
    {
        var reading = step.RemainingMinutes <= 0
            ? "Not started"
            : step.RemainingMinutes < 60
                ? $"~{step.RemainingMinutes} min reading left · {StatusDetail(status)}"
                : $"~{Math.Round(step.RemainingMinutes / 60m, 1)} hr reading left · {StatusDetail(status)}";

        if (step.CooldownUntil is not null)
            reading = $"Retake from {step.CooldownUntil.Value:d MMM} · {reading.Split('·').Last().Trim()}";

        return new EmployeeHomeUpNextItem(
            "lesson",
            tag,
            group.SkillName,
            $"L{step.FromLevel} → L{step.ToLevel}",
            reading,
            "Open lesson",
            false,
            $"/workspace/learning-path-step?step={step.StepId}");
    }

    private static string StatusDetail(string status) =>
        status switch
        {
            "open" => "Not started",
            "in_progress" => "In progress",
            "done_by_employee" => "Lesson done",
            _ => "In progress"
        };

    private static bool IsOnCooldown(EmployeeMySkillRow skill, DateTimeOffset now) =>
        skill.CooldownUntil is not null && skill.CooldownUntil.Value > now;
}