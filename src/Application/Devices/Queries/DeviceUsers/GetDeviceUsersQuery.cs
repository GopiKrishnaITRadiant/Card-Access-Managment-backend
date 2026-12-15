using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Queries.GetDeviceUsersQuery;

public sealed record GetDeviceUsersQuery(int DeviceId, DeviceUserSyncStatus? SyncStatus = null);
