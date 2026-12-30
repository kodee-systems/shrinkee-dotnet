namespace Shrinkee;

internal static class ResponseHeaders
{
    /// <summary>The first value of a response header, or null.</summary>
    public static string? Header(this HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;
}
