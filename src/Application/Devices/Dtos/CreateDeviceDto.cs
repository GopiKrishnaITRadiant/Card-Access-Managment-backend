namespace CardAccessManagement.Application.Devices.Dtos;

public sealed record DeviceDto(
    int Id,
    string Name,
    string SerialNumber,
    string Model,
    int? LocationId,
    string? LocationName,
    string IpAddress,
    int Port,
    string Protocol,
    string? CommKeySecretName,
    bool IsActive,
    DateTimeOffset? LastLogSyncAt);