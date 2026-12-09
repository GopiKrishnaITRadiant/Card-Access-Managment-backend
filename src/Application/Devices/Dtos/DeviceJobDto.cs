namespace CardAccessManagement.Application.Devices.Dtos;
public sealed record DeviceJobDto(
    int Id,
    int DeviceId,
    string JobType,
    string Status,
    int Attempts,
    string? ErrorMessage,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt);