using System.Globalization;
using System.Runtime.CompilerServices;

namespace Shrinkee;

public sealed partial class ShrinkeeClient
{
    /// <summary>
    /// Optimizes or resizes many images, one request each. Results come in the order the images finish.
    /// The input is read only to fill free slots. A file over 50 MiB fails without a request.
    /// After a 401, 402, 403 or DAILY_CAP_REACHED no new files are started: the rest get ABORTED_AFTER_FATAL.
    /// </summary>
    /// <param name="files">The images.</param>
    /// <param name="options">What to do with each image, and how many at a time.</param>
    /// <param name="cancellationToken">Cancels the whole run.</param>
    /// <returns>One result for each file. A file that fails does not stop the others.</returns>
    /// <exception cref="ShrinkeeException">An option has a value the API does not take.</exception>
    public async IAsyncEnumerable<FileResult> ProcessManyAsync(
        IEnumerable<FileInput> files,
        ManyOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        options ??= new ManyOptions();
        var request = ManyRequest(options);
        if (options.Concurrency is < 1 or > 16)
            throw new ArgumentOutOfRangeException(nameof(options), "concurrency must be an integer from 1 to 16");

        // Canceled when the caller stops early, so the requests that still run are dropped.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var input = files.Select((file, position) => (file, position)).GetEnumerator();
        var running = new List<Task<FileResult>>();
        ShrinkeeException? fatal = null;
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                while (fatal is null && running.Count < options.Concurrency && input.MoveNext())
                {
                    var (file, position) = input.Current;
                    running.Add(ProcessOneAsync(request, file, FileId(file, position), stop.Token));
                }
                if (running.Count == 0) break;

                var finished = await Task.WhenAny(running).ConfigureAwait(false);
                running.Remove(finished);
                var result = await finished.ConfigureAwait(false);
                if (result.Error is { } error && IsFatal(error)) fatal ??= error;
                options.OnResult?.Invoke(result);
                yield return result;
            }

            while (fatal is not null && input.MoveNext())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (file, position) = input.Current;
                var result = new FileResult { Id = FileId(file, position), Error = Aborted(fatal) };
                options.OnResult?.Invoke(result);
                yield return result;
            }
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            Task rest = Task.WhenAll(running);
            await rest.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static ImageRequest ManyRequest(ManyOptions options)
    {
        switch (options.Operation)
        {
            case "optimize":
                if (options.Width is not null || options.Height is not null || options.ResizeMode is not null)
                    throw new ArgumentException("Width, Height and ResizeMode belong to the resize operation");
                return ImageRequest.Process("/v1/optimize", new ProcessOptions
                {
                    Format = options.Format,
                    Quality = options.Quality,
                    MaxWidth = options.MaxWidth,
                    MaxHeight = options.MaxHeight,
                });
            case "resize":
                if (options.MaxWidth is not null || options.MaxHeight is not null)
                    throw new ArgumentException("MaxWidth and MaxHeight belong to the optimize operation");
                return ImageRequest.Resize(new ResizeOptions
                {
                    Width = options.Width,
                    Height = options.Height,
                    ResizeMode = options.ResizeMode,
                    Format = options.Format,
                    Quality = options.Quality,
                });
            default:
                throw new ArgumentException("operation must be optimize or resize");
        }
    }

    private async Task<FileResult> ProcessOneAsync(
        ImageRequest request,
        FileInput file,
        string id,
        CancellationToken cancellationToken)
    {
        try
        {
            var image = await SendAsync(
                request, file, null, _retriesOfMany, Limits.MaxFileBytes, cancellationToken).ConfigureAwait(false);
            return new FileResult { Id = id, Result = image };
        }
        catch (ShrinkeeException error)
        {
            return new FileResult { Id = id, Error = error };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new FileResult { Id = id, Error = ApiErrors.InvalidRequest(error.Message) };
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            return new FileResult { Id = id, Error = new ShrinkeeException(error.Message, "PROCESSING_FAILED", 0) };
        }
    }

    private static string FileId(FileInput file, int position)
    {
        if (!string.IsNullOrEmpty(file.Id)) return file.Id;
        if (!string.IsNullOrEmpty(file.Path)) return file.Path;
        return position.ToString(CultureInfo.InvariantCulture);
    }

    private static bool IsFatal(ShrinkeeException error) =>
        error.Status is 401 or 402 or 403 || error.Code == "DAILY_CAP_REACHED";

    private static ShrinkeeException Aborted(ShrinkeeException fatal) => new(
        "Stopped after a fatal error",
        "ABORTED_AFTER_FATAL",
        fatal.Status,
        new Dictionary<string, object?>
        {
            ["code"] = fatal.Code,
            ["message"] = fatal.Message,
            ["status"] = fatal.Status,
            ["details"] = fatal.Details,
            ["requestId"] = fatal.RequestId,
        });
}
