using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Queries;

public sealed record GetDevicesQuery;

public sealed record GetDeviceUsersQuery(int DeviceId, DeviceUserSyncStatus? SyncStatus = null);

public sealed record GetDeviceJobsQuery(int DeviceId, DeviceJobStatus? Status = null, int Take = 50);
