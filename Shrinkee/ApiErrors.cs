using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shrinkee;

/// <summary>Creates the errors of the SDK.</summary>
internal static class ApiErrors
{
    private const int ReadBytes = 2000;
    private const int ShownCharacters = 120;

    public static ShrinkeeException InvalidRequest(string message) => new(message, "INVALID_REQUEST", 400);

    public static ShrinkeeException FileTooLarge(long size) => new(
        "File exceeds 50 MiB",
        "HTTP_LIMIT_EXCEEDED",
        413,
        new Dictionary<string, object?>
        {
            ["limit_bytes"] = Limits.MaxFileBytes,
            ["size_bytes"] = size,
            ["local"] = true,
        });

    public static ShrinkeeException FromResponse(HttpResponseMessage response, byte[] body)
    {
        var status = (int)response.StatusCode;
        var error = ReadErrorObject(body);
        var details = error is { } found
            && found.TryGetProperty("details", out var value)
            && value.ValueKind == JsonValueKind.Object
                ? value.EnumerateObject().ToDictionary(property => property.Name, property => Unwrap(property.Value))
                : null;
        return new ShrinkeeException(
            Text(error, "message") ?? Describe(status, body),
            Text(error, "code") ?? "HTTP_ERROR",
            status,
            details,
            RetryPolicy.Seconds(response.Headers.RetryAfter),
            response.Header("X-Request-Id"));
    }

    private static JsonElement? ReadErrorObject(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Object
                    ? error.Clone()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement? error, string name) =>
        error is { } found && found.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>For an answer that is not the API's own JSON, such as a proxy page: its first words.</summary>
    private static string Describe(int status, byte[] body)
    {
        var text = Encoding.UTF8.GetString(body, 0, Math.Min(body.Length, ReadBytes));
        var words = Regex.Replace(text, "<[^>]*>", " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var shown = string.Join(' ', words);
        if (shown.Length > ShownCharacters) shown = shown[..ShownCharacters];
        return shown.Length == 0 ? $"HTTP {status}" : $"HTTP {status}: {shown}";
    }

    private static object? Unwrap(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetInt64(out var number) ? (object)number : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Array => element.EnumerateArray().Select(Unwrap).ToList(),
        JsonValueKind.Object => element.EnumerateObject().ToDictionary(p => p.Name, p => Unwrap(p.Value)),
        _ => null,
    };
}
