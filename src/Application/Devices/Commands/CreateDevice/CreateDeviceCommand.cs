namespace CardAccessManagement.Application.Devices.Commands.CreateDevice;

public sealed record CreateDeviceCommand(
    string Name,
    string SerialNumber,
    string Model,
    int? LocationId,
    string IpAddress,
    int Port = 4370,
    string Protocol = "SDK",
    string? CommKeySecretName = null);
