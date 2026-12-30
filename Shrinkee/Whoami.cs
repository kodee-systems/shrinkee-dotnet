using System.Text.Json;

namespace Shrinkee;

/// <summary>Who an API key belongs to.</summary>
public sealed class Whoami
{
    /// <summary>The user who owns the key.</summary>
    public string UserId { get; init; } = "";

    /// <summary>The key itself, by its ID.</summary>
    public string ApiKeyId { get; init; } = "";

    /// <summary>The account that pays.</summary>
    public string AccountId { get; init; } = "";

    /// <summary>The name of the organization.</summary>
    public string Organization { get; init; } = "";

    /// <summary>The workspace of the key.</summary>
    public string WorkspaceId { get; init; } = "";

    /// <summary>The name of the workspace, or its ID when it has no name.</summary>
    public string WorkspaceName { get; init; } = "";

    /// <summary>Reads the answer of GET /v1/whoami. Null when it is not a JSON object.</summary>
    internal static Whoami? Parse(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            var workspaceId = Text(root, "workspaceId");
            var workspaceName = Text(root, "workspaceName");
            return new Whoami
            {
                UserId = Text(root, "userId"),
                ApiKeyId = Text(root, "apiKeyId"),
                AccountId = Text(root, "accountId"),
                Organization = Text(root, "organization"),
                WorkspaceId = workspaceId,
                WorkspaceName = workspaceName.Length > 0 ? workspaceName : workspaceId,
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : "";
}
