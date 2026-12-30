using System.Text;
using System.Text.RegularExpressions;

namespace Shrinkee.Tests;

/// <summary>The fields and files of one multipart request.</summary>
internal sealed record Form(Dictionary<string, string> Fields, List<byte[]> Files, List<string> Names)
{
    public static Form Parse(Call call)
    {
        var type = call.ContentType;
        var boundary = Regex.Match(type, "boundary=(?:\"([^\"]+)\"|([^;]+))").Groups;
        var marker = boundary[1].Success ? boundary[1].Value : boundary[2].Value;
        var fields = new Dictionary<string, string>();
        var files = new List<byte[]>();
        var names = new List<string>();
        foreach (var raw in Encoding.UTF8.GetString(call.Body).Split("--" + marker))
        {
            var chunk = raw.Trim('\r', '\n');
            if (chunk.Length == 0 || chunk == "--") continue;
            var split = chunk.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (split < 0) continue;
            var header = chunk[..split];
            var data = chunk[(split + 4)..];
            if (data.EndsWith("\r\n", StringComparison.Ordinal)) data = data[..^2];
            var nameMatch = Regex.Match(header, "name=\"([^\"]+)\"|name=([^;\\s]+)");
            if (!nameMatch.Success) continue;
            var name = nameMatch.Groups[1].Success ? nameMatch.Groups[1].Value : nameMatch.Groups[2].Value;
            names.Add(name);
            if (name == "file") files.Add(Encoding.UTF8.GetBytes(data));
            else fields[name] = data;
        }
        return new Form(fields, files, names);
    }
}
