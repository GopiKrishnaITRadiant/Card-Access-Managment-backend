using CardAccessManagement.Application.Common.Interfaces;

namespace CardAccessManagement.Application.Devices.Commands.TestConnection;

public sealed record TestDeviceConnectionCommand(int DeviceId);

public sealed record TestDeviceConnectionResponse(
    int DeviceId,
    string SerialNumber,
    string IpAddress,
    int Port,
    bool Connected);

public sealed class TestDeviceConnectionCommandHandler(
    IApplicationDbContext context,
    IDeviceSdkClient deviceClient,
    IDeviceCommKeyResolver commKeyResolver)
    : ICommandHandler<TestDeviceConnectionCommand, TestDeviceConnectionResponse>
{
    public async Task<TestDeviceConnectionResponse> Handle(
        TestDeviceConnectionCommand command,
        CancellationToken cancellationToken = default)
    {
        var device = await context.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == command.DeviceId, cancellationToken);

        Guard.Against.NotFound(command.DeviceId, device);

        if (device.Protocol.Equals("ADMS", StringComparison.OrdinalIgnoreCase))
        {
            return new TestDeviceConnectionResponse(
                device.Id,
                device.SerialNumber,
                device.IpAddress,
                device.Port,
                device.IsActive);
        }

        var connection = new DeviceConnectionInfo(
            device.Id,
            device.SerialNumber,
            device.IpAddress,
            device.Port,
            commKeyResolver.Resolve(device.CommKeySecretName));

        var connected = await deviceClient.TestConnectionAsync(connection, cancellationToken);

        return new TestDeviceConnectionResponse(
            device.Id,
            device.SerialNumber,
            device.IpAddress,
            device.Port,
            connected);
    }
}
