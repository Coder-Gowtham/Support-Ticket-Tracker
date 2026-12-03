namespace TicketTracker.Api.Dtos;

// One page of results. T is the type of each item.
public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    // Rounds up, so 21 items at 20 per page gives 2 pages.
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}
