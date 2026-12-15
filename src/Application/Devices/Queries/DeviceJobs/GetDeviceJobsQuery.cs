using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Queries.GetDeviceJobs;

public sealed record GetDeviceJobsQuery(int DeviceId, DeviceJobStatus? Status = null, int Take = 50);
