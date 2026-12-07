using System.Net.Http.Headers;
using SkillHorizon.Hosting;

namespace SkillHorizon.Web;

public sealed class LearningApiClient
{
    /// <summary>The client has no timeout of its own; each call sets one, so a bundle upload can take longer than a page read.</summary>
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _http;

    public LearningApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ApiReply> UploadAsync(
        string path,
        Stream body,
        string contentType,
        string bearer,
        string workspace,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.TryAddWithoutValidation(SkillHorizonContext.WorkspaceHeader, workspace);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation(SkillHorizonContext.CorrelationHeader, correlationId);
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        return new ApiReply((int)response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false));
    }

    public async Task<ApiReply> SendAsync(
        HttpMethod method,
        string path,
        string? sittingToken,
        string? bearer,
        string? workspace,
        string? correlationId,
        string? json,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(sittingToken))
            request.Headers.TryAddWithoutValidation("X-Sitting-Token", sittingToken);
        if (!string.IsNullOrWhiteSpace(bearer))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        if (!string.IsNullOrWhiteSpace(workspace))
            request.Headers.TryAddWithoutValidation(SkillHorizonContext.WorkspaceHeader, workspace);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation(SkillHorizonContext.CorrelationHeader, correlationId);
        if (json is not null)
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(CallTimeout);
        using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        return new ApiReply((int)response.StatusCode, body);
    }

    public async Task CopyAsync(
        HttpContext http,
        HttpMethod method,
        string path,
        string bearer,
        string workspace,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.TryAddWithoutValidation(SkillHorizonContext.WorkspaceHeader, workspace);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation(SkillHorizonContext.CorrelationHeader, correlationId);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        http.Response.StatusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType is { } type)
            http.Response.ContentType = type.ToString();
        if (response.Content.Headers.ContentDisposition is { } disposition)
            http.Response.Headers.ContentDisposition = disposition.ToString();
        await response.Content.CopyToAsync(http.Response.Body, cancellationToken).ConfigureAwait(false);
    }
}
