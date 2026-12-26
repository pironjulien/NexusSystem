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

    /// <summary>
    /// What a file may take in all, its attempts and their pauses together: with the 25 minutes the published engine then
    /// has for its first cycle (<see cref="MaintenanceServices.HandOverTimeout"/>), under the task's 30 minutes.
    /// </summary>
    public static readonly TimeSpan DownloadLimit = TimeSpan.FromMinutes(4);

    /// <summary>A file, retried as <see cref="GetAsync"/> does, within <paramref name="limit"/> for all the attempts.</summary>
    public static async Task<byte[]> DownloadAsync(HttpClient http, Uri url, TimeSpan stall, TimeSpan limit, CancellationToken cancel)
    {
        using var whole = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        whole.CancelAfter(limit);
        try { return await GetAsync(url, (address, token) => BytesAsync(http, address, stall, token), whole.Token).ConfigureAwait(false); }
        catch (OperationCanceledException error) when (!cancel.IsCancellationRequested)
        {
            throw new HttpRequestException($"GET {url} failed: not finished within {limit.TotalSeconds:0.#} s", error);
        }
    }

    /// <summary>
    /// A file's bytes. HttpClient's own timeout counts the whole body: 60 seconds for the 10 MB engine refused any
    /// connection under 1.5 Mbit/s, at every run. Here it covers the answer's headers only; then the download goes on as
    /// long as it moves, and is given up after <paramref name="stall"/> without a byte. A connection that drops halfway is
    /// an HttpRequestException, as from HttpClient's own methods: worth another attempt, and never taken for a file this
    /// PC could not write (an IOException).
    /// </summary>
    public static async Task<byte[]> BytesAsync(HttpClient http, Uri url, TimeSpan stall, CancellationToken cancel)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var bytes = new MemoryStream();
        var buffer = new byte[81920];
        using var body = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
        while (true)
        {
            using var moving = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            moving.CancelAfter(stall);
            int read;
            try { read = await body.ReadAsync(buffer, moving.Token).ConfigureAwait(false); }
            catch (OperationCanceledException error) when (!cancel.IsCancellationRequested)
            {
                throw new TaskCanceledException($"the download stopped after {bytes.Length} bytes: no data for {stall.TotalSeconds:0.#} s", error);
            }
            catch (IOException error)
            {
                cancel.ThrowIfCancellationRequested();
                throw new HttpRequestException($"the connection dropped after {bytes.Length} bytes: {error.Message}", error);
            }
            if (read == 0) break;
            bytes.Write(buffer, 0, read);
        }
        return bytes.ToArray();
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
