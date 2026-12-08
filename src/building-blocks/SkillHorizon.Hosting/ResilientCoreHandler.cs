using System.Net;
using Microsoft.Extensions.Logging;

namespace SkillHorizon.Hosting;

/// <summary>
/// Slice 20.2. Calls between services survive a blip and fail fast in an outage.
///
/// Only reads (GET, HEAD) are retried, twice, with a short backoff, because a
/// read can be repeated safely; a write such as sealing a result is never sent
/// twice by this handler. After a run of failures the circuit opens and calls
/// fail at once for a short time instead of queueing behind a dead service.
/// </summary>
public sealed class ResilientCoreHandler : DelegatingHandler
{
    private static readonly TimeSpan[] Backoff = [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(400)];
    private const int FailuresToOpen = 20;
    private static readonly TimeSpan OpenFor = TimeSpan.FromSeconds(10);

    private static int _consecutiveFailures;
    private static long _openUntilTicks;

    private readonly ILogger<ResilientCoreHandler> _logger;

    public ResilientCoreHandler(ILogger<ResilientCoreHandler> logger)
    {
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (DateTime.UtcNow.Ticks < Interlocked.Read(ref _openUntilTicks))
            throw new HttpRequestException("The upstream service is failing; the circuit is open.", null, HttpStatusCode.ServiceUnavailable);

        var safe = request.Method == HttpMethod.Get || request.Method == HttpMethod.Head;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if ((int)response.StatusCode < 500)
                {
                    Interlocked.Exchange(ref _consecutiveFailures, 0);
                    return response;
                }

                if (!safe || attempt >= Backoff.Length)
                {
                    Fail();
                    return response;
                }

                response.Dispose();
            }
            catch (HttpRequestException) when (safe && attempt < Backoff.Length && !cancellationToken.IsCancellationRequested)
            {
            }
            catch (TaskCanceledException) when (safe && attempt < Backoff.Length && !cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                Fail();
                throw;
            }

            _logger.LogWarning("upstream.retry method={Method} path={Path} attempt={Attempt}", request.Method, request.RequestUri?.AbsolutePath, attempt + 1);
            await Task.Delay(Backoff[attempt], cancellationToken).ConfigureAwait(false);
        }
    }

    private void Fail()
    {
        if (Interlocked.Increment(ref _consecutiveFailures) < FailuresToOpen)
            return;
        Interlocked.Exchange(ref _openUntilTicks, DateTime.UtcNow.Add(OpenFor).Ticks);
        Interlocked.Exchange(ref _consecutiveFailures, 0);
        _logger.LogError("upstream.circuit_open for={Seconds}s", OpenFor.TotalSeconds);
    }
}
