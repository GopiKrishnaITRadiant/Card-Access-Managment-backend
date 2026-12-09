namespace CardAccessManagement.Application.Devices.Commands.UpdateDevice;

public sealed record UpdateDeviceCommand(
    int Id,
    string Name,
    int? LocationId,
    string IpAddress,
    int Port,
    string Protocol,
    string? CommKeySecretName,
    bool IsActive);
