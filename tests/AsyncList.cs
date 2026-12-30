namespace Shrinkee.Tests;

internal static class AsyncList
{
    public static async ValueTask<List<T>> ToListAsync<T>(this IAsyncEnumerable<T> items)
    {
        var list = new List<T>();
        await foreach (var item in items) list.Add(item);
        return list;
    }
}
