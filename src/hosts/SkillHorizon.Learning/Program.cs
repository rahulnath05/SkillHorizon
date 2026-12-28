using Npgsql;
using SkillHorizon.Database;
using SkillHorizon.Hosting;
using SkillHorizon.Learning;
using SkillHorizon.Learning.Assistant;

var builder = WebApplication.CreateBuilder(args);
var options = builder.BindSkillHorizonOptions();
if (string.IsNullOrWhiteSpace(options.AssessmentConnectionString) || string.IsNullOrWhiteSpace(options.ProgressConnectionString))
    throw new InvalidOperationException("SkillHorizon assessment and progress connection strings are required.");
if (string.IsNullOrWhiteSpace(options.ApiUrl))
    throw new InvalidOperationException("SkillHorizon:ApiUrl is required.");
if (string.IsNullOrWhiteSpace(options.EvidenceRoot))
    throw new InvalidOperationException("SkillHorizon:EvidenceRoot is required.");

builder.AddSkillHorizonTelemetry("skillhorizon-learning");
builder.Services.AddSkillHorizonSecrets();
builder.Services.AddSingleton(NpgsqlDataSource.Create(options.AssessmentConnectionString));
builder.Services.AddSingleton(_ => new ProgressData(NpgsqlDataSource.Create(options.ProgressConnectionString)));
var assessmentRules = builder.Configuration.GetSection(AssessmentOptions.SectionName).Get<AssessmentOptions>() ?? new AssessmentOptions();
builder.Services.AddSingleton(assessmentRules);
builder.Services.AddTransient<ResilientCoreHandler>();
builder.Services.AddHttpClient<CoreCaller>((_, client) =>
{
    client.BaseAddress = new Uri(options.ApiUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<ResilientCoreHandler>()
  .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
  {
      PooledConnectionLifetime = TimeSpan.FromMinutes(2),
      MaxConnectionsPerServer = 256
  });
builder.Services.AddSingleton<IExternalCatalog, UnconnectedCatalog>();
builder.Services.AddSingleton(serviceProvider =>
{
    var progress = new ProgressSteps(serviceProvider.GetRequiredService<ProgressData>().Source, serviceProvider.GetRequiredService<CoreCaller>().Client);
    var key = serviceProvider.GetRequiredService<ISecretStore>()
        .GetRequiredAsync(options.LearningServiceKeySecretName, CancellationToken.None)
        .GetAwaiter()
        .GetResult();
    return new AssessmentSession(
        serviceProvider.GetRequiredService<NpgsqlDataSource>(),
        serviceProvider.GetRequiredService<CoreCaller>().Client,
        progress,
        key,
        serviceProvider.GetRequiredService<AssessmentOptions>(),
        serviceProvider.GetRequiredService<ILogger<AssessmentSession>>());
});
builder.Services.AddSingleton(serviceProvider =>
{
    // Without a content key a zone cannot import a bundle; it can still serve what it has.
    string contentKey;
    try
    {
        contentKey = serviceProvider.GetRequiredService<ISecretStore>()
            .GetRequiredAsync("content-signing-key", CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }
    catch (InvalidOperationException)
    {
        contentKey = "";
    }
    return new FamilyBank(
        serviceProvider.GetRequiredService<NpgsqlDataSource>(),
        serviceProvider.GetRequiredService<AssessmentBank>(),
        contentKey,
        builder.Configuration.GetValue("SkillHorizon:Assessment:AllowUnapprovedContent", false));
});
builder.Services.AddSingleton(serviceProvider =>
    new ProgressSteps(serviceProvider.GetRequiredService<ProgressData>().Source, serviceProvider.GetRequiredService<CoreCaller>().Client));
builder.Services.AddSingleton<IEvidenceFiles>(_ => new FileEvidenceStore(options.EvidenceRoot));
builder.Services.AddSingleton(serviceProvider => new DevelopmentPaths(
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<CoreCaller>().Client,
    serviceProvider.GetRequiredService<IEvidenceFiles>()));
builder.Services.AddSingleton(serviceProvider => new EmployeeRecord(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<CoreCaller>().Client,
    serviceProvider.GetRequiredService<IEvidenceFiles>()));
builder.Services.AddSingleton(serviceProvider => new AssessmentOperations(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<CoreCaller>().Client));
builder.Services.AddSingleton(serviceProvider => new AssessmentBank(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<CoreCaller>().Client));
var assistantOptions = builder.Configuration.GetSection(AssistantOptions.SectionName).Get<AssistantOptions>() ?? new AssistantOptions();
builder.Services.AddSingleton(assistantOptions);
builder.Services.AddHttpClient("assistant-model");
builder.Services.AddSingleton<IAssistantModel>(serviceProvider =>
{
    // M1: OpenAI for local development, Azure OpenAI in a client zone. Anything else is "not connected".
    var provider = assistantOptions.Provider.Trim().ToLowerInvariant();
    if (provider is not ("openai" or "azure-openai") || string.IsNullOrWhiteSpace(assistantOptions.Model))
        return new NotConnectedModel();
    string key;
    try
    {
        key = serviceProvider.GetRequiredService<ISecretStore>()
            .GetRequiredAsync(assistantOptions.KeySecretName, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }
    catch (InvalidOperationException)
    {
        serviceProvider.GetRequiredService<ILogger<EmployeeAssistant>>().LogWarning("assistant.model_key_missing {Secret}", assistantOptions.KeySecretName);
        return new NotConnectedModel();
    }
    var http = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("assistant-model");
    // The per-call limit comes from the settings table and is applied per request; this is only a backstop.
    http.Timeout = TimeSpan.FromMinutes(2);
    return new OpenAiChatModel(http, assistantOptions, key);
});
builder.Services.AddSingleton(serviceProvider =>
    new TimelineReader(serviceProvider.GetRequiredService<CoreCaller>().Client));
builder.Services.AddSingleton(serviceProvider => new FactReader(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<CoreCaller>().Client,
    serviceProvider.GetRequiredService<TimelineReader>()));
builder.Services.AddSingleton(serviceProvider => new AssistantTextStore(serviceProvider.GetRequiredService<ProgressData>().Source));
builder.Services.AddSingleton(serviceProvider => new TableSettings(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<AssessmentOptions>(),
    assistantOptions,
    serviceProvider.GetRequiredService<ILogger<TableSettings>>()));
builder.Services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TableSettings>());
builder.Services.AddSingleton(serviceProvider => new StudioTables(
    serviceProvider.GetRequiredService<NpgsqlDataSource>(),
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<AssessmentBank>(),
    serviceProvider.GetRequiredService<TableSettings>(),
    serviceProvider.GetRequiredService<AssistantTextStore>()));
builder.Services.AddSingleton(serviceProvider => new EmployeeAssistant(
    serviceProvider.GetRequiredService<FactReader>(),
    serviceProvider.GetRequiredService<ProgressData>().Source,
    serviceProvider.GetRequiredService<CoreCaller>().Client,
    serviceProvider.GetRequiredService<IAssistantModel>(),
    assistantOptions,
    serviceProvider.GetRequiredService<AssessmentOptions>(),
    serviceProvider.GetRequiredService<AssistantTextStore>(),
    serviceProvider.GetRequiredService<ILogger<EmployeeAssistant>>()));
builder.Services.AddSingleton<ItemFixture>();
builder.Services.AddSingleton<StudioMeasureFixture>();
builder.Services.AddSingleton(_ => new PersonaLearningFixture(
    NpgsqlDataSource.Create(options.AssessmentConnectionString),
    NpgsqlDataSource.Create(options.ProgressConnectionString),
    options.DomainConnectionString,
    options.EvidenceRoot));
builder.Services.AddHealthChecks()
    .AddNpgSql(options.AssessmentConnectionString, name: "assessment-postgres")
    .AddNpgSql(options.ProgressConnectionString, name: "progress-postgres");
builder.AddDevelopmentSwagger();

var app = builder.Build();
if (options.MigrateOnStartup)
{
    SchemaMigrator.ApplyAssessment(options.AssessmentConnectionString);
    SchemaMigrator.ApplyProgress(options.ProgressConnectionString);
}

app.UseDevelopmentSwagger();
app.UseSkillHorizonRequestLogging();
app.MapHealthChecks("/health");
app.MapPost("/sittings", async (HttpContext context, AssessmentSession sessions, CancellationToken cancellationToken) =>
{
    try
    {
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        return Results.Ok(await sessions.OpenAsync(token, cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Sitting refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/sittings/{sittingId:guid}/responses", async (Guid sittingId, HttpContext context, AssessmentSession sessions, AnswerBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        return Results.Ok(await sessions.AnswerAsync(sittingId, token, body?.ItemId ?? Guid.Empty, body?.ChoiceId ?? Guid.Empty, body?.ResponseBody, cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Response refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/sittings/{sittingId:guid}/followups/{stepId:guid}", async (Guid sittingId, Guid stepId, HttpContext context, AssessmentSession sessions, FollowUpBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        return Results.Ok(await sessions.AnswerFollowUpAsync(sittingId, token, stepId, body?.OptionId ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Follow-up refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/sittings/{sittingId:guid}/panels/{panelId}", async (Guid sittingId, string panelId, HttpContext context, AssessmentSession sessions, CancellationToken cancellationToken) =>
{
    try
    {
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        return Results.Ok(await sessions.OpenPanelAsync(sittingId, token, panelId, cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Panel refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/sittings/{sittingId:guid}/seal", async (Guid sittingId, HttpContext context, AssessmentSession sessions, CancellationToken cancellationToken) =>
{
    try
    {
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        var correlation = context.Request.Headers[SkillHorizonContext.CorrelationHeader].ToString();
        return Results.Ok(await sessions.SealAsync(sittingId, token, correlation, cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Result refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/progress/steps", async (HttpContext context, ProgressSteps steps, ExternalStep? body, CancellationToken cancellationToken) =>
{
    if (!string.Equals(body?.Provider, "external", StringComparison.Ordinal))
        return Results.Problem(title: "Provider refused", detail: "The external provider is accepted and not connected. SkillHorizon assessment steps are sealed from a sitting.", statusCode: StatusCodes.Status400BadRequest);
    try
    {
        var bearer = context.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = bearer.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? bearer[prefix.Length..].Trim() : "";
        await steps.AssignExternalAsync(
            token,
            context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString(),
            context.Request.Headers[SkillHorizonContext.CorrelationHeader].ToString(),
            body?.Title ?? "",
            cancellationToken).ConfigureAwait(false);
        return Results.NoContent();
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Step refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});

app.MapGet("/assistant/conversation", async (HttpContext context, EmployeeAssistant assistant, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await assistant.VisitAsync(new Caller(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context)), cancellationToken).ConfigureAwait(false));
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Conversation refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Conversation refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/assistant/messages", async (HttpContext context, EmployeeAssistant assistant, AskBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        var messages = await assistant.AskAsync(new Caller(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context)), body ?? new AskBody(null, null), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { messages });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Question refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Question refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});

app.MapPost("/paths", async (HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await paths.OpenAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Path refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapGet("/employee/activity", async (HttpContext context, EmployeeRecord record, CancellationToken cancellationToken) =>
{
    try
    {
        var activity = await record.ReadActivityAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            context.Request.Query["subject"].ToString(),
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(activity);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/employee/result", async (HttpContext context, EmployeeRecord record, CancellationToken cancellationToken) =>
{
    try
    {
        var result = await record.ReadLatestResultAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { result });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/documents", async (HttpContext context, EmployeeRecord record, CancellationToken cancellationToken) =>
{
    try
    {
        var documents = await record.ListDocumentsAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            context.Request.Query["subject"].ToString(),
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { documents });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/documents/{evidenceId:guid}", async (Guid evidenceId, HttpContext context, EmployeeRecord record, CancellationToken cancellationToken) =>
{
    try
    {
        var file = await record.OpenDocumentAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            evidenceId,
            cancellationToken).ConfigureAwait(false);
        return Results.File(file.Content, file.ContentType, file.FileName);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Record refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Document refused", detail: exception.Message, statusCode: StatusCodes.Status404NotFound);
    }
});
app.MapGet("/paths/current", async (HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        var path = await paths.ReadOwnAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return path is null ? Results.NotFound() : Results.Ok(path);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Path refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapGet("/tasks", async (HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        var tasks = await paths.ListTasksAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            context.Request.Query["subject"].ToString(),
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { tasks });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/tasks/{stepId:guid}", async (Guid stepId, HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        var task = await paths.ReadTaskAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            stepId,
            context.Request.Query["subject"].ToString(),
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(task);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapPost("/tasks/{stepId:guid}/close", async (Guid stepId, HttpContext context, DevelopmentPaths paths, EvidenceBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        var content = Convert.FromBase64String(body?.ContentBase64 ?? "");
        var task = await paths.CloseTaskAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            stepId,
            context.Request.Query["subject"].ToString(),
            body?.FileName ?? "",
            content,
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(task);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (Exception exception) when (exception is InvalidOperationException or FormatException)
    {
        return Results.Problem(title: "Task refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/paths/evidence", async (HttpContext context, DevelopmentPaths paths, EvidenceBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        var content = Convert.FromBase64String(body?.ContentBase64 ?? "");
        return Results.Ok(await paths.AddEvidenceAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            body?.StepId ?? Guid.Empty,
            body?.FileName ?? "",
            content,
            cancellationToken).ConfigureAwait(false));
    }
    catch (Exception exception) when (exception is InvalidOperationException or FormatException)
    {
        _ = exception;
        return Results.Problem(title: "Evidence refused", detail: "That evidence was not stored.", statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapGet("/team/evidence", async (HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        var evidence = await paths.ListPendingEvidenceAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { evidence });
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Evidence refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapPost("/validations", async (HttpContext context, DevelopmentPaths paths, ValidationBody? body, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await paths.ValidateAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            body?.SubjectId ?? "",
            body?.StepId ?? Guid.Empty,
            cancellationToken).ConfigureAwait(false));
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Validation refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/progress/steps/{stepId:guid}/completions", async (Guid stepId, HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        await paths.CompleteExternalAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), stepId, cancellationToken).ConfigureAwait(false);
        return Results.NoContent();
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Completion refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/studio/snapshots", async (HttpContext context, AssessmentOperations operations, CancellationToken cancellationToken) =>
{
    try
    {
        var snapshots = await operations.TakeProgrammeAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { snapshots });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/studio/operations", async (HttpContext context, AssessmentOperations operations, CancellationToken cancellationToken) =>
    await Snapshot(context, operations, "operations", null, cancellationToken).ConfigureAwait(false));
app.MapGet("/studio/scorecard", async (HttpContext context, AssessmentOperations operations, CancellationToken cancellationToken) =>
    await Snapshot(context, operations, "scorecard", null, cancellationToken).ConfigureAwait(false));
app.MapPost("/studio/pilot", async (HttpContext context, AssessmentOperations operations, PilotWrite? body, CancellationToken cancellationToken) =>
{
    try
    {
        var snapshot = await operations.TakePilotAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            body?.WaveId ?? Guid.Empty,
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(snapshot);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Pilot refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapGet("/studio/pilot", async (HttpContext context, AssessmentOperations operations, CancellationToken cancellationToken) =>
{
    var wave = context.Request.Query["wave"].ToString();
    Guid? waveId = Guid.TryParse(wave, out var parsed) ? parsed : null;
    return await Snapshot(context, operations, "pilot", waveId, cancellationToken).ConfigureAwait(false);
});
app.MapGet("/studio/bank", async (HttpContext context, AssessmentBank bank, CancellationToken cancellationToken) =>
{
    try
    {
        var items = await bank.ListAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { items });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapPost("/studio/items", async (HttpContext context, AssessmentBank bank, ItemWrite? body, CancellationToken cancellationToken) =>
{
    try
    {
        var choices = body?.Choices?.Select(choice => (choice.Rank, choice.Label ?? "", choice.Correct)).ToArray();
        var item = await bank.WriteAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            body?.SkillCode,
            body?.Prompt,
            body?.Difficulty ?? 0,
            body?.Rubric,
            choices,
            body?.Kind,
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(item);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Item refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapPost("/studio/content", async (HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () =>
    {
        var limit = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (limit is { IsReadOnly: false })
            limit.MaxRequestBodySize = 512L * 1024 * 1024;
        var spool = Path.Combine(Path.GetTempPath(), $"bundle-{Guid.NewGuid():N}.zip");
        try
        {
            await using (var file = File.Create(spool))
                await context.Request.Body.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
            await using var read = File.OpenRead(spool);
            return Results.Ok(await families.ImportAsync(read, Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context),
                context.Request.Query["map"].ToString(), cancellationToken).ConfigureAwait(false));
        }
        finally
        {
            File.Delete(spool);
        }
    }).ConfigureAwait(false));
app.MapGet("/studio/tables", async (HttpContext context, StudioTables tables, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(await tables.ReadAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false))).ConfigureAwait(false));
app.MapPost("/studio/tables", async (HttpContext context, StudioTables tables, TableEdit? body, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(await tables.EditAsync(body ?? new TableEdit(null, null, null, null, null), Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false))).ConfigureAwait(false));
app.MapGet("/studio/families", async (HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () =>
    {
        var (rows, releases) = await families.ListAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { families = rows, releases });
    }).ConfigureAwait(false));
app.MapPost("/studio/families/{familyId}/preview", async (string familyId, HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(await families.PreviewAsync(familyId, Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false))).ConfigureAwait(false));
app.MapPost("/studio/families/{familyId}/retire", async (string familyId, HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () =>
    {
        await families.RetireAsync(familyId, Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.NoContent();
    }).ConfigureAwait(false));
app.MapPost("/studio/family-statistics", async (HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(new { rows = await families.SnapshotAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false) })).ConfigureAwait(false));
app.MapGet("/studio/family-statistics", async (HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(new { rows = await families.LatestStatisticsAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false) })).ConfigureAwait(false));
app.MapGet("/studio/validator/{sittingId:guid}", async (Guid sittingId, HttpContext context, FamilyBank families, CancellationToken cancellationToken) =>
    await StudioCall(async () => Results.Ok(new { items = await families.ValidatorViewAsync(sittingId, Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false) })).ConfigureAwait(false));
app.MapGet("/studio/marks", async (HttpContext context, AssessmentBank bank, CancellationToken cancellationToken) =>
{
    try
    {
        var marks = await bank.MarksAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { marks });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/studio/measures", async (HttpContext context, AssessmentBank bank, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await bank.MeasuresAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false));
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapGet("/studio/panel", async (HttpContext context, AssessmentBank bank, CancellationToken cancellationToken) =>
{
    try
    {
        var panel = await bank.PanelAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { panel });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
});
app.MapPost("/studio/panel", async (HttpContext context, AssessmentBank bank, PanelWrite? body, CancellationToken cancellationToken) =>
{
    try
    {
        var expert = await bank.NameExpertAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            body?.DomainName,
            body?.ExpertName,
            body?.Credentials,
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(expert);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Panel refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});
app.MapGet("/team/paths", async (HttpContext context, DevelopmentPaths paths, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(new { people = await paths.TeamAsync(Incoming.Bearer(context), Incoming.Workspace(context), Incoming.Correlation(context), cancellationToken).ConfigureAwait(false) });
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Path refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});

if (options.LoadLearningFixture)
{
    app.Services.GetRequiredService<ItemFixture>().LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
    app.Services.GetRequiredService<PersonaLearningFixture>().LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
    app.Services.GetRequiredService<StudioMeasureFixture>().LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
}

if (args.Contains("--seed-only"))
    return;

app.Run();

static async Task<IResult> StudioCall(Func<Task<IResult>> call)
{
    try
    {
        return await call().ConfigureAwait(false);
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (System.IO.InvalidDataException exception)
    {
        return Results.Problem(title: "Bundle refused", detail: "The bundle is not a readable zip: " + exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
}

static async Task<IResult> Snapshot(HttpContext context, AssessmentOperations operations, string kind, Guid? waveId, CancellationToken cancellationToken)
{
    try
    {
        var snapshot = await operations.LatestAsync(
            Incoming.Bearer(context),
            Incoming.Workspace(context),
            Incoming.Correlation(context),
            kind,
            waveId,
            cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { snapshot });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Problem(title: "Studio refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(title: "Snapshot refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
}

public sealed record ProgressData(NpgsqlDataSource Source);

public sealed class CoreCaller
{
    public CoreCaller(HttpClient client)
    {
        Client = client;
    }

    public HttpClient Client { get; }
}

public sealed record PilotWrite(Guid WaveId);

/// <summary>ADR-016: the browser names the choice it picked. It cannot send a rank or a level.</summary>
public sealed record AnswerBody(Guid ItemId, Guid ChoiceId, string? ResponseBody);

public sealed record FollowUpBody(Guid OptionId);

public sealed record ItemChoiceWrite(int Rank, string? Label, bool Correct);

public sealed record ItemWrite(string? SkillCode, string? Prompt, int Difficulty, string? Rubric, ItemChoiceWrite[]? Choices, string? Kind);

public sealed record PanelWrite(string? DomainName, string? ExpertName, string? Credentials);

public sealed record ExternalStep(string Provider, string Title);

public sealed record EvidenceBody(Guid StepId, string? FileName, string? ContentBase64);

public sealed record ValidationBody(string? SubjectId, Guid StepId);

static class Incoming
{
    public static string Bearer(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        return header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
    }

    public static string Workspace(HttpContext context) => context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();

    public static string Correlation(HttpContext context) => context.Request.Headers[SkillHorizonContext.CorrelationHeader].ToString();
}

public partial class Program;
