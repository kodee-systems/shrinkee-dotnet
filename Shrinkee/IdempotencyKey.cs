namespace Shrinkee;

internal static class IdempotencyKey
{
    /// <summary>The caller's key after a length check, or a new one.</summary>
    public static string Resolve(string? key)
    {
        if (string.IsNullOrEmpty(key)) return Guid.NewGuid().ToString("D");
        if (key.Length is < 8 or > 128)
        {
            throw new ShrinkeeException(
                "Idempotency-Key must be 8–128 characters", "INVALID_IDEMPOTENCY_KEY", 400);
        }
        return key;
    }
}
