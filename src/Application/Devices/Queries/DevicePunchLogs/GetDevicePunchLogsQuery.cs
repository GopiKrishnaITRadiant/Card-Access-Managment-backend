namespace CardAccessManagement.Application.Devices.Queries;

public sealed record GetDevicePunchLogsQuery(
    int DeviceId,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Take = 100);
