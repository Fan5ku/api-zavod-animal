namespace Zavod.Api.Contracts;

public record PagedResult<T>(IEnumerable<T> Items, int TotalCount, int Page, int PageSize);