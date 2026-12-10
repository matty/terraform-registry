namespace TerraformRegistry.API.Utilities;

/// <summary>
///     Builds the ORDER BY clause for the provider management listing. Shared by the
///     repository implementations so every backing store orders identically.
/// </summary>
/// <remarks>
///     The listing pages in SQL, so ordering must happen in the same query that applies
///     LIMIT/OFFSET. The query aliases the provider row as <c>p</c> and its active-version
///     summary as <c>v</c> (<c>version_count</c>, <c>last_published_at</c>).
/// </remarks>
public static class ProviderListOrdering
{
    public const string SortByName = "name";
    public const string SortByPublished = "published";
    public const string SortByVersions = "versions";

    private const string OrderDescending = "desc";

    // Ties always break on the full coordinate so paging is stable.
    private const string CoordinateOrder = "p.namespace ASC, p.type ASC";

    /// <summary>
    ///     Returns the ORDER BY clause for the requested sort and direction. Unrecognised
    ///     input falls back to namespace/type order, which is what the listing used before.
    /// </summary>
    /// <remarks>
    ///     Every value returned is a compile-time constant selected by a switch over known
    ///     keys. Caller input never reaches the SQL, so it is safe to interpolate into a
    ///     command that cannot parameterise its ORDER BY.
    /// </remarks>
    public static string BuildOrderByClause(string? sort, string? order)
    {
        var direction = string.Equals(order?.Trim(), OrderDescending, StringComparison.OrdinalIgnoreCase)
            ? "DESC"
            : "ASC";

        return sort?.Trim().ToLowerInvariant() switch
        {
            SortByName => $"ORDER BY p.type {direction}, {CoordinateOrder}",
            // A provider with no versions yet counts from its creation date.
            SortByPublished => $"ORDER BY COALESCE(v.last_published_at, p.created_at) {direction}, {CoordinateOrder}",
            SortByVersions => $"ORDER BY COALESCE(v.version_count, 0) {direction}, {CoordinateOrder}",
            _ => $"ORDER BY {CoordinateOrder}"
        };
    }
}
