using System.Net;

namespace Nexus.Core;

/// <summary>
/// A public GitHub download, retried on a transient failure (no answer, a timeout, a 5xx or a 429), and named by its URL
/// when it still fails. On 2026-12-07 a single unanswered connection to api.github.com failed the whole run, and the
/// history said only "(api.github.com:443)". The URLs are public release addresses: no secret is ever in them.
/// </summary>
public static class HttpRetry
{
    public const int Attempts = 3;

    /// <summary>Wait before the second attempt, doubled before the third (tests shorten it).</summary>
    public static TimeSpan Pause { get; set; } = TimeSpan.FromSeconds(5);

    public static async Task<T> GetAsync<T>(Uri url, Func<Uri, CancellationToken, Task<T>> send, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await send(url, cancel).ConfigureAwait(false); }
            catch (Exception error) when (Transient(error, cancel) && attempt < Attempts)
            {
                await Task.Delay(Pause * (1 << (attempt - 1)), cancel).ConfigureAwait(false);
            }
            catch (Exception error) when (error is HttpRequestException || Transient(error, cancel))
            {
                var tries = attempt > 1 ? $" after {attempt} attempts" : "";
                throw new HttpRequestException($"GET {url} failed{tries}: {error.Message}", error, (error as HttpRequestException)?.StatusCode);
            }
        }
    }

    /// <summary>Worth another attempt: no answer at all, a timeout (not a cancellation), a server error or a rate limit.
    /// A 404 or 403 answers the same way twice.</summary>
    public static bool Transient(Exception error, CancellationToken cancel) => error switch
    {
        HttpRequestException { StatusCode: null } => true,
        HttpRequestException { StatusCode: { } code } => (int)code >= 500 || code == HttpStatusCode.TooManyRequests,
        TaskCanceledException => !cancel.IsCancellationRequested,
        _ => false,
    };
}
