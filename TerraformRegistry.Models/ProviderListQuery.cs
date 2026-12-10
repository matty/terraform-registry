namespace TerraformRegistry.Models;

/// <summary>
///     Filters, ordering and paging for the provider management listing.
/// </summary>
public sealed class ProviderListQuery
{
    /// <summary>Free-text match on namespace, type, display name or description.</summary>
    public string? Q { get; init; }

    /// <summary>Exact namespace to restrict the listing to.</summary>
    public string? Namespace { get; init; }

    /// <summary>
    ///     Field to order by: <c>name</c>, <c>published</c> or <c>versions</c>.
    ///     Anything else keeps the namespace/type order.
    /// </summary>
    public string? Sort { get; init; }

    /// <summary>Order direction: <c>asc</c> (default) or <c>desc</c>.</summary>
    public string? Order { get; init; }

    public int Offset { get; init; }

    public int Limit { get; init; } = 20;
}
