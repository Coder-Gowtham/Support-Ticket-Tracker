namespace TicketTracker.Api.Dtos;

public record TicketSummaryResponse(int Total, StatusCounts ByStatus, PriorityCounts ByPriority);

public record StatusCounts(int Open, int InProgress, int Closed);

public record PriorityCounts(int Low, int Medium, int High);
