namespace AstrologyMatches.Notifications.Application.Dtos;

/// <summary>
/// Одна страница списка и общее число элементов, чтобы фронт мог нарисовать пагинацию.
/// </summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
