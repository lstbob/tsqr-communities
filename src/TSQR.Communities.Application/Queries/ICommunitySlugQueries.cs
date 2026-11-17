namespace TSQR.Communities.Application.Queries;

/// <summary>
/// Checks whether an active community already owns a slug. The database unique
/// index remains the final authority; this query lets the application return a
/// validation error instead of a unique-violation failure in normal use.
/// </summary>
public interface ICommunitySlugQueries
{
    Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default);
}
