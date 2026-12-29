namespace EduHub.Application.DTOs.Common;

public sealed record ApiErrorResponse(
    int Status,
    string Title,
    string Message,
    string TraceId,
    DateTimeOffset TimestampUtc,
    string? Detail = null);
