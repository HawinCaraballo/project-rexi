namespace Rexi.Application.Common;

public sealed record PaginationParams(int Page = 1, int PageSize = 20, string? SortBy = null, string? SortDir = "asc");

/// <summary>Página de resultados. Coincide con <c>PagedResult</c> de rexi-frontend (src/types/api.ts).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
