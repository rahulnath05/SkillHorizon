using System.Globalization;
using System.Reflection;
using Npgsql;
using SkillHorizon.Learning.Assistant;

namespace SkillHorizon.Learning;

/// <summary>
/// Copies settings rows onto the option objects the service already uses:
/// assessment.setting onto AssessmentOptions, progress.assistant_setting onto
/// AssistantOptions. A row's name is the property it sets. Configuration gives
/// the starting values; a row wins. Read every 30 seconds and right after a
/// Studio save. A row that cannot be read is skipped and logged, never guessed.
/// </summary>
public sealed class TableSettings : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    // Deployment and secrets stay in configuration; a table row never sets them.
    private static readonly HashSet<string> ConfigurationOnly = new(StringComparer.Ordinal)
    {
        nameof(AssistantOptions.Provider), nameof(AssistantOptions.Endpoint), nameof(AssistantOptions.Model),
        nameof(AssistantOptions.KeySecretName), nameof(AssistantOptions.Purpose)
    };

    private readonly NpgsqlDataSource _assessment;
    private readonly NpgsqlDataSource _progress;
    private readonly AssessmentOptions _assessmentOptions;
    private readonly AssistantOptions _assistantOptions;
    private readonly ILogger<TableSettings> _log;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public TableSettings(NpgsqlDataSource assessment, NpgsqlDataSource progress, AssessmentOptions assessmentOptions, AssistantOptions assistantOptions, ILogger<TableSettings> log)
    {
        _assessment = assessment;
        _progress = progress;
        _assessmentOptions = assessmentOptions;
        _assistantOptions = assistantOptions;
        _log = log;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Apply(_assessmentOptions, await Rows(_assessment, "SELECT name, value FROM assessment.setting", cancellationToken).ConfigureAwait(false));
            Apply(_assistantOptions, await Rows(_progress, "SELECT name, value FROM progress.assistant_setting", cancellationToken).ConfigureAwait(false));
        }
        finally
        {
            _gate.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException)
            {
                // Before the migrations run, or while the database restarts: keep the last values.
                _log.LogWarning(exception, "settings.refresh_failed");
            }

            try
            {
                await Task.Delay(Every, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private static async Task<IReadOnlyList<(string Name, string Value)>> Rows(NpgsqlDataSource source, string sql, CancellationToken cancellationToken)
    {
        var rows = new List<(string, string)>();
        await using var connection = await source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            rows.Add((reader.GetString(0), reader.GetString(1)));
        return rows;
    }

    private void Apply(object target, IReadOnlyList<(string Name, string Value)> rows)
    {
        foreach (var (name, value) in rows)
        {
            if (ConfigurationOnly.Contains(name))
                continue;
            var property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property is null || !property.CanWrite)
            {
                _log.LogWarning("settings.unknown {Setting}", name);
                continue;
            }

            if (Parse(property.PropertyType, value) is { } parsed)
            {
                if (!Equals(property.GetValue(target), parsed))
                    property.SetValue(target, parsed);
            }
            else
            {
                _log.LogWarning("settings.unreadable {Setting} {Value}", name, value);
            }
        }
    }

    /// <summary>The typed value, or null when the text is not one. Used by Studio to refuse a bad edit.</summary>
    public static object? Parse(Type type, string value) => type switch
    {
        _ when type == typeof(string) => value,
        _ when type == typeof(int) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null,
        _ when type == typeof(double) => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null,
        _ when type == typeof(bool) => bool.TryParse(value, out var flag) ? flag : null,
        _ => null
    };

    /// <summary>The property a settings row sets, or null when no such setting may be set from a table.</summary>
    public static Type? TypeOf(Type options, string name) =>
        ConfigurationOnly.Contains(name) ? null : options.GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is { CanWrite: true } property ? property.PropertyType : null;
}
